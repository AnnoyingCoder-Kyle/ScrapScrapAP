# Validation record

## Checks completed in the review environment

The original and cleaned source were extracted into separate directories.
Original catalogues were used as the comparison baseline.

The Python world was loaded twice using isolated stand-ins for Archipelago's
BaseClasses, Options, World, and rules interfaces. This exercises the actual
world methods and option values without the full Archipelago generator.

```text
ID and name tables unchanged (including insertion order): 70 items, 1193 possible locations
90 option combinations: identical generated item order/classifications/IDs, locations, slot_data, empty/full reachability, balanced pools and full-state goal
72 randomized partial states: all reachability, completion and affordable OS results unchanged
36 Trinket threshold boundary cases passed
All 3 JSON catalogues byte-identical; world/trinket links and C# hardcoded item/location ranges validated
Packaged .apworld ZIP import with stub AP classes passed
Mode 0 sphere-zero reachable 3 base items 193
Mode 1 sphere-zero reachable 26 base items 193

49 C# source files: balanced lexical delimiters, no duplicate using directives or deleted diagnostic references
No newly introduced native static API member names in the checked classes
14 direct Harmony target signatures retained; 5 diagnostic target signatures removed
13 project references: valid XML, matching names and HintPaths, no private engine/game references
Python AST, JSON, project XML and packaged APWorld contents validated
```

The 90-case world matrix covers three goal modes, two upgrade modes, five
percentage sanity choices, and three trap percentages. The comparison verifies
the ordered item pool for the same pseudorandom inputs, classifications,
generated location IDs, slot data, reachable checks given empty/full states,
pool balance and goal conditions. The 72 partial inventories probe reachability,
goal conditions and affordable OS results. The 36 Trinket threshold cases cover
all counts from 1–18 for the Trinkets and Both goals.

A "sphere-zero reachable" count is the number of reachable locations for an
empty simulated inventory, not a full Archipelago playthrough sphere
calculation. In particular it says nothing about the real-world effort to
collect resources in SCRAPSCRAP.

The C# static checks cover lexical delimiters (ignoring comments and strings),
duplicate using directives, references to removed diagnostic classes, native
member-name comparisons for selected game/Unity classes, direct Harmony targets,
.csproj XML and reference-file-name matching. These are not a C# parser,
compiler, type checker or runtime test. They cannot prove that Unity IL2CPP,
Harmony or the Archipelago client library will accept every call.

The packaged APWorld was imported from the ZIP with simulated AP classes.
Its entries were compared to the source package and all the JSON files parsed.
No diagnostic harness, historical test scripts, personal save samples, or
uncompiled/generated binary files are included in the source distribution.

## Checks still required on the developer machine

- Actual `dotnet build` against the target local BepInEx and generated
  IL2CPP interop libraries.
- Actual Archipelago generator with the packaged APWorld and representative
  solo and multigame YAML files; use real spoiler playthroughs.
- Clean connection/reconnect, binding replacement, start inventory, all native
  patches and the final goal/cleanup checks.
- Wrong native slot and unsupported game modes must remain unaffected.
- Optional effects, Trinket restoration, server cursor and sequential async
  transfer.
- Run the local packaging script and test the produced client ZIP in a fresh
  BepInEx installation.

The review environment did not have the full game, Unity/BepInEx interop
reference set, .NET SDK, actual AP generator or PowerShell. Do not treat this
record as a successful native build or release certification.
