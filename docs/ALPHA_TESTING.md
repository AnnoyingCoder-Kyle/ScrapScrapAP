# Alpha tester checklist

Thank you for helping test SCRAPSCRAP Archipelago. This Alpha focuses on
correct checks, item delivery, safe save handling and the first iteration of
logic. We do not need players to test an unfinished tracker interface.

Play in Standard mode without cheats. You do not need to test everything in
one run; take note of your YAML settings and what you are testing.

## Installation and generation (host / maintainer)

- [ ] Fresh installation of the client into a working BepInEx setup.
- [ ] Generate templates and a solo seed using the packaged APWorld.
- [ ] Generate a seed with SCRAPSCRAP and other games, not only a solo seed.
- [ ] Generate both upgrade modes, all three goals, all five sanity choices.
- [ ] Try Trinket goal counts 1 and 18, and an intermediate count.
- [ ] Try no traps and a nonzero trap percentage.
- [ ] Confirm satellite-only Trinkets are useful rather than progression.
- [ ] Confirm checks and items balance: 193 base checks, with 20/100/200/1000
      extra cleanup checks for 5%/1%/0.5%/0.1% sanity.
- [ ] Verify the intended goal is reachable and check spoiler playthroughs for
      obvious stalls. Do not treat successful generation as proof of logic
      accuracy.

## Connection and save protection

Use spare backed-up saves for these tests.

- [ ] Open/close the menu with F8. Type in each field; mouse clicks do not
      pass through to the game's menu. Gameplay resumes after closing.
- [ ] Incorrect server/password/player name reports a useful error and allows
      another attempt. No endless Connecting status.
- [ ] Connect, launch the selected Standard save from the first main menu,
      and check that the AP Overview becomes Active.
- [ ] Receive permissions before launching a save, including start inventory.
      They should be available when the save becomes active.
- [ ] Quit to the main menu and load the same save. No extra checks or duplicate
      permanent rewards should be granted.
- [ ] Load a different slot. No AP restrictions, checks, traps or rewards.
- [ ] Load Overcharged or No Reboot in the configured slot (use a disposable
      run/slot). No AP checks, rewards or restrictions.
- [ ] Switch connections from the main menu. Confirm the old run's permissions
      cannot leak into the new one.
- [ ] Attempt a new binding on an occupied native save. The mod must refuse;
      the native save must remain intact.
- [ ] Old binding in an empty native slot: connect normally, see the warning,
      then use Replace AP binding. Check that the old AP binding is backed up,
      the login remains connected, and the new run receives only its own items.
- [ ] Enable auto-connect, restart, wait for connection before opening the save.
- [ ] Start with SaveSlot 0 and auto-connect off. Vanilla is unrestricted.

## Locations and progression

- [ ] Solve puzzle bots, pick up Trinkets, break safes. Confirm the correct
      named AP checks, one per location. Revisiting a completed location and
      reloading should not award a second check.
- [ ] Progressive Permission: attempt a locked upgrade, receive permission,
      purchase it normally, and verify each level sends its own check.
- [ ] OS Only: stat purchases use native requirements (including previous
      purchases, OS caps and resources); OS purchases still require their
      AP permission. Check that both kinds of successful purchases send checks.
- [ ] Upgrade purchases spend normal Disc/power-cell resources. OS purchases
      spend the appropriate RAM. Receiving permission does not grant a purchase.
- [ ] Confirm all first three satellite downloads send their checks and the
      normal scan unlocks the native purchase gate.
- [ ] Enable sanity and make cubes into power cells. Checks come from the
      actual cleanup percentage and only at the configured intervals. Breaking
      scrap and compacting alone should not send premature cleanup checks.
- [ ] Cross several cleanup thresholds at once. No missing or repeated checks.
- [ ] With the server offline, complete native locations/purchases/cleanup that
      are already permitted. Reconnect from the main menu and load the correct
      save; verify missing checks recover without re-awarding completed checks.

## Received items, goals and async takeover

- [ ] Pick up a Trinket location without receiving that item in AP. Its vanilla
      reward must not appear, including after a save reload.
