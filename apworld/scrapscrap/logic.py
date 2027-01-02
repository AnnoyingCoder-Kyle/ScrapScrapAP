"""Provisional Alpha exploration and tower requirements.

Distances are measured from the native home spawn in game units. Each band
contains a maximum distance, required Battery purchases and required Damage
purchases. These are conservative estimates, not exact battery simulations.
"""

RAM_PER_PUZZLE = 2
DISCS_PER_PUZZLE = 2
DISCS_PER_SAFE = 4

# Costs of advancing from OS 1 through OS 7.
OS_RAM_COSTS = (2, 2, 4, 4, 5, 6)

# Native Mega upgrades require 95% of regular upgrade levels.
MEGA_UNLOCK_PERCENT = 95

MEGA_UPGRADE_IDS = {
    "mega_magnet",
    "mega_black_hole",
    "mega_compact",
    "mega_robot_battery",
}

# Points contributed by each purchasable upgrade level.
UPGRADE_POWER_POINTS = {
    # Core player upgrades
    "damage": 4,
    "attack": 3,
    "speed": 3,
    "stamina": 2,
    "battery": 4,
    "scrap": 1,
    "cube": 1,
    "chain": 3,
    "auto_collect": 3,

    # Compaction and movement
    "compact": 5,
    "compact_cooldown": 2,
    "compact_battery": 5,
    "boost_jump": 2,
    "boost_jump_cooldown": 1,

    # Combat abilities
    "energy_blast": 5,
    "blast_cooldown": 3,
    "blast_radius": 3,
    "cluster_blast": 4,
    "black_hole": 4,
    "ground_pound": 4,
    "shockwave_swing": 4,

    # Scanner
    "scanner": 1,

    # Robots
    "scrap_bot": 4,
    "bot_knuckles": 3,
    "scrap_bot_plus": 3,
    "transport_bot": 3,
    "transport_plus": 1,
    "compact_bot": 3,
    "compact_bot_plus": 3,
    "power_bot": 3,
    "power_plus": 1,
    "robot_speed": 2,
    "robot_battery": 2,
    "warp_home": 2,

    # Press
    "press_batch": 2,
    "press_instant": 4,

    # Magnet and crane
    "magnet": 4,
    "magnet_strength": 2,
    "magnet_cooldown": 2,
    "auto_magnet": 4,
    "auto_crane": 3,

    # Mega upgrades
    "mega_magnet": 5,
    "mega_black_hole": 5,
    "mega_compact": 5,
    "mega_robot_battery": 5,
}

EXPLORATION_BANDS = {
    "puzzle": [
        (45, 0, 0),
        (75, 2, 0),
        (100, 3, 0),
        (120, 4, 0),
        (140, 6, 0),
        (float("inf"), 8, 0),
    ],
    "relic": [
        (45, 2, 0),
        (65, 3, 0),
        (90, 4, 0),
        (120, 6, 0),
        (140, 8, 0),
        (float("inf"), 10, 0),
    ],
    "safe": [
        (55, 3, 2),
        (75, 4, 2),
        (95, 5, 2),
        (120, 7, 3),
        (145, 9, 4),
        (float("inf"), 11, 4),
    ],
}

# Exceptions to distance-based logic can use a native game ID, for example:
# "<game_id>": {"battery": 3, "damage": 2}
LOCATION_OVERRIDES = {
    "272c55eaff7c494aa38dff627a32c520":{"battery": 0, "damage": 0},
}

# Reference cleanup target measured in Standard mode.
TOWER_LOGIC_TARGET = 25682

TOWER_REQUIREMENTS = (
    (80, {}),
    (700, {"battery": 2, "damage": 2}),
    (2000, {"battery": 4, "damage": 3}),
)


def calculate_upgrade_power(purchased_levels):
    """Calculate power from logically purchasable upgrade levels."""
    return sum(
        points * purchased_levels.get(upgrade_id, 0)
        for upgrade_id, points in UPGRADE_POWER_POINTS.items()
    )


def get_tower_requirements(cubes):
    for maximum_cubes, requirements in TOWER_REQUIREMENTS:
        if cubes <= maximum_cubes:
            return requirements

    # Larger cube targets use the conservative late-game rule in the world.
    return None


def get_exploration_requirements(location):
    game_id = location["game_id"]

    if game_id in LOCATION_OVERRIDES:
        return LOCATION_OVERRIDES[game_id]

    distance = location["distance_3d"]
    for max_distance, battery, damage in EXPLORATION_BANDS[location["type"]]:
        if distance <= max_distance:
            return {"battery": battery, "damage": damage}

    raise ValueError(f"No exploration rule for {location['name']}")
