import json
from pathlib import Path
import sys

source = Path(sys.argv[1])

with source.open(encoding="utf-8") as file:
    trinkets = json.load(file)

for trinket in trinkets:
    location_id = trinket["location_id"]

    if location_id == 527985001:
        index = 0

    elif 527989001 <= location_id <= 527989017:
        index = location_id - 527989000

    else:
        raise ValueError(
            f"Unexpected trinket location: {location_id}"
        )

    trinket["item_id"] = 527984300 + index
    trinket["item_name"] = f"Trinket: {trinket['name']}"

output = source.with_name("trinkets-with-ids.json")

with output.open("w", encoding="utf-8") as file:
    json.dump(trinkets, file, indent=4)

print(f"Created {len(trinkets)} trinket definitions.")
print(f"Saved to: {output}")