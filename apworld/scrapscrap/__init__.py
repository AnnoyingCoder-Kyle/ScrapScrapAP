"""SCRAPSCRAP Archipelago world: item pool, locations, rules and completion."""

from BaseClasses import Item, ItemClassification, Location, Region
from worlds.AutoWorld import World
from worlds.generic.Rules import set_rule

from .catalogs import (
    BASE_LOCATION_IDS,
    CLEANUP_LOCATION_IDS,
    DISC_REQUIREMENTS,
    FILLER_WEIGHTS,
    ITEM_IDS,
    LOCATION_IDS,
    OS_ITEM_NAME,
    OS_UPGRADES,
    PUZZLE_REQUIREMENTS,
    SAFE_REQUIREMENTS,
    SATELLITE_GATE_CUBES,
    SATELLITE_LOCATION_IDS,
    TRAP_ITEM_IDS,
    TRINKET_ITEM_IDS,
    UPGRADES_BY_ID,
    UPGRADE_ITEM_COUNTS,
    UPGRADE_LOCATION_IDS,
    UPGRADE_LOCATION_RULES,
    WORLD_LOCATIONS,
    cleanup_location_name,
)
from .logic import (
    DISCS_PER_PUZZLE,
    DISCS_PER_SAFE,
    OS_RAM_COSTS,
    RAM_PER_PUZZLE,
    TOWER_LOGIC_TARGET,
    MEGA_UNLOCK_PERCENT,
    MEGA_UPGRADE_IDS,
    get_exploration_requirements,
    get_tower_requirements,
)
from .options import Goal, ScrapScrapOptions, UpgradeMode


class ScrapScrapItem(Item):
    game = "SCRAPSCRAP"


class ScrapScrapLocation(Location):
    game = "SCRAPSCRAP"


