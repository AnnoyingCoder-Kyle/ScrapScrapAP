from BaseClasses import (
    Item,
    Location,
    Region,
    ItemClassification
)
from Options import PerGameCommonOptions
from worlds.AutoWorld import World
from worlds.generic.Rules import set_rule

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

TEST_WORLD_GAME_IDS = {
    "ea22cc4adf31441483675aeb32726900",
    "3c486aa1c9ed430c829ad5e4e479ddcb",
    "c1b8c36e501a41c29d0acf5856f509cc",
    "272c55eaff7c494aa38dff627a32c520",
    "safe:4295319536",
    "safe:4295319647",
}

TEST_WORLD_LOCATION_IDS = {
    location["name"]: location["location_id"]
    for location in WORLD_LOCATIONS
    if location["game_id"] in TEST_WORLD_GAME_IDS
}

UPGRADES_BY_ID = {
    upgrade["id"]: upgrade
    for upgrade in UPGRADES
}


TEST_OS_UPGRADES = 2

TEST_UPGRADE_LEVELS = {
    "damage": 3,
    "stamina": 4,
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



UPGRADE_ITEM_IDS = {}
UPGRADE_ITEM_COUNTS = {}
UPGRADE_LOCATION_IDS = {}
UPGRADE_LOCATION_RULES = {}

for upgrade_id, levels in TEST_UPGRADE_LEVELS.items():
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
            required_os
        )



UPGRADE_ITEM_IDS["Progressive OS Upgrade"] = 527984200
UPGRADE_ITEM_COUNTS["Progressive OS Upgrade"] = TEST_OS_UPGRADES

for level in range(2, 2 + TEST_OS_UPGRADES):
    location_name = f"OS Level {level}"

    UPGRADE_LOCATION_IDS[location_name] = 527987000 + level

    UPGRADE_LOCATION_RULES[location_name] = (
        "Progressive OS Upgrade",
        level - 1,
        1
    )

SATELLITE_GATE_CUBES = (80, 700, 2000)

TEST_SATELLITE_DOWNLOADS = 1

TEST_SATELLITE_LOCATION_IDS = {
    f"Satellite Download {download} "
    f"({SATELLITE_GATE_CUBES[download - 1]} Tower Cubes)":
        527991000 + download
    for download in range(1, TEST_SATELLITE_DOWNLOADS + 1)
}



class ScrapScrapItem(Item):
    
    game = "SCRAPSCRAP"



class ScrapScrapLocation(Location):
    
    game = "SCRAPSCRAP"



class ScrapScrapWorld(World):
    
    game = "SCRAPSCRAP"
    
    options_dataclass = PerGameCommonOptions
    
    item_name_to_id = {
        **UPGRADE_ITEM_IDS,
        "Test Scrap": 527984001,
    }

    location_name_to_id = {
        **UPGRADE_LOCATION_IDS,
        **TEST_WORLD_LOCATION_IDS,
        **TEST_SATELLITE_LOCATION_IDS
    }
    
    def create_regions(self):
        region = Region("Menu", self.player, self.multiworld)
        
        for name, code in self.location_name_to_id.items():
            region.locations.append(
                ScrapScrapLocation(
                    self.player,
                    name,
                    code,
                    region
                )
            )
        self.multiworld.regions.append(region)
    
    
    def create_item(self, name):
        if name in UPGRADE_ITEM_COUNTS:
            classification = ItemClassification.progression
        else:
            classification = ItemClassification.filler

        return ScrapScrapItem(
            name,
            classification,
            self.item_name_to_id[name],
            self.player
        )
    
    def create_items(self):
        items = []

        # Create all required upgrade items.
        for item_name, count in UPGRADE_ITEM_COUNTS.items():
            for _ in range(count):
                items.append(self.create_item(item_name))

        # Calculate how many filler items are needed.
        location_count = len(self.location_name_to_id)
        filler_count = location_count - len(items)

        if filler_count < 0:
            raise ValueError(
                "SCRAPSCRAP has more items than locations!"
            )

        # Fill the remaining spaces.
        for _ in range(filler_count):
            items.append(
                self.create_item(self.get_filler_item_name())
            )

        self.multiworld.itempool.extend(items)
    
    def get_filler_item_name(self):
        return "Test Scrap"
    
    def set_rules(self):
        for location_name, requirement in UPGRADE_LOCATION_RULES.items():
            item_name, level, required_os = requirement

            set_rule(
                self.get_location(location_name),
                lambda state,
                    item_name=item_name,
                    level=level,
                    required_os=required_os:
                    state.has(item_name, self.player, level)
                    and (
                        required_os == 1
                        or state.has(
                            "Progressive OS Upgrade",
                            self.player,
                            required_os - 1
                        )
                    )
            )

        self.multiworld.completion_condition[self.player] = (
            lambda state: all(
                state.has(item_name, self.player, count)
                for item_name, count in UPGRADE_ITEM_COUNTS.items()
            )
        )