# Developer guide

## 1. The two halves of the mod

The APWorld determines what can be placed, where checks exist, what items are
progression, and what a player can logically reach. The C# plugin implements the
actual rules in the running game. Changes to one half often require the other
half to change too.

Logic is a prediction of feasible gameplay, not a wall added to the world.
Players can find ways to reach things out of logic; that is useful test feedback.
The client enforces purchase permissions and detects what actually happens.

## 2. Source map

| File or directory | Responsibility |
| --- | --- |
| `Plugin.cs` | BepInEx entry point, config, catalogues, Harmony installation, auto-connect |
| `APGameThread.cs` | Main-thread update loop; accepts a validated connection and processes pending items |
| `APSaveState.cs` | Central active-save gate and missed-check recovery |
| `UpgradePermissions.cs` | AP-owned permission counts (not purchased native levels) |
| `TrinketRewards.cs` | Restore and deliver AP-owned Trinkets, persist their ownership |
| `CleanupTracker.cs` | Read the native tower percentage and send reached milestones |
| `Archipelago/APClient.cs` | Login, identity/binding checks, activation, disconnect |
| `Archipelago/APClient.Items.cs` | Network callback, permission counts, deferred Trinket grants |
| `Archipelago/APClient.Locations.cs` | Common location submission and cleanup check batching |
| `Archipelago/APRunIdentity.cs` | Identity: seed, team, AP player slot and native save slot |
| `Archipelago/APRunData.cs` | JSON data format for the binding |
| `Archipelago/APRunStore.cs` | Read/write/replace local bindings safely |
| `Archipelago/APOneTimeItems.cs` | Item-history cursor, optional reward/trap delivery and persistence |
| `Archipelago/APGoalSettings.cs`, `APGoalTracker.cs` | Interpret slot data and report completion |
| `Archipelago/APUpgradeMode.cs` | Values of the two supported upgrade modes |
| `Data/` | Shared IDs, JSON definitions, catalogue loaders and constants |
| `Patches/` | Harmony hooks into native game functions |
| `Rewards/` | Actual filler and trap effects |
| `UI/` | In-game IMGUI menu, keyboard fields, layout, pause/input handling |
| `Compatibility/NullableAttributes.cs` | Compiler compatibility shim for local IL2CPP interop references |
| `apworld/scrapscrap/__init__.py` | World class, item pool, locations, rules, slot data |
| `apworld/scrapscrap/catalogs.py` | Load JSON and build all stable ID/name tables |
| `apworld/scrapscrap/logic.py` | Provisional progression requirements |
| `apworld/scrapscrap/options.py` | YAML options, defaults and help text |
| `scripts/` | Package the world and build a release locally |

## 3. Flow of a normal session

1. BepInEx invokes `Plugin.Load()`. The data tables are loaded, config is
   bound, Harmony hooks are applied, and Unity update/menu components are added.
2. Connect starts on a background task. AP sends slot settings and item
   history. We build a candidate binding and keep incoming item counts in
   dictionaries owned by that candidate session.
3. The worker queues activation. Unity's `APGameThread.Update()` checks the
   native save slot and commits the binding on the main thread. It publishes the
   session only once validated. This is why pending network callbacks must not
   change the game themselves.
4. Native save lifecycle hooks suspend AP until `GameSave.MarkPlaying`
   signals the save is ready. `APSaveState.IsActive` also checks the configured
   save and game mode. No AP checks or native rewards in unrelated saves.
5. A native action such as completing a puzzle calls a patched method. The patch
   looks up the matching ID and calls `SendLocation`. Missing/disabled checks
   are ignored when appropriate. Recovery repeats this lookup against native
   saved progress next time the bound save is ready.
6. Incoming permanent upgrade items become permission counts. Incoming Trinkets
   are queued until the bound Standard save can safely receive their native
   effect. Optional effects are processed by the one-time item cursor.
7. Tower progress and goal conditions are polled while the save is active.

## 4. Understanding Harmony

The IL2CPP assembly in `BepInEx/interop/` is a managed bridge to native code.
ILSpy often displays wrappers containing pointers and the keyword `unsafe`.
That means C# pointer operations are allowed in that particular method, not that
you must write unsafe code to call it.

A Harmony **Prefix** runs before the original method; a **Postfix** normally
runs after it. A boolean Prefix returning false skips the original method.
Only block a call when you understand what else it would do. Prefer patching a
successful purchase or completion event over a UI button click.

`UpgradePurchasePatch.cs` and `OSUpgradePatch.cs` are good examples:
they check the success result and the purchased level rather than treating an
attempted purchase as a successful check. The OS patch also compares the
previous level. Harmony's `__state` passes data between the
Prefix and Postfix for the same invocation; `__result` denotes the original
method's result. `ProgressionLog` is not the same class as `GameSave`:
the latter exposes persistent progress, whereas purchase hooks use
`StatUpgrades` to allow/deny native transactions.

Do not attach a new Harmony patch to a guessed name. Read the actual method
signature and test it with a small diagnostic first. After a game update,
regenerate the interop files and check target methods and parameter types.
Several native objects are Unity ECS entities; an entity that has been destroyed
is not necessarily null. Check the world, entity existence and component
availability before accessing it.

## 5. Stable IDs and the catalogues

Both sides have the same three JSON files:

- `upgrades.json`: game upgrade ID, name, AP item ID, level location IDs,
  native maximum and purchasable maximum.
