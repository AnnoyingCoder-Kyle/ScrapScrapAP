import csv
from pathlib import Path

TOOLS_DIR = Path(__file__).resolve().parent

draft_path = TOOLS_DIR / "world_locations_draft.csv"
scan_path = TOOLS_DIR / "WorldScannables-Slot2.csv"
output_path = TOOLS_DIR / "world_locations.csv"

if output_path.exists():
    raise FileExistsError("Merged location database already exists!")

with draft_path.open(encoding="utf-8-sig", newline="") as file:
    reader = csv.DictReader(file)
    locations = list(reader)
    fields = list(reader.fieldnames)

with scan_path.open(encoding="utf-8-sig", newline="") as file:
    scannables = list(csv.DictReader(file))

scannables_by_id = {
    row["game_id"]: row
    for row in scannables
    if row["game_id"]
}

for location in locations:
    game_id = location["game_id"]

    if game_id not in scannables_by_id:
        raise ValueError(f"Missing location: {game_id}")

    scannable = scannables_by_id[game_id]

    for axis in ("x", "y", "z"):
        location[axis] = scannable[axis]

print(f"Matched {len(locations)} existing locations.")


vaults = sorted(
    (
        row for row in scannables
        if row["type"] == "Safe"
    ),
    key=lambda row: int(row["game_id"].split(":")[1])
)

for index, vault in enumerate(vaults, start=1):
    location = {field: "" for field in fields}

    location.update({
        "game_id": vault["game_id"],
        "type": "Vault",
        "name": f"Vault {index:02d}",
        "location_id": 527990000 + index,
        "x": vault["x"],
        "y": vault["y"],
        "z": vault["z"]
    })

    locations.append(location)

print(f"Added {len(vaults)} vault locations.")


fields.extend([
    "distance_from_spawn",
    "direction_from_spawn"
])

if len(locations) != 52:
    raise ValueError("Unexpected location count!")

with output_path.open(
    "w", encoding="utf-8", newline=""
) as file:

    writer = csv.DictWriter(file, fieldnames=fields)
    writer.writeheader()
    writer.writerows(locations)

print(f"Exported {len(locations)} locations.")