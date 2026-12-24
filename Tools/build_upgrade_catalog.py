import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent

SOURCE = ROOT / "UpgradeCatalog.txt"
OUTPUT = ROOT / "Data" / "upgrades.json"

pattern = (
    r"Index:\s*(\d+)\s*\|\s*"
    r"ID:\s*(\w+)\s*\|\s*"
    r"Current:\s*(\d+)\s*\|\s*"
    r"Max:\s*(\d+)"
)

upgrades = []

text = SOURCE.read_text(encoding="utf-8-sig")

for match in re.finditer(pattern, text):
    index, stat_id, current, maximum = match.groups()

    index = int(index)
    maximum = int(maximum)

    upgrade = {
        "id": stat_id,
        "name": stat_id.replace("_", " ").title(),
        "max_level": maximum,
        "item_id": 527984100 + index,
        "location_ids": [
            527992000 + index * 100 + level
            for level in range(1, maximum + 1)
        ],
    }

    upgrades.append(upgrade)

assert len(upgrades) == 45
assert sum(u["max_level"] for u in upgrades) == 139

OUTPUT.parent.mkdir(parents=True, exist_ok=True)

if OUTPUT.exists():
    raise FileExistsError(
        "Upgrade database already exists. "
        "Do not regenerate assigned IDs automatically."
    )

OUTPUT.write_text(
    json.dumps(upgrades, indent=4),
    encoding="utf-8"
)

print(f"Upgrade categories: {len(upgrades)}")
print(f"Upgrade levels: {sum(u['max_level'] for u in upgrades)}")
print(f"Saved to: {OUTPUT}")