- `world_locations.json`: persistent ID or safe key, type, check ID and human
  readable location name. Names describe distance/direction where applicable.
  The native type key for Trinkets is still `relic` intentionally.
- `trinkets.json`: AP item ID, native Trinket ID and its corresponding world
  location.

Make edits to the canonical files in C# `Data/`, then copy the matching files
into `apworld/scrapscrap/data/`. The packaging script refuses to build if they
differ. Do not renumber existing IDs, reuse reserved IDs, or rename items or
checks casually. AP generation and running seeds refer to these names and IDs.
Seven level IDs beyond the purchasable maximum are reserved, not removed from
the catalogue.

If you adjust thresholds for nearby puzzle bots or safes, edit `logic.py`;
you do not need to change the native location catalogue or client patches.
Keep the records of actual vanilla upgrade/OS caps in sync when changing them.

## 6. Add a filler or trap

1. Pick an unused stable item ID. Add the item and its classification to the
   APWorld tables, and add it to the appropriate filler selection list.
2. Add the same ID to `Data/OneTimeItemData.cs`.
3. Implement the effect in `Rewards/FillerRewards.cs` or `TrapRewards.cs`.
   Return true only if it was successfully applied. Returning false retries
   later when the player is ready.
4. Add the constant to the dispatch and known-optional-effect lists in
   `APOneTimeItems.cs`. Do not add a permanent progression item to this
   optional retry/skip system.
5. Test receiving the item in gameplay, on the main menu, while disconnected,
   after rejoining, and while the correct save is not active.
6. Confirm filler cannot be required to reach a check. For example, spawned
   power cells should save time, not serve as a required part of progression.

## 7. Add a location or adjust an option

For a location, discover the exact native completion event and persistent save
field. Add a stable ID to the relevant catalogue and add a patch that calls the
common submission helper only on successful completion. Add native recovery
if that event is persisted. Add a matching world location and access rule; make
sure the item pool can fill the resulting number of locations.

For an option, define it in `options.py`, include it in the dataclass, and
use it in the world rules/item pool. If it changes client behaviour, include
its value in `fill_slot_data()` and read/validate it on login in C#. Keep old
numeric values stable. Regenerate the YAML template and test every choice.

## 8. Save and item state

The AP binding lives in `BepInEx/config/ScrapScrapAP/slot-N.json`. It stores
schema version, run identity, allowed upgrade mode, received Trinket IDs and
the one-time item cursor. It is distinct from the game's native save.
Replacement backs up the old AP JSON under `Backups/`; it never deletes the
native save. Do not manually edit these files while the mod is running.

- **Permanent items:** count/rebuild upgrade permissions from the received
  history; count unique Trinkets, and separately persist their delivered native
  ownership. Buying an upgrade is distinct from receiving permission to buy it.
- **One-time items:** the cursor is an index into the full received item list,
  not a count of just traps or filler. Use the greater local/server cursor for a
  clean sequential takeover. Optional effects retry when temporarily unavailable;
  a known effect can be skipped after 30 eligible failed attempts. Unknown item
  IDs block the cursor so a mismatched APWorld is not silently ignored.
- **Native progress:** a new save does not inherit exploration, purchases,
  tower progress or earned RAM/Discs from an old player's native save.

The server cursor and local file are not a transaction with the game. A crash
during an effect or before cursor persistence can still replay/lose an optional
effect. Do not claim exact-once across crashes or concurrent clients.

## 9. Build and debug in VS Code

Open the directory containing `ScrapScrapAP.csproj`. Run the game with
BepInEx first. Your installed .NET SDK must support building for net6.0; an
appropriate targeting pack and NuGet restore are required. The default
`GamePath` matches the original development machine; change it on the command
line instead of rewriting every DLL reference.

```powershell
dotnet build ScrapScrapAP.csproj -c Release "-p:GamePath=D:\SteamLibrary\steamapps\common\SCRAPSCRAP"
```

Copy the resulting plugin files from `bin/Release/net6.0/` into the plugin
directory, including the dependency DLLs and Data folder. Close the game
before copying. Do not distribute the game/engine/BepInEx interop DLLs.
The release script instead stages the allowed files and creates client/world
packages without touching the game.

```powershell
.\scripts\Build-Alpha.ps1 -GamePath "D:\SteamLibrary\steamapps\common\SCRAPSCRAP"
python .\scripts\build_apworld.py
```

The Python script uses only the standard library and creates
`release/scrapscrap.apworld`. It does not generate a seed; run the real
Archipelago generator to test the packaged world.

Common debugging sequence:

- Read the first error, not the entire cascade. Match the path and line.
- Confirm `using` directives and `HintPath` reference the correct assembly.
- `CS0246` typically means a type is not found; check spelling and namespace.
- `CS0012` means an assembly defining a used type is missing.
- If the IL2CPP nullable-attribute compiler problem returns, keep the shim
  intact and inspect the interop references rather than copying system DLLs.
- Use debug logs for polls/recovery, info for meaningful events, and warnings or
  errors for actionable failures. Remove repetitive diagnostic patches when done.
- `BepInEx/LogOutput.log` is the persistent client log.

Before releasing, update the csproj version, numeric BepInEx plugin version and
package name together. Commit the source and catalogues, not local bin/obj
outputs, native saves or generated interop files. Run the actual generator,
then the regression checklist. Verify the dependency notices for the bundled
NuGet libraries (Archipelago.MultiClient.Net and Newtonsoft.Json) and include
their applicable license/notice files in a public client distribution.
