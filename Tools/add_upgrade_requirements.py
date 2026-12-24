import json
from pathlib import Path
import sys

catalog_path = Path(sys.argv[1])
costs_path = Path(sys.argv[2])
output_path = catalog_path.with_name(
    "upgrades-with-requirements.json"
)

with catalog_path.open(encoding="utf-8") as file:
    upgrades = json.load(file)

with costs_path.open(encoding="utf-8") as file:
    costs = json.load(file)

costs_by_id = {
    upgrade["id"]: upgrade
    for upgrade in costs["upgrade_costs"]
}

for upgrade in upgrades:
    upgrade_id = upgrade["id"]
    source = costs_by_id[upgrade_id]

    requirements = source["requires"]

    upgrade["requires"] = requirements
    upgrade["prices"] = source["prices"]
    upgrade["ram_prices"] = source["ram_prices"]
    upgrade["floppy_prices"] = source["floppy_prices"]

    if not requirements:
        upgrade["requirement_mode"] = "none"

    elif len(requirements) == 1:
        upgrade["requirement_mode"] = "all"

    elif upgrade_id in ("robot_speed", "robot_battery"):
        upgrade["requirement_mode"] = "any"

    else:
        upgrade["requirement_mode"] = "unverified"

with output_path.open("w", encoding="utf-8") as file:
    json.dump(upgrades, file, indent=4)

print(f"Updated {len(upgrades)} upgrade definitions.")
print(f"Saved to: {output_path}")