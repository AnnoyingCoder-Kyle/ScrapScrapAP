# Pre-Alpha code review and cleanup

Reviewed snapshot: the supplied SCRAPSCRAP AP source archive, December 2026.
Proposed release: **0.1.0-alpha.1**.

This is a source cleanup, not a new feature release. The emphasis is on making
the existing mod easier to understand, removing lesson-era diagnostics and
reviewing the highest-risk connection, save and item-delivery code. The original
archive has not been overwritten.

## What has been preserved

- All three game catalogues, byte for byte, on both the C# and Python sides.
- Every generated AP item/location ID and name, including table order.
- Both upgrade modes, the existing goal options and numeric YAML values.
- All current exploration thresholds, native-level caps, upgrade prerequisites,
  RAM and Disc requirements, tower thresholds and item/filler selection weights.
- 45 stat categories with 139 defined levels, of which **132 are purchasable**.
  Seven IDs for non-purchasable levels remain reserved in the catalogue.
- 193 normal checks: 132 upgrades, 6 OS upgrades, 14 puzzle bots, 18 Trinkets,
  20 safes and 3 satellite downloads. Percentage sanity adds up to 1000 more.
- 70 AP item types in the current item name table, with 1193 possible locations.
- Native Standard-mode restrictions, AP Trinket rewards, optional effects,
  both save/seed identity and server cursor formats, and the existing
  connection flow.
- The plugin GUID `scrapscrap.archipelago`, config keys, save-binding paths,
  JSON field names and cursor key.
- Exact live Harmony targets for the functional patches.

The original C# source contained 54 files and about 5,379 lines. The cleaned
source has 49 C# files and about 4,138 lines, despite splitting some larger
files and adding explanatory comments. This reduction is primarily from removing
diagnostics, repeated code and excessive multi-line boilerplate. The Python
world is now separated into catalogues, logic, options and world methods.

## Source organization and important comments

| Area | Change |
| --- | --- |
| Connection | Split APClient into connection, items and location partial-class files. |
| Save recovery | Independent methods for world, purchase and satellite checks. |
| APWorld | Separate static tables and provisional logic from the world implementation. |
| Catalogues | Shared file loader, validation of IDs/level ranges, no duplicate file-loading boilerplate. |
| Menu | Connection and Overview are the only visible Alpha tabs. Future tab names are kept for development. |
| Rewards | Simplified delivery/dispatch code and explained native ECS copies, persistence and gating. |
| Project | Consistent file/namespace naming, ordered using statements, four-space formatting, .editorconfig and .gitignore. |
| Build | Corrected duplicated reference names in the csproj; configurable game directory; local build and APWorld packaging scripts. |
| Comments | Explain why a gate, index calculation, callback, retry, state restoration or native bridge exists. Avoid comments that merely repeat an assignment. |

## Files removed from the source deliverable

| Removed | Why |
| --- | --- |
| `bin/`, `obj/`, Python `__pycache__/` | Generated output, not source. Includes old DLLs and build caches. |
| `Tools/` | Historical data collection/merge helpers, intermediate CSVs/JSON and a sample native save. The finished catalogues are retained. Keep your original archive for future recataloguing. |
| `UpgradeCatalog.txt` | Old exported catalogue. |
| `Data/UpgradeCosts.json`, `Data/upgrades-with-requirements.json` | Intermediate sources already represented in the runtime upgrade catalogue. |
| `Patches/SaveResetDiagnosticPatch.cs` | Logging-only native save-reset hooks. |
| `Patches/SpawnDiagnosticPatch.cs` | Diagnostic base/spawn position logging. |
| `Patches/TrinketDiagnosticPatch.cs` | Diagnostic Trinket logging. |
| `Patches/UpgradeCostDiagnosticPatch.cs` | Runtime export/diagnostics of upgrade cost data. |
| `Patches/UpgradePatch.cs` | Logging-only purchase hook; actual gate/check remains in UpgradePurchasePatch. |
| `Patches/VictoryDiagnosticPatch.cs` | Logging-only victory hook; APGoalTracker reports the goal. |
| `Patches/WorldLocationDiagnosticPatch.cs` | Discovery/export hook; the finished world catalogue remains. |
| `GameThreadQueue.cs` | Redundant queue once permissions use per-session data and are processed on Unity's thread. |

Also removed unused members and duplicated helpers. The unused Python
`has_required_power_cells` helper and its constant did not participate in
actual access rules; removing them does not change generation. Its absence
is **not** a decision to ignore power-cell grinding in future logic.

### Files renamed (no game/API rename)

| Old | New |
| --- | --- |
| `Data/Upgrade catalog.cs` | `Data/UpgradeCatalog.cs` |
| `Data/Upgrade Definitions.cs` | `Data/UpgradeDefinition.cs` |
| `Compatability/NullableAttributes.cs` | `Compatibility/NullableAttributes.cs` |
| `Patches/APMenuPatch.cs` | `Patches/APMenuPausePatch.cs` |
| `Patches/RelicPatch.cs` | `Patches/TrinketLocationPatch.cs` |
| `Patches/GameModeDiagnosticPatch.cs` | `Patches/SaveReadyPatch.cs` |