- [ ] Receive a known Trinket from another world/start inventory. Verify its
      actual native effect (including bot rewards and Press effects).
      Save and reload; no inappropriate extra bot or lost effect.
- [ ] Send several progressive permissions in quick succession and reconnect.
      The permitted levels must equal the received item count, not be doubled.
- [ ] Receive a power-cell filler item, battery refill, Rusty Bolt, and each
      trap. Power cell appears near the player; Rusty Bolt does nothing;
      Scrap Spill drops scrap/cubes; Super Jump can trigger in midair;
      Static Trap briefly simulates the near-death effect.
- [ ] Receive multiple optional effects. Each affects the correct save once
      during ordinary play; effects wait through loading, the AP menu and
      fainting. Ensure a temporarily failing effect doesn't stop all rewards.
- [ ] Disconnect normally, reload the same run, and verify old filler/traps
      are not replayed.
- [ ] Sequential async handoff: first player receives permanent and one-time
      items, then cleanly disconnects. Second player logs into the same AP
      player slot from an empty save. Confirm old permanent ownership is
      available, old filler/traps aren't replayed, and newly sent offline
      filler/traps still arrive. Native cleanup/resources are not expected
      to transfer.
- [ ] Satellite goal: final scan reports goal, earlier scans do not.
- [ ] Trinket goal: count unique received items, not collected locations;
      a duplicate does not increase the goal count.
- [ ] Both goal: satisfying only one condition never completes the run.
- [ ] Important endgame test: finish the satellite goal, quit/reload, and test
      completing it while offline then reconnecting. Note whether the game's
      final-scan state is persisted.
- [ ] Try goal completion after switching bindings; no win from a prior run
      should be reported.
- [ ] Review the log for repeating exceptions or excessive messages.

## Logic feedback — most important for improving the next release

Current logic uses approximate battery, damage, distance, tower and resource
requirements. Some locations may be too restrictive, others too generous.
Both are worth reporting.

### If you reach a check earlier than expected

Record which check it was, whether it appeared in your spoiler/tracker logic,
and the **native purchased levels at the time** (not simply received AP
permissions):

- Location name, exact distance and compass direction from home.
- Current OS; battery, damage, attack, move speed, stamina; cube/scrap
  capacity, compaction, movement abilities and bots that helped.
- Received relevant Trinkets and any battery refills, filler power cells,
  warp or traps that made the journey easier.
- RAM, Discs, power cells and cleanup percentage before going out.
- Any barriers you broke, puzzles solved on the way, shortcuts or special
  abilities used.
- Could you reach it *and return home safely*, or did you die? Could you
  recover dropped RAM/Discs/Trinkets easily?
- Whether you can reproduce it on a comparable save without helpful filler.

### If a check seems in logic but you can't reasonably reach it

Record the same fields, plus what stopped you (battery, access, OS requirement,
damage to break a wall/safe, insufficient Discs/RAM, etc.). A check being
possible with a huge grind or repeated death does not automatically mean it
should be early logic. Tell us how long it took and whether it was fun.

### Early cleanup and resource testing

- How many cubes can you reasonably feed into the tower with no upgrades?
- What percentage can you reach before needing upgrades, and approximately how
  long did it take?
- When do the first 80, 700 and 2000 cube satellite gates feel reasonable?
- Which individual upgrades improve that most? What native levels and OS did
  you have? Include compact, capacity, damage/attack and collection bots.
- Can you clean a region before you can safely reach its puzzle bots/Trinkets?
- Did you have to rely on filler power cells or battery refills?

The logic should not assume any random filler effect is received.

## Bug report template

```text
Mod / game / AP version:
YAML options (goal, count, upgrade mode, sanity, trap %):
Native save slot and mode:
Expected behaviour:
Actual behaviour:
How to reproduce:
Relevant checks / received items:
Purchased upgrades / OS / cleanup / resources:
Relevant location, direction and distance (if applicable):
Log excerpt or screenshot:
```

Use the text client or room spoiler as a reference for progression. Attach
the smallest relevant section of BepInEx/LogOutput.log rather than a password,
private connection configuration or personal file paths. Redact details you
do not want to share. Keep the original log and save backup in case the
maintainer needs more information.
