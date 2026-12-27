"""Create a distributable SCRAPSCRAP APWorld from the local source."""

import argparse
from pathlib import Path
from zipfile import ZIP_DEFLATED, ZipFile

ROOT = Path(__file__).resolve().parents[1]
WORLD = ROOT / "apworld" / "scrapscrap"
CATALOGUES = ("upgrades.json", "trinkets.json", "world_locations.json")


def build(output):
    # Refuse to package a world that disagrees with the client catalogues.
    for filename in CATALOGUES:
        client = ROOT / "Data" / filename
        world = WORLD / "data" / filename
        if client.read_bytes() != world.read_bytes():
            raise ValueError(f"Client and APWorld catalogues differ: {filename}")

    output.parent.mkdir(parents=True, exist_ok=True)
    with ZipFile(output, "w", compression=ZIP_DEFLATED) as archive:
        for path in sorted(WORLD.rglob("*")):
            if path.is_file() and path.suffix in (".py", ".json"):
                # APWorlds contain the world's package folder at the ZIP root.
                archive.write(path, path.relative_to(WORLD.parent).as_posix())

    print(f"Created {output}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "--output", type=Path, default=ROOT / "release" / "scrapscrap.apworld"
    )
    build(parser.parse_args().output.resolve())
