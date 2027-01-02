"""Build the Archipelago item and location tables from the shared JSON catalogues.

Keep numeric IDs stable even if names, descriptions or logic change. The C#
client uses those same IDs to grant items and submit location checks.
"""

import json
import pkgutil

from .logic import (
    MEGA_UPGRADE_IDS,
    UPGRADE_POWER_POINTS,
    calculate_upgrade_power,
    get_location_power_requirement
)


def load_catalogue(filename):
    # pkgutil works for both a source checkout and a packaged .apworld ZIP.
    raw = pkgutil.get_data(__package__, f"data/{filename}")
    if raw is None:
        raise FileNotFoundError(f"Missing SCRAPSCRAP catalogue: {filename}")
    return json.loads(raw)


def combine_id_tables(*tables):
    combined = {}
    for table in tables:
        if combined.keys() & table.keys():
            raise ValueError("Duplicate SCRAPSCRAP item or location name")
        combined.update(table)

    if len(set(combined.values())) != len(combined):
        raise ValueError("Duplicate SCRAPSCRAP item or location ID")
    return combined


UPGRADES = load_catalogue("upgrades.json")
WORLD_LOCATIONS = load_catalogue("world_locations.json")
TRINKETS = load_catalogue("trinkets.json")

UPGRADES_BY_ID = {upgrade["id"]: upgrade for upgrade in UPGRADES}

# Every upgrade must have exactly one defined power value.
missing_power_ids = set(UPGRADES_BY_ID) - set(UPGRADE_POWER_POINTS)
unexpected_power_ids = set(UPGRADE_POWER_POINTS) - set(UPGRADES_BY_ID)

if missing_power_ids or unexpected_power_ids:
    raise ValueError(
        f"Invalid upgrade power catalogue. "
        f"Missing: {missing_power_ids} | "
        f"Unexpected: {unexpected_power_ids}"
    )
    
# Maximum power available without purchasing Mega upgrades.
MAX_NORMAL_UPGRADE_POWER = calculate_upgrade_power({
    upgrade_id: upgrade["purchasable_max"]
    for upgrade_id, upgrade in UPGRADES_BY_ID.items()
    if upgrade_id not in MEGA_UPGRADE_IDS
})

# Maximum power including all Mega upgrades.
MAX_UPGRADE_POWER = calculate_upgrade_power({
    upgrade_id: upgrade["purchasable_max"]
    for upgrade_id, upgrade in UPGRADES_BY_ID.items()
})
    
TRINKET_ITEM_IDS = {trinket["item_name"]: trinket["item_id"] for trinket in TRINKETS}
WORLD_LOCATION_IDS = {
    location["name"]: location["location_id"] for location in WORLD_LOCATIONS
}

if len(UPGRADES_BY_ID) != len(UPGRADES):
    raise ValueError("Duplicate upgrade game IDs")
if len(TRINKET_ITEM_IDS) != len(TRINKETS):
    raise ValueError("Duplicate Trinket item names")
if len(WORLD_LOCATION_IDS) != len(WORLD_LOCATIONS):
    raise ValueError("Duplicate world location names")


# Calculate each location's required power once at startup.
WORLD_POWER_REQUIREMENTS = {
    location["name"]: get_location_power_requirement(location)
    for location in WORLD_LOCATIONS
}

# Resource-producing locations used by the progression calculator.
PUZZLE_POWER_REQUIREMENTS = tuple(
    WORLD_POWER_REQUIREMENTS[location["name"]]
    for location in WORLD_LOCATIONS
    if location["type"] == "puzzle"
)

SAFE_POWER_REQUIREMENTS = tuple(
    WORLD_POWER_REQUIREMENTS[location["name"]]
    for location in WORLD_LOCATIONS
    if location["type"] == "safe"
)

OS_UPGRADES = 6
OS_ITEM_NAME = "Progressive OS Upgrade"


def get_required_os(upgrade, level):
    """Return the first native OS level whose upgrade cap permits this purchase."""
    for os_level, cap in enumerate(upgrade["os_caps"], start=1):
        if cap >= level:
            return os_level
    raise ValueError(f"No OS supports {upgrade['id']} level {level}")


