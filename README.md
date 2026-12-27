# SCRAPSCRAP Archipelago

An unofficial Archipelago randomizer for the Standard game mode of SCRAPSCRAP,
using BepInEx 6 (Unity IL2CPP). Version 0.1.0-alpha.1.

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
| [Developer guide](docs/DEVELOPER_GUIDE.md) | Build the project, understand the source and make changes |
| [Alpha testing](docs/ALPHA_TESTING.md) | Test checklist and useful bug/logic reports |
| [Review and changes](docs/CHANGE_REPORT.md) | What changed from the pre-Alpha source |
| [Validation](docs/VALIDATION.md) | What was tested and what still needs testing |

This is an Alpha, not a supported stable release. Make a backup of your normal
game saves before testing. The logic requirements are provisional.

## Build locally

From this directory, with BepInEx set up in your local game installation:

```powershell
dotnet build ScrapScrapAP.csproj -c Release "-p:GamePath=D:\SteamLibrary\steamapps\common\SCRAPSCRAP"
```

For the complete client ZIP and APWorld:

```powershell
.\scripts\Build-Alpha.ps1 -GamePath "D:\SteamLibrary\steamapps\common\SCRAPSCRAP"
```

Use the actual game directory on your machine. The script writes into
`release/` and does not install anything into the game. The source archive
does not contain a rebuilt plugin or proprietary game assemblies.
