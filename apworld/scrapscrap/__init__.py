from BaseClasses import (
    Item,
    Location,
    Region,
    ItemClassification
)
from worlds.AutoWorld import World
from worlds.generic.Rules import set_rule
from .logic import (
    get_exploration_requirements,
    RAM_PER_PUZZLE,
    OS_RAM_COSTS,
    DISCS_PER_PUZZLE,
    DISCS_PER_SAFE,
)
from .logic import (
    CUBES_PER_POWER_CELL,
    TOWER_LOGIC_TARGET,
    get_tower_requirements,
)
from .options import ScrapScrapOptions, Goal, UpgradeMode

import json
import pkgutil


raw_data = pkgutil.get_data(__name__, "data/upgrades.json")

if raw_data is None:
    raise FileNotFoundError("Missing upgrade database")

UPGRADES = json.loads(raw_data)

world_data = pkgutil.get_data(
    __name__, "data/world_locations.json"
)

if world_data is None:
    raise FileNotFoundError("Missing world location catalogue")

WORLD_LOCATIONS = json.loads(world_data)

PUZZLE_REQUIREMENTS = [
    get_exploration_requirements(location)
    for location in WORLD_LOCATIONS
    if location["type"] == "puzzle"
]

SAFE_REQUIREMENTS = [
    get_exploration_requirements(location)
    for location in WORLD_LOCATIONS
    if location["type"] == "safe"
]

trinket_data = pkgutil.get_data(
    __name__, "data/trinkets.json"
)

if trinket_data is None:
    raise FileNotFoundError("Missing Trinket catalogue")

TRINKETS = json.loads(trinket_data)

TRINKET_ITEM_IDS = {
    trinket["item_name"]: trinket["item_id"]
    for trinket in TRINKETS
}

WORLD_LOCATION_IDS = {
    location["name"]: location["location_id"]
    for location in WORLD_LOCATIONS
}

if len(WORLD_LOCATION_IDS) != len(WORLD_LOCATIONS):
    raise ValueError("Duplicate world location names detected")

if len(set(WORLD_LOCATION_IDS.values())) != len(WORLD_LOCATION_IDS):
    raise ValueError("Duplicate world location IDs detected")

UPGRADES_BY_ID = {
    upgrade["id"]: upgrade
    for upgrade in UPGRADES
}


OS_UPGRADES = 6

UPGRADE_LEVELS = {
    upgrade["id"]: upgrade["purchasable_max"]
    for upgrade in UPGRADES
    if upgrade["purchasable_max"] > 0
}


def get_required_os(upgrade, level):
    for os_level, cap in enumerate(
        upgrade["os_caps"], start=1
    ):
        if cap >= level:
            return os_level

    raise ValueError(
        f"No OS supports {upgrade['id']} level {level}"
    )
    
DISC_PURCHASES = []

for upgrade in UPGRADES:

    prices = upgrade["floppy_prices"][
        :upgrade["purchasable_max"]
    ]

    for level, cost in enumerate(prices, start=1):

        if cost <= 0:
            continue

        required_os = get_required_os(upgrade, level)

        DISC_PURCHASES.append((
            required_os,
            upgrade["item_id"],
            level,
            upgrade["id"],
            cost
        ))

DISC_PURCHASES.sort()

DISC_REQUIREMENTS = {}

total_disc_cost = 0

for _, _, level, upgrade_id, cost in DISC_PURCHASES:

    total_disc_cost += cost

    DISC_REQUIREMENTS[(upgrade_id, level)] = total_disc_cost

UPGRADE_ITEM_IDS = {}
UPGRADE_ITEM_COUNTS = {}
UPGRADE_LOCATION_IDS = {}
UPGRADE_LOCATION_RULES = {}

for upgrade_id, levels in UPGRADE_LEVELS.items():
    upgrade = UPGRADES_BY_ID[upgrade_id]
    
    if levels < 1 or levels > upgrade["purchasable_max"]:
        raise ValueError(
            f"Invalid upgrade count for {upgrade_id}: {levels}"
        )

    item_name = f"Progressive {upgrade['name']}"

    UPGRADE_ITEM_IDS[item_name] = upgrade["item_id"]
    UPGRADE_ITEM_COUNTS[item_name] = levels

    for level in range(1, levels + 1):
        location_name = f"{upgrade['name']} Level {level}"

        UPGRADE_LOCATION_IDS[location_name] = (
            upgrade["location_ids"][level - 1]
        )

        required_os = get_required_os(upgrade, level)

        UPGRADE_LOCATION_RULES[location_name] = (
            item_name,
            level,
            required_os,
            upgrade_id
        )