# Disc costs are cumulative in a stable order, not just the cost of a single
# purchase. This is a conservative approximation of the finite disc economy.
disc_purchases = []
for upgrade in UPGRADES:
    prices = upgrade["floppy_prices"][:upgrade["purchasable_max"]]
    for level, cost in enumerate(prices, start=1):
        if cost > 0:
            disc_purchases.append((
                get_required_os(upgrade, level),
                upgrade["item_id"],
                level,
                upgrade["id"],
                cost,
            ))

DISC_REQUIREMENTS = {}
total_disc_cost = 0
for _, _, level, upgrade_id, cost in sorted(disc_purchases):
    total_disc_cost += cost
    DISC_REQUIREMENTS[(upgrade_id, level)] = total_disc_cost

UPGRADE_ITEM_IDS = {}
UPGRADE_ITEM_COUNTS = {}
UPGRADE_LOCATION_IDS = {}
UPGRADE_LOCATION_RULES = {}

for upgrade in UPGRADES:
    upgrade_id = upgrade["id"]
    levels = upgrade["purchasable_max"]

    # Some raw native levels cannot be purchased. Their reserved IDs remain
    # in the shared catalogue but are not added to the AP world's locations.
    if levels < 0 or len(upgrade["location_ids"]) < levels or levels > upgrade["max_level"]:
        raise ValueError(f"Invalid upgrade location count for {upgrade_id}")
    if levels == 0:
        continue

    item_name = f"Progressive {upgrade['name']}"
    if item_name in UPGRADE_ITEM_IDS:
        raise ValueError(f"Duplicate upgrade item name: {item_name}")

    UPGRADE_ITEM_IDS[item_name] = upgrade["item_id"]
    UPGRADE_ITEM_COUNTS[item_name] = levels

    for level in range(1, levels + 1):
        location_name = f"{upgrade['name']} Level {level}"
        if location_name in UPGRADE_LOCATION_IDS:
            raise ValueError(f"Duplicate upgrade location: {location_name}")

        UPGRADE_LOCATION_IDS[location_name] = upgrade["location_ids"][level - 1]
        UPGRADE_LOCATION_RULES[location_name] = (
            item_name,
            level,
            get_required_os(upgrade, level),
            upgrade_id,
        )

UPGRADE_ITEM_IDS[OS_ITEM_NAME] = 527984200
UPGRADE_ITEM_COUNTS[OS_ITEM_NAME] = OS_UPGRADES

for level in range(2, 2 + OS_UPGRADES):
    location_name = f"OS Level {level}"
    UPGRADE_LOCATION_IDS[location_name] = 527987000 + level

    # A None upgrade ID distinguishes OS purchases from regular stat purchases.
    UPGRADE_LOCATION_RULES[location_name] = (OS_ITEM_NAME, level - 1, 1, None)

SATELLITE_GATE_CUBES = (80, 700, 2000)
SATELLITE_LOCATION_IDS = {
    f"Satellite Download {download} ({cubes} Tower Cubes)": 527991000 + download
    for download, cubes in enumerate(SATELLITE_GATE_CUBES, start=1)
}

CLEANUP_LOCATION_BASE = 528000000


def cleanup_location_name(mark):
    # Marks are tenths of a percent: 5% is 50, and full cleanup is 1000.
    return f"World Cleanup {mark / 10:g}%"


# The data package advertises all possible cleanup IDs. Individual seeds only
# instantiate the marks enabled by their Percentage Sanity option.
CLEANUP_LOCATION_IDS = {
    cleanup_location_name(mark): CLEANUP_LOCATION_BASE + mark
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

ITEM_IDS = combine_id_tables(UPGRADE_ITEM_IDS, TRINKET_ITEM_IDS, FILLER_ITEM_IDS, TRAP_ITEM_IDS)
BASE_LOCATION_IDS = combine_id_tables(
    UPGRADE_LOCATION_IDS, WORLD_LOCATION_IDS, SATELLITE_LOCATION_IDS
)
LOCATION_IDS = combine_id_tables(BASE_LOCATION_IDS, CLEANUP_LOCATION_IDS)
