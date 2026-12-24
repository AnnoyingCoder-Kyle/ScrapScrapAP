# Each entry contains:
# Maximum distance, required Battery purchases, required Damage purchases.

RAM_PER_PUZZLE = 2

DISCS_PER_PUZZLE = 2
DISCS_PER_SAFE = 4

OS_RAM_COSTS = (
    2,  # OS Level 2
    2,  # OS Level 3
    4,  # OS Level 4
    4,  # OS Level 5
    5,  # OS Level 6
    6,  # OS Level 7
)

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

LOCATION_OVERRIDES = {
    # Individual location requirements go here.
}

CUBES_PER_POWER_CELL = 3

TOWER_LOGIC_TARGET = 26000

TOWER_REQUIREMENTS = (
    (80, {}),

    (700, {
        "battery": 2,
        "damage": 2,
    }),

    (2000, {
        "battery": 4,
        "damage": 3,
    }),
)


def get_tower_requirements(cubes):
    for maximum_cubes, requirements in TOWER_REQUIREMENTS:
        if cubes <= maximum_cubes:
            return requirements

    return None




def get_exploration_requirements(location):
    game_id = location["game_id"]

    if game_id in LOCATION_OVERRIDES:
        return LOCATION_OVERRIDES[game_id]

    location_type = location["type"]
    distance = location["distance_3d"]

    for max_distance, battery, damage in EXPLORATION_BANDS[
        location_type
    ]:
        if distance <= max_distance:
            return {
                "battery": battery,
                "damage": damage,
            }

    raise ValueError(
        f"No exploration rule for {location['name']}"
    )