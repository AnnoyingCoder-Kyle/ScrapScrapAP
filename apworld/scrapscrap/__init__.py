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

UPGRADES_BY_ID = {
    upgrade["id"]: upgrade
    for upgrade in UPGRADES
}

TEST_UPGRADE_LEVELS = {
    "damage": 2,
    "stamina": 2,
}


class ScrapScrapItem(Item):
    
    game = "SCRAPSCRAP"



class ScrapScrapLocation(Location):
    
    game = "SCRAPSCRAP"



class ScrapScrapWorld(World):
    
    game = "SCRAPSCRAP"
    
    options_dataclass = PerGameCommonOptions
    
    item_name_to_id = {
        "Progressive Damage": UPGRADES_BY_ID["damage"]["item_id"],
        "Test Scrap": 527984001,
    }
    
    location_name_to_id = {
        "Test Robot Puzzle": 527985000,
        "Test Trinkit": 527985001,
        "Damage Level 1": UPGRADES_BY_ID["damage"]["location_ids"][0],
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
        classification = (
            ItemClassification.progression
            if name == "Progressive Damage"
            else ItemClassification.filler
        )
        return ScrapScrapItem(
            name,
            classification,
            self.item_name_to_id[name],
            self.player
        )
    
    def create_items(self):
        self.multiworld.itempool.extend([
            self.create_item("Progressive Damage"),
            self.create_item("Progressive Damage"),
            self.create_item("Test Scrap"),
        ])
    
    
    def set_rules(self):
        set_rule(
            self.get_location("Damage Level 1"),
            lambda state: state.has(
                "Progressive Damage", self.player
            )
        )
        
        self.multiworld.completion_condition[self.player] = (
            lambda state: state.has(
                "Progressive Damage", self.player, 2
            )
        )