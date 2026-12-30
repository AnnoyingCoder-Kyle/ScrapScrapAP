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

# Used in generation logic only. The client computes cleanup from the game's
# actual LevelCleanup data instead of this estimate.
TOWER_LOGIC_TARGET = 26000

TOWER_REQUIREMENTS = (
    (80, {}),
    (700, {"battery": 2, "damage": 2}),
    (2000, {"battery": 4, "damage": 3}),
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
