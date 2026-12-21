import csv
import json
from pathlib import Path
from collections import Counter

PROJECT_ROOT = Path(__file__).resolve().parents[1]

input_path = PROJECT_ROOT / "Tools" / "world_locations_named.csv"
output_path = PROJECT_ROOT / "Data" / "world_locations.json"

TYPE_MAP = {
    "Puzzle Robot": "puzzle",
    "Relic": "relic",
    "Vault": "safe"
}

if output_path.exists():
    raise FileExistsError("World catalogue already exists!")

with input_path.open(encoding="utf-8-sig", newline="") as file:
    rows = list(csv.DictReader(file))

locations = []

for row in rows:
    locations.append({
        "game_id": row["game_id"],
        "type": TYPE_MAP[row["type"]],
        "name": row["name"],
        "location_id": int(row["location_id"]),
        "x": float(row["x"]),
        "y": float(row["y"]),
        "z": float(row["z"]),
        "distance_from_spawn": float(row["distance_from_spawn"]),
        "direction_from_spawn": row["direction_from_spawn"],
        "distance_3d": float(row["distance_3d"]),
        "bearing_degrees": float(row["bearing_degrees"]),
        "height_from_spawn": float(row["height_from_spawn"]),
        "region": row["region"],
        "requirements": row["requirements"],
        "notes": row["notes"]
    })

# Check that all IDs and names are unique.
for field in ("game_id", "location_id", "name"):
    values = {location[field] for location in locations}

    if len(values) != len(locations):
        raise ValueError(f"Duplicate values in {field}")

output_path.write_text(
    json.dumps(locations, indent=4) + "\n",
    encoding="utf-8"
)

print(f"Exported {len(locations)} locations.")
print(Counter(location["type"] for location in locations))