**The last rename is important:** despite its previous diagnostic name, that
class marks the save ready and recovers AP checks when the native save starts.
Deleting it would disable important runtime functionality. Other functional
hooks, including Trinket restoration, the power-cell asset capture, and menu
pause/input protection, were deliberately retained.

## Functional fixes to verify before publishing

These are intentional behaviour changes beyond style. They are designed to
reduce real Alpha risks, but the native runtime must still be verified.

1. **Items before save load.** Upgrade permissions can be counted at the main
   menu instead of waiting until the player is already in the world. Each
   connection candidate owns its own pending dictionaries, so a failed login
   or an old network callback cannot publish items to another run.
   Permissions are monotonic within a run and cleared for a different identity.
2. **Binding checks.** Native save validation and binding commitment occur on
   the game thread after network login. The old binding is rechecked before
   updating it. A new binding cannot overwrite a populated native save, and an
   unexpected existing binding is not overwritten as if it were empty.
3. **One-time delivery.** An unreadable or invalid cursor now refuses the
   candidate connection instead of continuing with optional items disabled or
   an uncertain cursor. Local/server settings and index semantics are retained.
   Clean disconnect flushes local progress before detaching and waits on the
   background server update. Unknown items still block delivery; known optional
   effects time out only after eligible failed attempts.
4. **Trinket persistence.** AP-granted native effects are guarded during retries
   of failed local ownership writes. Failed native grants are retried. The
   marked-grant flag is reset in a finally block.
5. **Restoration and game modes.** The central AP active gate explicitly excludes
   restoration. Offline save recovery skips network submissions until a
   connected save is loaded. Trinket restoration is the special case that needs
   configured-slot/mode checks before MarkPlaying.
6. **Purchasable limits.** Native purchase/recovery checks explicitly respect
   the purchasable maximum, so the reserved raw-level IDs are not treated as
   real location checks.
7. **Goal/session state.** The completion-report cache is tied to the active AP
   connection. It will not suppress reporting in a later run. Cleanup and goal
   checks continue to use the native values.
8. **Release presentation.** Empty tracker tabs are hidden, not advertised as
   features. Connection notices wrap, the tab selection has a text marker,
   connection details are locked outside the main menu, and log output is less
   noisy. Menu input and pause hooks need a clean runtime retest.

## Known limitations / follow-up work

These are intentionally not expanded into new features before Alpha.

- **No automatic upgrade mode, graphical tracker or mid-game reconnect.** The
  current choices are Progressive Permission and OS Only. Use an AP text client
  and room logs for detailed received items.
- **Logic is provisional.** Distance bands and early/late cleanup thresholds are
  approximations. The rule model estimates affordable OS and available Discs
  from reachable locations. It does not simulate every trip, time spent
  collecting scrap, barrier, resource purchase order or death recovery.
  Conservative logic may overrestrict an accessible location, or assume an
  unreasonable grind. Alpha playtesting is needed.
- **End-game goal persistence.** The client polls the fourth satellite download.
  Verify actual completion, reload, and completion during disconnection with a
  near-complete native save. The actual final-scan persistence semantics were
  not demonstrated in this review.
- **Save identity is separate from native save contents.** A matching AP
  binding does not identify a manually replaced native save file. Start each
  new run in an empty native slot; back up native saves before clearing them.
- **Offline after a fresh launch.** Received Trinket ownership and upgrade mode
  are persisted, but the complete permission history is rebuilt from the AP
  server. Offline is intended for temporary interruptions, not starting a
  disconnected run after restarting the game.
- **Async takeover is sequential.** The local/server cursor is not a transaction
  with a gameplay effect. A crash between applying an effect and persisting the
  cursor can replay or lose a minor reward; running two clients on one player
  slot is unsupported. A new player's native save starts fresh.
- **Network acknowledgements.** The existing location submission helpers use
  library calls and rely on the AP server's checked-location set for
  deduplication. The cleanup batch submits asynchronously; asynchronous failure
  handling and a durable explicit pending-check queue could be improved later.
- **Passwords.** The connection menu masks the password, but the BepInEx config
  contains plaintext credentials. Do not share it.
- **Version matching.** The current client does not negotiate a formal
  APWorld schema version. Keep both releases synchronized. Updating an existing
  seed after renaming IDs/options is unsupported.
- **Packaging.** The release script has not been executed here. Test it with
  the installed game and SDK, and check third-party dependency notices before
  distributing the compiled plugin publicly.

## Verification status

See `VALIDATION.md`. The APWorld passed local static examination and an
isolated before/after comparison under simulated AP classes. All game-facing
C# source passed basic lexical and reference checks. This does **not** constitute
a compiled client or a gameplay test. No rebuilt client DLL is included: it
requires your BepInEx-generated interop assemblies and local .NET SDK.

Recommended next step: build from this source in a new directory, test with
the matching APWorld using the checklist, and retain your working pre-cleanup
backup until the full Alpha smoke test succeeds.