UPGRADE_ITEM_IDS["Progressive OS Upgrade"] = 527984200
UPGRADE_ITEM_COUNTS["Progressive OS Upgrade"] = OS_UPGRADES

for level in range(2, 2 + OS_UPGRADES):
    location_name = f"OS Level {level}"

    UPGRADE_LOCATION_IDS[location_name] = 527987000 + level

    UPGRADE_LOCATION_RULES[location_name] = (
        "Progressive OS Upgrade",
        level - 1,
        1,
        None
    )

SATELLITE_GATE_CUBES = (80, 700, 2000)

SATELLITE_LOCATION_IDS = {
    f"Satellite Download {download} "
    f"({SATELLITE_GATE_CUBES[download - 1]} Tower Cubes)":
        527991000 + download

    for download in range(
        1, len(SATELLITE_GATE_CUBES) + 1
    )
}

CLEANUP_LOCATION_BASE = 528000000


def cleanup_location_name(mark):
    return f"World Cleanup {mark / 10:g}%"


CLEANUP_LOCATION_IDS = {
    cleanup_location_name(mark):
        CLEANUP_LOCATION_BASE + mark

    for mark in range(1, 1001)
}

FILLER_ITEM_IDS = {
    "Rusty Bolt": 527984002,
    "Power Cell": 527984003,
    "Battery Refill": 527984004,
}

TRAP_ITEM_IDS = {
    "Scrap Spill Trap": 527984050,
    "Super Jump Trap": 527984051,
    "Static Trap": 527984052,
}

FILLER_WEIGHTS = {
    "Rusty Bolt": 90,
    "Power Cell": 2,
    "Battery Refill": 8,
}



class ScrapScrapItem(Item):
    
    game = "SCRAPSCRAP"



class ScrapScrapLocation(Location):
    
    game = "SCRAPSCRAP"