class ScrapScrapWorld(World):
    game = "SCRAPSCRAP"
    options_dataclass = ScrapScrapOptions
    options: ScrapScrapOptions

    item_name_to_id = ITEM_IDS
    location_name_to_id = LOCATION_IDS

    def uses_individual_upgrade_permissions(self):
        return self.options.upgrade_mode.value == UpgradeMode.option_progressive_permission

    def get_upgrade_item_counts(self):
        if self.uses_individual_upgrade_permissions():
            return UPGRADE_ITEM_COUNTS

        # OS Only still has all upgrade purchase locations but no individual
        # upgrade permission items in the pool.
        return {OS_ITEM_NAME: OS_UPGRADES}

    def get_cleanup_marks(self):
        interval = self.options.percent_sanity.value
        return range(0) if interval == 0 else range(interval, 1001, interval)

    def get_enabled_location_ids(self):
        locations = BASE_LOCATION_IDS.copy()

        for mark in self.get_cleanup_marks():
            name = cleanup_location_name(mark)
            locations[name] = CLEANUP_LOCATION_IDS[name]

        return locations

    def create_regions(self):
        # All locations belong to one region; each has its own access rule.
        region = Region("Menu", self.player, self.multiworld)

        for name, code in self.get_enabled_location_ids().items():
            region.locations.append(ScrapScrapLocation(self.player, name, code, region))

        if self.options.goal.value in (Goal.option_satellite, Goal.option_both):
            # This is a logic-only event. The client reports actual victory after
            # the fourth satellite scan, rather than sending a fourth location ID.
            victory_location = ScrapScrapLocation(
                self.player, "Final Satellite Scan", None, region
            )
            victory_location.place_locked_item(ScrapScrapItem(
                "Satellite Victory", ItemClassification.progression, None, self.player
            ))
            region.locations.append(victory_location)

        self.multiworld.regions.append(region)

    def create_item(self, name):
        if name in UPGRADE_ITEM_COUNTS:
            if name == OS_ITEM_NAME or self.uses_individual_upgrade_permissions():
                classification = ItemClassification.progression
            else:
                classification = ItemClassification.filler
        elif name in TRINKET_ITEM_IDS:
            classification = (
                ItemClassification.useful
                if self.options.goal.value == Goal.option_satellite
                else ItemClassification.progression
            )
        elif name in TRAP_ITEM_IDS:
            classification = ItemClassification.trap
        else:
            classification = ItemClassification.filler

        return ScrapScrapItem(name, classification, self.item_name_to_id[name], self.player)

    def create_items(self):
        items = []

        for item_name, count in self.get_upgrade_item_counts().items():
            items.extend(self.create_item(item_name) for _ in range(count))

        # Every Trinket is unique, including in Satellite-only seeds.
        items.extend(self.create_item(item_name) for item_name in TRINKET_ITEM_IDS)

        # Do not count the locked victory event as an itempool location.
        filler_count = len(self.get_enabled_location_ids()) - len(items)
        if filler_count < 0:
            raise ValueError("SCRAPSCRAP has more items than locations!")

        # Trap percentage applies only to otherwise empty filler spaces.
        trap_count = (filler_count * self.options.trap_percentage.value) // 100

        for _ in range(trap_count):
            items.append(self.create_item(self.random.choice(list(TRAP_ITEM_IDS))))

        for _ in range(filler_count - trap_count):
            items.append(self.create_item(self.get_filler_item_name()))

        self.multiworld.itempool.extend(items)

    def get_filler_item_name(self):
        return self.random.choices(
            list(FILLER_WEIGHTS),
            weights=list(FILLER_WEIGHTS.values()),
            k=1,
        )[0]

    def set_rules(self):
        # Bind each loop's values as default arguments. Without these defaults,
        # each lambda would accidentally use the final iteration's requirements.
        for location_name, requirement in UPGRADE_LOCATION_RULES.items():
            item_name, level, required_os, upgrade_id = requirement
            set_rule(
                self.get_location(location_name),
                lambda state, item_name=item_name, level=level,
                required_os=required_os, upgrade_id=upgrade_id:
                    self.can_purchase_upgrade(state, item_name, level, required_os, upgrade_id),
            )

        for location in WORLD_LOCATIONS:
            requirements = get_exploration_requirements(location)
            set_rule(
                self.get_location(location["name"]),
                lambda state, requirements=requirements:
                    self.has_exploration_requirements(state, requirements),
            )

        for mark in self.get_cleanup_marks():
            # Round up: a milestone is reachable only after its entire cube target.
            required_cubes = (mark * TOWER_LOGIC_TARGET + 999) // 1000
            set_rule(
                self.get_location(cleanup_location_name(mark)),
                lambda state, cubes=required_cubes: self.can_reach_tower_cubes(state, cubes),
            )

        for location_name, cubes in zip(SATELLITE_LOCATION_IDS, SATELLITE_GATE_CUBES):
            set_rule(
                self.get_location(location_name),
                lambda state, cubes=cubes: self.can_reach_tower_cubes(state, cubes),
            )

        needs_satellite = self.options.goal.value in (Goal.option_satellite, Goal.option_both)

        if needs_satellite:
            set_rule(
                self.get_location("Final Satellite Scan"),
                lambda state: self.get_affordable_os_level(state) == 7
                and all(
                    state.has(item_name, self.player, count)
                    for item_name, count in self.get_upgrade_item_counts().items()
                ),
            )

        self.multiworld.completion_condition[self.player] = lambda state: (
            (not needs_satellite or state.has("Satellite Victory", self.player))
            and self.has_required_trinkets(state)
        )

    def has_upgrade_permission(self, state, item_name, level, upgrade_id):
        if upgrade_id is not None and not self.uses_individual_upgrade_permissions():
            return True
        return state.has(item_name, self.player, level)

    def has_upgrade_prerequisites(self, state, upgrade_id):
        if upgrade_id is None:
            return True

        upgrade = UPGRADES_BY_ID[upgrade_id]
        requirements = upgrade["requires"]
        mode = upgrade["requirement_mode"]

        if mode == "none":
            return True

        def can_purchase(required_id):
            required_upgrade = UPGRADES_BY_ID[required_id]
            location_name = f"{required_upgrade['name']} Level 1"

            if location_name not in UPGRADE_LOCATION_IDS:
                return False

            return self.get_location(location_name).can_reach(state)

        # Unknown prerequisite semantics are treated conservatively as "all"
        # until the native game behaviour is verified during Alpha testing.
        if mode in ("all", "unverified"):
            return all(can_purchase(required_id) for required_id in requirements)
        if mode == "any":
            return any(can_purchase(required_id) for required_id in requirements)

        raise ValueError(f"Unverified prerequisite mode: {upgrade_id}")

    def get_os_capped_permission_level(self, state, upgrade_id, os_level=None):
        upgrade = UPGRADES_BY_ID[upgrade_id]
        if os_level is None:
            os_level = self.get_affordable_os_level(state)

        os_cap = upgrade["os_caps"][os_level - 1]
        if not self.uses_individual_upgrade_permissions():
            return os_cap

        item_name = f"Progressive {upgrade['name']}"
        return min(state.count(item_name, self.player), os_cap)

    def has_exploration_requirements(self, state, requirements, os_level=None):
        if os_level is None:
            os_level = self.get_affordable_os_level(state)

        # Assume upgrades permitted by items and the current OS can be purchased.
        # Actual travel and scrap economy still need playtesting.
        return all(
            self.get_os_capped_permission_level(state, upgrade_id, os_level) >= required_level
            for upgrade_id, required_level in requirements.items()
        )

    def get_affordable_os_level(self, state):
        maximum_os = min(7, 1 + state.count(OS_ITEM_NAME, self.player))

        os_level = 1
        ram_spent = 0

        # Advance one OS level at a time. Compute reachable puzzles using the
        # current OS cap, not the future cap; otherwise RAM could unlock itself.
        while os_level < maximum_os:
            reachable_puzzles = sum(
                self.has_exploration_requirements(state, requirements, os_level)
                for requirements in PUZZLE_REQUIREMENTS
            )
            available_ram = reachable_puzzles * RAM_PER_PUZZLE
            next_cost = OS_RAM_COSTS[os_level - 1]

            if available_ram < ram_spent + next_cost:
                break

            ram_spent += next_cost
            os_level += 1

        return os_level

    def get_available_discs(self, state, os_level):
        reachable_puzzles = sum(
            self.has_exploration_requirements(state, requirements, os_level)
            for requirements in PUZZLE_REQUIREMENTS
        )
        reachable_safes = sum(
            self.has_exploration_requirements(state, requirements, os_level)
            for requirements in SAFE_REQUIREMENTS
        )

        return reachable_puzzles * DISCS_PER_PUZZLE + reachable_safes * DISCS_PER_SAFE

    def has_required_discs(self, state, upgrade_id, level, os_level):
        required_discs = DISC_REQUIREMENTS.get((upgrade_id, level), 0)
        return required_discs == 0 or self.get_available_discs(state, os_level) >= required_discs
    
    def has_mega_unlock(self, state):
        # Exclude OS and Mega upgrades from the regular upgrade count.
        normal_locations = [
            name
            for name, (_, _, _, upgrade_id) in UPGRADE_LOCATION_RULES.items()
            if upgrade_id is not None and upgrade_id not in MEGA_UPGRADE_IDS
        ]

        # Round up to the required number of purchased levels.
        required_levels = (
            len(normal_locations) * MEGA_UNLOCK_PERCENT + 99
        ) // 100

        # Count purchases that are logically accessible.
        reachable_levels = sum(
            self.get_location(name).can_reach(state)
            for name in normal_locations
        )

        return reachable_levels >= required_levels

    def can_purchase_upgrade(self, state, item_name, level, required_os, upgrade_id):
        affordable_os = self.get_affordable_os_level(state)

        # OS items count purchases beyond the starting OS level of 1.
        if upgrade_id is None:
            return affordable_os >= level + 1

        return (
            self.has_upgrade_permission(state, item_name, level, upgrade_id)
            and affordable_os >= required_os
            and self.has_upgrade_prerequisites(state, upgrade_id)
            and self.has_required_discs(state, upgrade_id, level, affordable_os)
            and (
                upgrade_id not in MEGA_UPGRADE_IDS
                or self.has_mega_unlock(state)
            )
        )

    def can_reach_tower_cubes(self, state, cubes):
        requirements = get_tower_requirements(cubes)
        if requirements is not None:
            return self.has_exploration_requirements(state, requirements)

        # Provisional late-game logic: assume maximum OS and all applicable
        # permissions before expecting the player to clean the rest of the world.
        return (
            self.get_affordable_os_level(state) >= 7
            and all(
                state.has(item_name, self.player, count)
                for item_name, count in self.get_upgrade_item_counts().items()
            )
        )

    def get_required_trinket_count(self):
        return 0 if self.options.goal.value == Goal.option_satellite else self.options.trinket_count.value

    def has_required_trinkets(self, state):
        # Count unique named Trinkets, not duplicate copies of one item.
        owned_count = sum(state.has(item_name, self.player) for item_name in TRINKET_ITEM_IDS)
        return owned_count >= self.get_required_trinket_count()

    def fill_slot_data(self):
        # The C# client reads these numeric values on login. Keep them compatible
        # with APGoalSettings and APUpgradeMode when adding options.
        return {
            "goal": self.options.goal.value,
            "required_trinkets": self.get_required_trinket_count(),
            "upgrade_mode": self.options.upgrade_mode.value,
            "percent_sanity": self.options.percent_sanity.value,
        }
