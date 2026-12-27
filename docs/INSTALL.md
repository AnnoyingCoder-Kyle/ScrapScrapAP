# SCRAPSCRAP Archipelago — Alpha installation

## Before starting

- Use the Windows version of SCRAPSCRAP and BepInEx **6 Unity IL2CPP x64**,
  not the Mono or BepInEx 5 package. Use the compatible build recommended by the
  mod author for the current game version.
- This world was developed against Archipelago 0.6.8. Use the matching APWorld
  version on the host and client. Newer game, BepInEx or Archipelago builds
  have not been certified by this review.
- Back up your native SCRAPSCRAP saves before testing. Choose an empty save slot
  for each new AP run. Standard is the only supported game mode.
- Do not use cheats, Overcharged, No Reboot or other alternate modes to test
  randomizer logic.

## 1. Set up BepInEx

1. In Steam, open the game's installed files. This is the folder containing
   `SCRAPSCRAP.exe`, `GameAssembly.dll` and the game's data directory.
2. Install the appropriate BepInEx IL2CPP x64 package into that directory
   following its installation instructions.
3. Launch the game, wait for BepInEx to generate its interop assemblies, then
   exit. Check that `BepInEx/core/` and `BepInEx/interop/BAP.SCRAP.dll` exist.
4. Do not replace generated interop assemblies with files from another
   game version.

## 2. Install the client

Use a client ZIP built from the same version of this source. Extract it into the
game folder so it merges the included `BepInEx/` directory, or copy the
`ScrapScrapAP` folder into `BepInEx/plugins/`.

```text
SCRAPSCRAP/
  BepInEx/
    plugins/
      ScrapScrapAP/
        ScrapScrapAP.dll
        Archipelago.MultiClient.Net.dll
        Newtonsoft.Json.dll
        Data/
          upgrades.json
          trinkets.json
          world_locations.json
```

A dependency manifest may also be present. Keep the three JSON files with the
DLL. Remove older copies of the plugin from other plugin folders to avoid loading
it twice. This ZIP does not install BepInEx itself.

## 3. Generate and host

Install `scrapscrap.apworld` into your matching Archipelago installation's
`custom_worlds` directory (or use its APWorld installer). If developing from
Archipelago source, use the unpacked `apworld/scrapscrap/` folder in its
`worlds/` directory instead. Do not install both copies in the same generator.

Use the generated YAML template. A simple starting setup is:

```yaml
name: ScrapTester
game: SCRAPSCRAP
SCRAPSCRAP:
  goal: satellite
  trinket_count: 18
  upgrade_mode: progressive_permission
  percent_sanity: disabled
  trap_percentage: 0
```

You can change `goal` to `trinkets` or `both`, choose a Trinket count
from 1–18, or set `upgrade_mode: os_only`. Percentage sanity can be
`"5%"`, `"1%"`, `"0.5%"` or `"0.1%"`. These add 20, 100, 200 or
1000 filler items respectively. Trap percentage replaces a portion of the
filler pool with traps. Generate and host the multiworld normally.

## 4. Connect

1. Launch the game. At the main menu press **F8** (default).
2. Open Connection. Enter the server address including its port, your AP player
   name (not your Steam name), the optional password and your native save slot
   number (1-based as shown by the menu).
3. Click Connect and wait for Connected before opening the native save.
4. Create/load a **Standard** game in the selected slot, not another mode.
5. The Overview shows connection state, the configured slot, whether AP is
   active, and aggregate item/check counts while connected.

You can use a separate AP text client or the room's logs to see exact received
items and check names. Detailed tracker tabs are planned after Alpha.

The optional auto-connect checkbox saves details after a successful login.
The password is masked in the menu, but is stored in plaintext in the local
BepInEx configuration. Do not share the config file or unredacted logs.

## 5. Resume, switch a run, or hand off an async slot

- Resume by connecting to the same AP run and loading its bound Standard save.
- Disconnect/change connection details from the main menu. Reconnecting
  in-game is not supported in this Alpha.
- A new AP run must use an empty native slot. If a slot has an old AP binding,
  the menu asks you to explicitly replace it. Back up the old native save and
  clear that slot using the game's own save menu first, or select another slot.
  **Replace AP binding does not delete or back up the native game save.**
- A second player taking over an AP player slot should connect from a fresh,
  empty Standard save. Permanent items are reconstructed from AP history;
  native exploration, collected resources, tower cleanup and purchases are
  not transferred. The saved server cursor is intended to prevent old
  one-time effects from being replayed. Finish the first player's save and
  clean disconnect before handing over. Never use two clients to play one AP
  player slot simultaneously.
- Temporary network loss does not mean the save is suddenly vanilla.
  The native progress can be recovered when reconnecting/loading the correct
  save again. A fresh offline launch does not reconstruct received upgrade
  permissions until it connects; reconnect before continuing.

## 6. Vanilla and uninstall

AP access is gated by the selected slot and Standard mode. Use a separate native
slot for vanilla play. To disable randomization completely, close the game and
set `SaveSlot = 0` and `AutoConnect = false` in
`BepInEx/config/scrapscrap.archipelago.cfg`, then relaunch. You can also
remove only the `BepInEx/plugins/ScrapScrapAP/` folder with the game closed.

Do not delete your config or `BepInEx/config/ScrapScrapAP/` binding directory
unless you have backed them up and intentionally want to discard AP state.
Uninstalling does not reverse upgrades, Trinket effects or other native save
changes made during a run.

## Troubleshooting

- No menu: check `BepInEx/LogOutput.log` for plugin load or patch errors.
  Confirm it's installed once, the Data folder is present, and the BepInEx build
  matches the game.
- Connected but no checks: check Overview for Active; verify the native slot,
  Standard mode and that the Host uses the matching APWorld.
- Login refused: check the address, player name, password, binding and whether
  the target slot is empty. Read the connection notice and BepInEx log.
- Keep logs, screenshots and the exact actions needed to reproduce a bug. See
  [Alpha testing](ALPHA_TESTING.md) for what to include. Remove private server
  details and any passwords before sharing them.