class ScrapScrapWorld(World):
    
    game = "SCRAPSCRAP"
    
    options_dataclass = ScrapScrapOptions
    options: ScrapScrapOptions
    
    item_name_to_id = {
        **UPGRADE_ITEM_IDS,
        **TRINKET_ITEM_IDS,
        **FILLER_ITEM_IDS,
        **TRAP_ITEM_IDS,
    }

    location_name_to_id = {
        **UPGRADE_LOCATION_IDS,
        **WORLD_LOCATION_IDS,
        **SATELLITE_LOCATION_IDS,
        **CLEANUP_LOCATION_IDS,
    }
    
    if len(location_name_to_id) != (
        len(UPGRADE_LOCATION_IDS)
        + len(WORLD_LOCATION_IDS)
        + len(SATELLITE_LOCATION_IDS)
        + len(CLEANUP_LOCATION_IDS)
    ):
        raise ValueError("Duplicate location names detected")

    if len(set(location_name_to_id.values())) != len(location_name_to_id):
        raise ValueError("Duplicate location IDs detected")
    
    def get_cleanup_marks(self):
        interval = self.options.percent_sanity.value

        if interval == 0:
            return range(0)

        return range(interval, 1001, interval)
    
    def get_enabled_location_ids(self):
        locations = {
            **UPGRADE_LOCATION_IDS,
            **WORLD_LOCATION_IDS,
            **SATELLITE_LOCATION_IDS,
        }

        for mark in self.get_cleanup_marks():
            name = cleanup_location_name(mark)

            locations[name] = CLEANUP_LOCATION_IDS[name]

        return locations
    
    def create_regions(self):
        region = Region("Menu", self.player, self.multiworld)
        
        for name, code in self.get_enabled_location_ids().items():
            region.locations.append(
                ScrapScrapLocation(
                    self.player,
                    name,
                    code,
                    region
                )
            )
            
        if self.options.goal.value in (
            Goal.option_satellite,
            Goal.option_both
        ):
            victory_location = ScrapScrapLocation(
                self.player,
                "Final Satellite Scan",
                None,
                region
            )

            victory_location.place_locked_item(
                ScrapScrapItem(
                    "Satellite Victory",
                    ItemClassification.progression,
                    None,
                    self.player
                )
            )

            region.locations.append(victory_location)
        
        self.multiworld.regions.append(region)
    
    
    def create_item(self, name):
        if name in UPGRADE_ITEM_COUNTS:
            if (
                name == "Progressive OS Upgrade"
                or self.uses_individual_upgrade_permissions()
            ):
                classification = ItemClassification.progression
            else:
                classification = ItemClassification.filler

        elif name in TRINKET_ITEM_IDS:
            if self.options.goal.value == Goal.option_satellite:
                classification = ItemClassification.useful
            else:
                classification = ItemClassification.progression
        elif name in TRAP_ITEM_IDS:
            classification = ItemClassification.trap
        else:
            classification = ItemClassification.filler

        return ScrapScrapItem(
            name,
            classification,
            self.item_name_to_id[name],
            self.player
        )
        
    def uses_individual_upgrade_permissions(self):
        return (
            self.options.upgrade_mode.value
            == UpgradeMode.option_progressive_permission
        )


    def get_upgrade_item_counts(self):
        if self.uses_individual_upgrade_permissions():
            return UPGRADE_ITEM_COUNTS

        return {
            "Progressive OS Upgrade": OS_UPGRADES
        }
    
    def create_items(self):
        items = []

        # Create all required upgrade items.
        for item_name, count in self.get_upgrade_item_counts().items():
            for _ in range(count):
                items.append(self.create_item(item_name))
        
        # Create one copy of every Trinket.
        for item_name in TRINKET_ITEM_IDS:
            items.append(self.create_item(item_name))

        # Calculate how many filler items are needed.
        location_count = len(self.get_enabled_location_ids())
        filler_count = location_count - len(items)

        if filler_count < 0:
            raise ValueError(
                "SCRAPSCRAP has more items than locations!"
            )

        # Fill the remaining spaces.
        trap_count = (
            filler_count *
            self.options.trap_percentage.value
        ) // 100

        # Generate traps.
        for _ in range(trap_count):
            trap_name = self.random.choice(
                list(TRAP_ITEM_IDS.keys())
            )

            items.append(self.create_item(trap_name))

        # Fill all remaining spaces.
        for _ in range(filler_count - trap_count):
            items.append(
                self.create_item(self.get_filler_item_name())
            )

        self.multiworld.itempool.extend(items)
    
    def get_filler_item_name(self):
        return self.random.choices(
            list(FILLER_WEIGHTS.keys()),
            weights=list(FILLER_WEIGHTS.values()),
            k=1
        )[0]
    
    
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

            location_name = (
                f"{required_upgrade['name']} Level 1"
            )

            # The prerequisite may not be in our test pool.
            if location_name not in UPGRADE_LOCATION_IDS:
                return False

            return self.get_location(location_name).can_reach(
                state
            )

        if mode in ("all", "unverified"):
            return all(
                can_purchase(required_id)
                for required_id in requirements
            )

        if mode == "any":
            return any(
                can_purchase(required_id)
                for required_id in requirements
            )

        raise ValueError(
            f"Unverified prerequisite mode: {upgrade_id}"
        )
    
    def has_required_trinkets(self, state):
        owned_count = sum(
            state.has(item_name, self.player)
            for item_name in TRINKET_ITEM_IDS
        )

        return owned_count >= self.get_required_trinket_count()
    
    def get_os_capped_permission_level(
        self, state, upgrade_id, os_level=None
    ):
        upgrade = UPGRADES_BY_ID[upgrade_id]

        if os_level is None:
            os_level = self.get_affordable_os_level(state)

        os_cap = upgrade["os_caps"][os_level - 1]

        if not self.uses_individual_upgrade_permissions():
            return os_cap

        item_name = f"Progressive {upgrade['name']}"

        permission_level = state.count(
            item_name, self.player
        )

        return min(permission_level, os_cap)
    
    def has_exploration_requirements(
        self, state, requirements, os_level=None
    ):
        if os_level is None:
            os_level = self.get_affordable_os_level(state)

        return all(
            self.get_os_capped_permission_level(
                state, upgrade_id, os_level
            ) >= required_level

            for upgrade_id, required_level
            in requirements.items()
        )
        
    def can_purchase_upgrade(
        self, state, item_name,
        level, required_os, upgrade_id
    ):
        affordable_os = self.get_affordable_os_level(state)

        if upgrade_id is None:
            return affordable_os >= level + 1

        return (
            self.has_upgrade_permission(
                state, item_name, level, upgrade_id
            )

            and affordable_os >= required_os

            and self.has_upgrade_prerequisites(
                state, upgrade_id
            )

            and self.has_required_discs(
                state, upgrade_id, level, affordable_os
            )
        )   
    
    def can_reach_tower_cubes(self, state, cubes):
        requirements = get_tower_requirements(cubes)

        if requirements is not None:
            return self.has_exploration_requirements(
                state,
                requirements
            )

        # Temporary late-game requirement.
        return (
            self.get_affordable_os_level(state) >= 7

            and all(
                state.has(item_name, self.player, count)
                for item_name, count
                in self.get_upgrade_item_counts().items()
            )
        )
    
    def has_required_power_cells(
        self, state, upgrade_id, level
    ):
        if upgrade_id is None:
            return True

        upgrade = UPGRADES_BY_ID[upgrade_id]

        # Include the costs of previous levels.
        required_cells = sum(
            upgrade["prices"][:level]
        )

        required_cubes = (
            required_cells * CUBES_PER_POWER_CELL
        )

        return self.can_reach_tower_cubes(
            state,
            required_cubes
        )
    
    def set_rules(self):
        for location_name, requirement in UPGRADE_LOCATION_RULES.items():

            item_name, level, required_os, upgrade_id = requirement

            set_rule(
                self.get_location(location_name),

                lambda state,
                    item_name=item_name,
                    level=level,
                    required_os=required_os,
                    upgrade_id=upgrade_id:

                    self.can_purchase_upgrade(
                        state,
                        item_name,
                        level,
                        required_os,
                        upgrade_id
                    )
            )

        for location in WORLD_LOCATIONS:
            requirements = get_exploration_requirements(location)

            set_rule(
                self.get_location(location["name"]),
                lambda state, requirements=requirements:
                    self.has_exploration_requirements(
                        state, requirements
                    )
            )
            
        for mark in self.get_cleanup_marks():
            required_cubes = (
                mark * TOWER_LOGIC_TARGET + 999
            ) // 1000

            set_rule(
                self.get_location(cleanup_location_name(mark)),
                lambda state, cubes=required_cubes:
                    self.can_reach_tower_cubes(state, cubes)
            )    
        
        for location_name, cubes in zip(
            SATELLITE_LOCATION_IDS,
            SATELLITE_GATE_CUBES
        ):
            set_rule(
                self.get_location(location_name),
                lambda state, cubes=cubes:
                    self.can_reach_tower_cubes(state, cubes)
            )
        
        needs_satellite = self.options.goal.value in (
            Goal.option_satellite,
            Goal.option_both
        )

        if needs_satellite:
            set_rule(
                self.get_location("Final Satellite Scan"),
                lambda state: (
                    self.get_affordable_os_level(state) == 7

                    and all(
                        state.has(item_name, self.player, count)
                        for item_name, count
                        in self.get_upgrade_item_counts().items()
                    )
                )
            )

        self.multiworld.completion_condition[self.player] = (
            lambda state: (
                not needs_satellite
                or state.has("Satellite Victory", self.player)
            )
            and self.has_required_trinkets(state)
        )
    
    def get_required_trinket_count(self):
        if self.options.goal.value == Goal.option_satellite:
            return 0

        return self.options.trinket_count.value
    
    def fill_slot_data(self):
        return {
            "goal": self.options.goal.value,
            "required_trinkets": self.get_required_trinket_count(),
            "upgrade_mode": self.options.upgrade_mode.value,
            "percent_sanity": self.options.percent_sanity.value,
        }
    
    def has_upgrade_permission(
        self, state, item_name, level, upgrade_id
    ):
        if (
            upgrade_id is not None
            and not self.uses_individual_upgrade_permissions()
        ):
            return True

        return state.has(item_name, self.player, level)
    
    def get_affordable_os_level(self, state):
        maximum_os = min(
            7,
            1 + state.count(
                "Progressive OS Upgrade", self.player
            )
        )

        os_level = 1
        ram_spent = 0

        while os_level < maximum_os:

            reachable_puzzles = sum(
                self.has_exploration_requirements(
                    state, requirements, os_level
                )
                for requirements in PUZZLE_REQUIREMENTS
            )

            available_ram = (
                reachable_puzzles * RAM_PER_PUZZLE
            )

            next_cost = OS_RAM_COSTS[os_level - 1]

            if available_ram < ram_spent + next_cost:
                break

            ram_spent += next_cost
            os_level += 1

        return os_level
    
    def get_available_discs(self, state, os_level):

        reachable_puzzles = sum(
            self.has_exploration_requirements(
                state, requirements, os_level
            )
            for requirements in PUZZLE_REQUIREMENTS
        )

        reachable_safes = sum(
            self.has_exploration_requirements(
                state, requirements, os_level
            )
            for requirements in SAFE_REQUIREMENTS
        )

        return (
            reachable_puzzles * DISCS_PER_PUZZLE
            + reachable_safes * DISCS_PER_SAFE
        )
    
    def has_required_discs(
        self, state, upgrade_id, level, os_level
    ):
        required_discs = DISC_REQUIREMENTS.get(
            (upgrade_id, level), 0
        )

        if required_discs == 0:
            return True

        return (
            self.get_available_discs(state, os_level)
            >= required_discs
        )