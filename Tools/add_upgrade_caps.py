import csv
import json
from pathlib import Path

PROJECT_ROOT = Path(__file__).resolve().parents[1]

catalog_path = PROJECT_ROOT / "Data" / "upgrades.json"
csv_path = PROJECT_ROOT / "Tools" / "UpgradeCaps-Slot1-OS7.csv"

# Load our existing upgrade catalogue.
upgrades = json.loads(catalog_path.read_text(encoding="utf-8"))

# Load the exported OS caps.
with csv_path.open(encoding="utf-8-sig", newline="") as file:
    rows = list(csv.DictReader(file))

caps_by_id = {
    row["id"]: row
    for row in rows
}

# Ensure both databases contain the same upgrade IDs.
if set(caps_by_id) != {upgrade["id"] for upgrade in upgrades}:
    raise ValueError("Upgrade IDs do not match!")

total_purchasable = 0

for upgrade in upgrades:
    row = caps_by_id[upgrade["id"]]

    caps = [
        int(row[f"os_{os}"])
        for os in range(1, 8)
    ]

    # Ensure our original maximum is still correct.
    if int(row["defined_max"]) != upgrade["max_level"]:
        raise ValueError(f"Maximum level mismatch: {upgrade['id']}")

    # Ensure the caps are valid and never decrease.
    if caps != sorted(caps):
        raise ValueError(f"Decreasing caps: {upgrade['id']}")

    if caps[0] < 0 or caps[-1] > upgrade["max_level"]:
        raise ValueError(f"Invalid caps: {upgrade['id']}")

    # Add the new information.
    upgrade["opens_at"] = int(row["opens_at"])
    upgrade["os_caps"] = caps
    upgrade["purchasable_max"] = caps[-1]

    total_purchasable += caps[-1]

# Validate our findings before saving.
if total_purchasable != 132:
    raise ValueError("Unexpected total purchasable levels!")

catalog_path.write_text(
    json.dumps(upgrades, indent=4) + "\n",
    encoding="utf-8"
)

print(f"Updated {len(upgrades)} upgrade categories.")
print(f"Total purchasable levels: {total_purchasable}")