# SCRAPSCRAP Archipelago

An unofficial Archipelago randomizer for the Standard game mode of SCRAPSCRAP,
using BepInEx 6 (Unity IL2CPP).

## What is in this repository?

- The C# plugin, which connects to Archipelago and patches the game.
- `apworld/scrapscrap/`, the Python world used by the Archipelago generator.
- The shared item and location catalogues in both `Data/` directories.
- Scripts to build the client and package the APWorld.

The Alpha supports puzzle bots, Trinkets, safes, stat upgrades, OS upgrades,
satellite downloads, optional cleanup checks, permanent rewards, filler and
traps. Goals are the final satellite, receiving a chosen number of Trinkets,
or both. Only Standard-mode saves bound to an AP run are randomized.

## Start here

| Document | Purpose |
| --- | --- |
| [Installation](docs/INSTALL.md) | Prerequisites, setup, save safety and connecting |
| [AI Disclosure](docs/AI_DISCLOSURE.md) | How I used AI and why |

This is an Alpha, not a supported stable release. Make a backup of your normal
game saves before testing. The logic requirements are provisional.


