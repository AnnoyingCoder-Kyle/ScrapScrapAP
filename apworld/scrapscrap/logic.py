"""Upgrade Power requirements for SCRAPSCRAP.

Upgrade Power estimates a player's exploration and cleaning capabilities
based on the upgrades they can reasonably purchase.

These values are provisional and may be adjusted following playtesting.
"""

from dataclasses import dataclass

@dataclass
class PowerProgression:
    os_level: int
    levels: dict[str, int]
    power: int
    reachable_puzzles: int
    reachable_safes: int
    total_ram: int
    total_discs: int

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

# Maximum distance and required Upgrade Power.
POWER_EXPLORATION_BANDS = {
    "puzzle": [
        (45, 0),
        (75, 12),
        (100, 25),
        (120, 40),
        (140, 60),
        (float("inf"), 85),
    ],

    "relic": [
        (45, 8),
        (75, 18),
        (100, 32),
        (120, 48),
        (140, 70),
        (float("inf"), 100),
    ],

    "safe": [
        (45, 15),
        (75, 25),
        (100, 40),
        (120, 60),
        (140, 85),
        (float("inf"), 120),
    ],
}

# Individual location exceptions, identified by native game ID.
POWER_LOCATION_OVERRIDES = {}

def get_location_power_requirement(location):
    game_id = location["game_id"]

    if game_id in POWER_LOCATION_OVERRIDES:
        return POWER_LOCATION_OVERRIDES[game_id]

    distance = location["distance_3d"]

    for max_distance, required_power in POWER_EXPLORATION_BANDS[
        location["type"]
    ]:
        if distance <= max_distance:
            return required_power

    raise ValueError(
        f"No power requirement for {location['name']}"
    )



# Reference cleanup target measured in Standard mode.
TOWER_LOGIC_TARGET = 25682

# Power required to logically complete the world.
SATELLITE_GOAL_POWER = 200

# Upgrade Power and the maximum reasonably obtainable tower cubes.
CLEANUP_POWER_CURVE = (
    (0, 80),
    (20, 700),
    (50, 2000),
    (100, TOWER_LOGIC_TARGET // 4),
    (150, TOWER_LOGIC_TARGET // 2),
    (SATELLITE_GOAL_POWER, TOWER_LOGIC_TARGET),
)


def get_maximum_tower_cubes(power):
    # Preserve the starting cleanup allowance.
    if power <= CLEANUP_POWER_CURVE[0][0]:
        return CLEANUP_POWER_CURVE[0][1]

    # Calculate the cube allowance between adjacent milestones.
    for (start_power, start_cubes), (end_power, end_cubes) in zip(
        CLEANUP_POWER_CURVE,
        CLEANUP_POWER_CURVE[1:]
    ):
        if power <= end_power:
            return start_cubes + (
                (power - start_power)
                * (end_cubes - start_cubes)
            ) // (end_power - start_power)

    # Never exceed the complete world target.
    return CLEANUP_POWER_CURVE[-1][1]


def calculate_upgrade_power(purchased_levels):
    """Calculate power from logically purchasable upgrade levels."""
    return sum(
        points * purchased_levels.get(upgrade_id, 0)
        for upgrade_id, points in UPGRADE_POWER_POINTS.items()
    )

