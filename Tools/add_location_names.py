import csv
import math
from collections import defaultdict
from pathlib import Path

TOOLS_DIR = Path(__file__).resolve().parent

input_path = TOOLS_DIR / "world_locations.csv"
output_path = TOOLS_DIR / "world_locations_named.csv"

SPAWN_X = -12.91
SPAWN_Y = -16.994051
SPAWN_Z = -8.860001

DIRECTIONS = [
    "N", "NE", "E", "SE",
    "S", "SW", "W", "NW"
]

DISPLAY_NAMES = {
    "Puzzle Robot": "Puzzle Robot",
    "Relic": "Trinket",
    "Vault": "Safe"
}

if output_path.exists():
    raise FileExistsError("Named location database already exists!")


def calculate_location(x, y, z):
    dx = x - SPAWN_X
    dy = y - SPAWN_Y
    dz = z - SPAWN_Z

    horizontal_distance = math.hypot(dx, dz)
    distance_3d = math.sqrt(dx**2 + dy**2 + dz**2)

    bearing = math.degrees(
        math.atan2(dx, dz)
    ) % 360

    direction_index = int((bearing + 22.5) // 45) % 8
    direction = DIRECTIONS[direction_index]

    return horizontal_distance, distance_3d, bearing, direction, dy


with input_path.open(encoding="utf-8-sig", newline="") as file:
    reader = csv.DictReader(file)
    locations = list(reader)
    fields = list(reader.fieldnames)

fields.extend([
    "distance_3d",
    "bearing_degrees",
    "height_from_spawn"
])

name_groups = defaultdict(list)

for location in locations:
    distance, distance_3d, bearing, direction, height = (
        calculate_location(
            float(location["x"]),
            float(location["y"]),
            float(location["z"])
        )
    )

    location["distance_from_spawn"] = round(distance, 3)
    location["distance_3d"] = round(distance_3d, 3)
    location["direction_from_spawn"] = direction
    location["bearing_degrees"] = round(bearing, 1)
    location["height_from_spawn"] = round(height, 3)

    name = (
        f"{DISPLAY_NAMES[location['type']]} - "
        f"{distance:.0f}m {direction} of Spawn"
    )

    name_groups[name].append(location)
    
    
for name, group in name_groups.items():
    if len(group) == 1:
        group[0]["name"] = name
        continue

    # Sort duplicate locations by height, then by ID.
    group.sort(
        key=lambda location: (
            float(location["y"]),
            location["game_id"]
        )
    )

    if len(group) == 2 and (
        float(group[1]["y"]) - float(group[0]["y"]) >= 1
    ):
        group[0]["name"] = f"{name} (Lower)"
        group[1]["name"] = f"{name} (Upper)"
    else:
        for index, location in enumerate(group, start=1):
            location["name"] = f"{name} ({index})"



names = {location["name"] for location in locations}

if len(names) != len(locations):
    raise ValueError("Duplicate location names detected!")

with output_path.open(
    "w", encoding="utf-8", newline=""
) as file:
    writer = csv.DictWriter(file, fieldnames=fields)
    writer.writeheader()
    writer.writerows(locations)

print(f"Named {len(locations)} locations.")