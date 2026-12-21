import csv
import gzip
import json
from pathlib import Path

TOOLS_DIR = Path(__file__).resolve().parent

save_path = TOOLS_DIR / "scrap-save-1.json"
output_path = TOOLS_DIR / "world_locations_draft.csv"

# Avoid accidentally overwriting our location database.
if output_path.exists():
    raise FileExistsError("Location database already exists!")

# Read our game save.
raw_data = save_path.read_bytes()

# Decompress the save if necessary.
if raw_data.startswith(b"\x1f\x8b"):
    raw_data = gzip.decompress(raw_data)

save = json.loads(raw_data)

puzzle_ids = save["puzzles"]
relic_ids = save["relics"]

print(f"Found {len(puzzle_ids)} puzzle robots.")
print(f"Found {len(relic_ids)} relics.")


rows = []

def add_locations(game_ids, category, base_id,
                  existing_game_id, existing_ap_id):

    if existing_game_id not in game_ids:
        raise ValueError(
            f"Missing known {category} location!"
        )

    # Preserve our original test location.
    ordered_ids = [existing_game_id] + sorted(
        set(game_ids) - {existing_game_id}
    )

    for index, game_id in enumerate(ordered_ids, start=1):

        location_id = (
            existing_ap_id
            if game_id == existing_game_id
            else base_id + index - 1
        )

        rows.append({
            "game_id": game_id,
            "type": category,
            "name": f"{category} {index:02d}",
            "location_id": location_id,
            "x": "",
            "y": "",
            "z": "",
            "region": "",
            "requirements": "",
            "notes": ""
        })


add_locations(
    puzzle_ids,
    "Puzzle Robot",
    527988000,
    "ea22cc4adf31441483675aeb32726900",
    527985000
)

add_locations(
    relic_ids,
    "Relic",
    527989000,
    "c1b8c36e501a41c29d0acf5856f509cc",
    527985001
)


with output_path.open(
    "w", encoding="utf-8", newline=""
) as file:

    writer = csv.DictWriter(
        file,
        fieldnames=[
            "game_id",
            "type",
            "name",
            "location_id",
            "x",
            "y",
            "z",
            "region",
            "requirements",
            "notes"
        ]
    )

    writer.writeheader()
    writer.writerows(rows)

print(f"Exported {len(rows)} locations.")