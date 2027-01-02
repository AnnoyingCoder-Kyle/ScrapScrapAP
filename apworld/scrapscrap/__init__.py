"""SCRAPSCRAP Archipelago world: item pool, locations, rules and completion."""

from BaseClasses import Item, ItemClassification, Location, Region
from worlds.AutoWorld import World
from worlds.generic.Rules import set_rule

from collections import OrderedDict

from .catalogs import (
    BASE_LOCATION_IDS,
    CLEANUP_LOCATION_IDS,
    DISC_REQUIREMENTS,
    FILLER_WEIGHTS,
    ITEM_IDS,
    LOCATION_IDS,
    OS_ITEM_NAME,
    OS_UPGRADES,
    SATELLITE_GATE_CUBES,
    SATELLITE_LOCATION_IDS,
    TRAP_ITEM_IDS,
    TRINKET_ITEM_IDS,
    UPGRADES_BY_ID,
    UPGRADE_ITEM_COUNTS,
    UPGRADE_LOCATION_RULES,
    cleanup_location_name,
    PUZZLE_POWER_REQUIREMENTS,
    SAFE_POWER_REQUIREMENTS,
    WORLD_POWER_REQUIREMENTS,
)
from .logic import (
    DISCS_PER_PUZZLE,
    DISCS_PER_SAFE,
    OS_RAM_COSTS,
    RAM_PER_PUZZLE,
    TOWER_LOGIC_TARGET,
    MEGA_UNLOCK_PERCENT,
    MEGA_UPGRADE_IDS,
    calculate_upgrade_power,
    PowerProgression,
    get_maximum_tower_cubes,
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
        # Upgrade purchase locations.
        for location_name, requirement in UPGRADE_LOCATION_RULES.items():
            _, level, _, upgrade_id = requirement

            set_rule(
                self.get_location(location_name),
                lambda state, level=level, upgrade_id=upgrade_id:
                    self.can_purchase_upgrade(
                        state, level, upgrade_id
                    ),
            )

        # Puzzle robots, Trinkets and safes.
        for location_name, required_power in WORLD_POWER_REQUIREMENTS.items():
            set_rule(
                self.get_location(location_name),
                lambda state, required_power=required_power:
                    self.get_upgrade_power(state) >= required_power,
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
                lambda state: self.can_reach_tower_cubes(
                    state, TOWER_LOGIC_TARGET
                ),
            )

        self.multiworld.completion_condition[self.player] = lambda state: (
            (not needs_satellite or state.has("Satellite Victory", self.player))
            and self.has_required_trinkets(state)
        )


    def get_os_capped_permission_level(self, state, upgrade_id, os_level=None):
        upgrade = UPGRADES_BY_ID[upgrade_id]
        if os_level is None:
            os_level = self.get_affordable_os_level(state)

        os_cap = upgrade["os_caps"][os_level - 1]
        if not self.uses_individual_upgrade_permissions():
            return os_cap

        item_name = f"Progressive {upgrade['name']}"
        return min(state.count(item_name, self.player), os_cap)


    def get_affordable_os_level(self, state):
        return self.get_power_progression(state).os_level
    
    
    def has_prerequisite_levels(self, upgrade_id, levels):
        upgrade = UPGRADES_BY_ID[upgrade_id]
        requirements = upgrade["requires"]
        mode = upgrade["requirement_mode"]

        if mode == "none":
            return True

        if mode in ("all", "unverified"):
            return all(
                levels[required_id] >= 1
                for required_id in requirements
            )

        if mode == "any":
            return any(
                levels[required_id] >= 1
                for required_id in requirements
            )

        raise ValueError(f"Unverified prerequisite mode: {upgrade_id}")
    
    def get_purchasable_upgrade_levels(self, state, os_level, available_discs):
        # Calculate the maximum level permitted by the player's
        # inventory and supplied OS level.
        caps = {
            upgrade_id: min(
                upgrade["purchasable_max"],
                self.get_os_capped_permission_level(
                    state, upgrade_id, os_level
                )
            )
            for upgrade_id, upgrade in UPGRADES_BY_ID.items()
        }

        # Begin with no upgrades purchased.
        levels = dict.fromkeys(caps, 0)

        # Calculate the native Mega unlock requirement.
        normal_total = sum(
            upgrade["purchasable_max"]
            for upgrade_id, upgrade in UPGRADES_BY_ID.items()
            if upgrade_id not in MEGA_UPGRADE_IDS
        )

        mega_required = (
            normal_total * MEGA_UNLOCK_PERCENT + 99
        ) // 100

        # Repeat until no additional purchases become possible.
        while True:
            changed = False

            for upgrade_id, cap in caps.items():
                current = levels[upgrade_id]

                if current >= cap:
                    continue

                # Mega upgrades require 95% of normal levels.
                if upgrade_id in MEGA_UPGRADE_IDS:
                    normal_owned = sum(
                        level
                        for normal_id, level in levels.items()
                        if normal_id not in MEGA_UPGRADE_IDS
                    )

                    if normal_owned < mega_required:
                        continue

                # All required abilities must be purchasable first.
                if not self.has_prerequisite_levels(upgrade_id, levels):
                    continue

                # Purchase consecutive levels while meeting Disc requirements.
                while current < cap:
                    next_level = current + 1

                    required_discs = DISC_REQUIREMENTS.get(
                        (upgrade_id, next_level), 0
                    )

                    if required_discs > available_discs:
                        break

                    current = next_level

                if current > levels[upgrade_id]:
                    levels[upgrade_id] = current
                    changed = True

            if not changed:
                return levels
    
    
    def get_power_progression(self, state):
        # Only OS permissions affect the OS Only mode.
        item_names = (
            UPGRADE_ITEM_COUNTS
            if self.uses_individual_upgrade_permissions()
            else (OS_ITEM_NAME,)
        )

        # Identify this inventory using the mode and received item counts.
        key = (
            self.options.upgrade_mode.value,
            tuple(
                state.count(name, self.player)
                for name in item_names
            ),
        )

        # Each world instance has its own cache.
        cache = getattr(self, "_power_cache", None)

        if cache is None:
            cache = OrderedDict()
            self._power_cache = cache

        # Reuse a previously calculated inventory.
        if key in cache:
            cache.move_to_end(key)
            return cache[key]

        result = self._calculate_power_progression(state)
        cache[key] = result

        # Prevent the cache from growing indefinitely.
        if len(cache) > 256:
            cache.popitem(last=False)

        return result    
    
    
    def _calculate_power_progression(self, state):
        # Received OS permissions determine the maximum possible OS.
        maximum_os = min(
            7, 1 + state.count(OS_ITEM_NAME, self.player)
        )

        # Start from the native starting OS and no earned Discs.
        os_level = 1
        available_discs = 0

        while True:
            # Find purchases possible with the current resources.
            levels = self.get_purchasable_upgrade_levels(
                state,
                os_level,
                available_discs
            )

            power = calculate_upgrade_power(levels)

            # Discover resource-producing locations.
            reachable_puzzles = sum(
                power >= required
                for required in PUZZLE_POWER_REQUIREMENTS
            )

            reachable_safes = sum(
                power >= required
                for required in SAFE_POWER_REQUIREMENTS
            )

            # Total obtainable resources, rather than unspent balances.
            total_ram = reachable_puzzles * RAM_PER_PUZZLE

            total_discs = (
                reachable_puzzles * DISCS_PER_PUZZLE
                + reachable_safes * DISCS_PER_SAFE
            )

            next_os = os_level

            # Consider purchasing the next OS level.
            if os_level < maximum_os:
                required_ram = sum(OS_RAM_COSTS[:os_level])

                if total_ram >= required_ram:
                    next_os += 1

            # Stop once no additional resources or OS levels are unlocked.
            if (
                next_os == os_level
                and total_discs == available_discs
            ):
                return PowerProgression(
                    os_level=os_level,
                    levels=levels,
                    power=power,
                    reachable_puzzles=reachable_puzzles,
                    reachable_safes=reachable_safes,
                    total_ram=total_ram,
                    total_discs=total_discs,
                )

            # Use newly discovered resources for the next pass.
            os_level = next_os
            available_discs = total_discs
    
    def get_upgrade_power(self, state):
        return self.get_power_progression(state).power

    def can_purchase_upgrade(self, state, level, upgrade_id):
        progression = self.get_power_progression(state)

        # OS upgrades count purchases beyond the starting OS 1.
        if upgrade_id is None:
            return progression.os_level >= level + 1

        # Regular and Mega purchases use the calculated affordable levels.
        return progression.levels[upgrade_id] >= level

    def can_reach_tower_cubes(self, state, cubes):
        power = self.get_upgrade_power(state)
        maximum_cubes = get_maximum_tower_cubes(power)

        return maximum_cubes >= cubes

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
