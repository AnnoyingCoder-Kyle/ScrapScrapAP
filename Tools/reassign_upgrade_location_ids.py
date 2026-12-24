import json
import sys
from pathlib import Path


path = Path(sys.argv[1])

upgrades = json.loads(
    path.read_text(encoding="utf-8")
)

ITEM_ID_BASE = 527984100
LOCATION_ID_BASE = 527992000

for upgrade in upgrades:
    index = upgrade["item_id"] - ITEM_ID_BASE

    if not 0 <= index < 45:
        raise ValueError(
            f"Unexpected upgrade index: {index}"
        )

    upgrade["location_ids"] = [
        LOCATION_ID_BASE + index * 100 + level
        for level in range(1, upgrade["max_level"] + 1)
    ]

path.write_text(
    json.dumps(upgrades, indent=4) + "\n",
    encoding="utf-8"
)

print(f"Updated {len(upgrades)} upgrade categories.")