# Testing

All tests were on 2026-11-28, on one laptop with 16 GB of RAM: Lethal Company v81, LethalLevelLoader (LLL) 1.7.13, and a test profile with 6 moon mods (31 scene files, about 2 GB unpacked) plus the mods they need. The numbers are the game's commit in MB, from Windows. The launch memory runs used the prototype (then called MoonIndex), which has the same code apart from names. The 0.1.0 build was then tested with one more first launch and landing run.

## Launch memory

A "first launch" starts with LLL's list (`BepInEx/cache/scenebundles.txt`) deleted. There were three runs of each. No compression mod was used.

| | 20 s after LLL finishes | Main menu | Overall peak | Moon scenes loaded at once |
|---|---|---|---|---|
| First launch, normal | 4553, 4433, 4447 | 5396, 5281, 5273 | 5492, 5376, 5376 | 31 |
| First launch, prototype | 3479, 3475, 3483 | 4393, 4398, 4413 | 4486, 4490, 4508 | 0 |
| Later launch, normal | 3476, 3479, 3489 | 4402, 4398, 4393 | 4488, 4494, 4486 | 0 |

LLL skipped all 31 moons in every prototype run. Reading the headers took 52–88 ms. The 0.1.0 build's run gave 3473 (20 s after LLL finished), 4403 (main menu) and 4497 (highest up to the menu), in 74 ms.

## Visiting moons

Two runs, one with the prototype and one with the 0.1.0 build. Each was a first launch, hosting a LAN game alone. All 11 checks passed both times:
- Bozoros and Xenos weren't loaded before they were visited, then loaded when routed to.
- Both landings used the right scene and generated the facility, and both takeoffs worked.
- Bozoros unloaded after routing to Xenos, and both were unloaded after routing to Experimentation.

## With Faster Load AssetBundles 1.2.0

One run with the 0.1.0 build and Faster Load together, as a first launch. Faster Load already had copies of the moon files from earlier tests.
- All 11 checks passed. LLL skipped all 31 moons, and Faster Load's copies were used for Bozoros and Xenos.
- Memory was 4308 MB at the main menu, compared with 4403 MB for LazyMoons alone (one run each).
- Unity logged `Source mesh Cylinder.002 is skipped because it does not allow read access` twice while building an interior. The two landing runs without Faster Load didn't log it. Every landing had a different random layout, so the interior is the likeliest cause, but one run can't rule out either mod.
- **Not tested:** visiting a moon before Faster Load has a copy of it. LazyMoons keeps moons from loading at launch, so Faster Load should make each moon's copy when that moon first loads.

## Entries compared with LLL's own

`tools/check_headers.py` compared the headers with the list LLL had made itself: 31 of 31 moons were found, and all the scene names matched. Two parts of each entry can differ, because headers don't have this information:
- **Scene path:** LazyMoons writes `SceneName.unity` without the folders. In the LLL source read for this, only the scene name is taken from it.
- **Bundle name:** LazyMoons uses the file name, unless LLL had already saved a name for that file. This matched for 30 of 31. Bozoros is really `bozoros_moon/bozorosscene.lethalbundle`, and it still worked. LLL uses this name for a group's display name, as a fallback source name for some content, and when a mod asks for a bundle by name. Other mods could also read it.

## Not tested

- Multiplayer. LLL's list isn't part of what it sends over the network in the code read for this, but nobody has joined a game with it yet.
- Landing on the other 29 moons.
- A full modpack, or using it with BundleSlimmer or BaconMemory. Faster Load was tested only as described above.
- A crash partway through a first launch. LLL saves its list only after everything has loaded, so in theory such a crash could repeat on every launch. That's from reading its code; it hasn't been reproduced.
- Other versions of LLL. LazyMoons only edits lists in format 2. If there's no list yet, it writes one in format 2. If LLL expects another format, LLL 1.7.13's code would ignore the list and make a new one.

## Running the tests

`tools/measure.sh` launches the game through Steam with a profile called `MoonMem-Test`, which must have BepInEx and the mods to test. A small probe (`tools/probe`) measures memory and then closes the game. Build the probe first (`dotnet build -c Release tools/probe`), then run:

- `sh tools/measure.sh <label> first` for a first launch
- `sh tools/measure.sh <label>` for a later launch
- `sh tools/measure.sh <label> first land` to also host a LAN game on a throwaway save and visit moons

It won't start while the game is open. The probe closes the game early if the PC runs low on memory. Never put the probe in a real pack.

## Every test run (14)

These are our own automated checks, plus hand play where the rows say so, all with one player. Nobody has played it in multiplayer yet.

All runs used the test profile described in the README's Testing section (LethalLevelLoader 1.7.13 and 6 moon mods). Memory is the game's commit at the main menu. Runs of Faster Load on its own, without LazyMoons, aren't listed.

| Date | Mod version | Game | Players | Other mods installed | What was done | Result |
|---|---|---|---|---|---|---|
| 2026-11-28 | Not installed (control A1) | v81 | None (main menu only) | Test profile | First launch to the main menu | 5396 MB; 31 moon scenes loaded at once |
| 2026-11-28 | Not installed (control A2) | v81 | None (main menu only) | Test profile | First launch to the main menu | 5281 MB; 31 at once |
| 2026-11-28 | Not installed (control A3) | v81 | None (main menu only) | Test profile | First launch to the main menu | 5273 MB; 31 at once |
| 2026-11-28 | Not installed (control B1) | v81 | None (main menu only) | Test profile | Later launch to the main menu | 4402 MB; 0 at once |
| 2026-11-28 | Not installed (control B2) | v81 | None (main menu only) | Test profile | Later launch to the main menu | 4398 MB; 0 at once |
| 2026-11-28 | Not installed (control B3) | v81 | None (main menu only) | Test profile | Later launch to the main menu | 4393 MB; 0 at once |
| 2026-11-28 | Prototype (E1) | v81 | None (main menu only) | Test profile | First launch to the main menu | 4393 MB; 0 at once; LLL skipped all 31 moons |
| 2026-11-28 | Prototype (E2) | v81 | None (main menu only) | Test profile | First launch to the main menu | 4398 MB; 0 at once; LLL skipped all 31 |
| 2026-11-28 | Prototype (E3) | v81 | None (main menu only) | Test profile | First launch to the main menu | 4413 MB; 0 at once; LLL skipped all 31 |
| 2026-11-28 | Prototype (F1) | v81 | 1 (LAN host) | Test profile | First launch, then land on Bozoros and Xenos and route to Experimentation | 11 of 11 passed; 4391 MB at the menu. One error logged by another library (LethalModDataLib registering DawnLib's data) |
| 2026-11-28 | 0.1.0 (G1) | v81 | 1 (LAN host) | Test profile | Same landing run | 11 of 11 passed; 4403 MB at the menu |
| 2026-11-28 | 0.1.0 (H1) | v81 | 1 (LAN host) | Test profile + Faster Load AssetBundles 1.2.0 (moon copies already made) | Same landing run | 11 of 11 passed; 4308 MB at the menu; `Cylinder.002` warning twice during interior generation |
| 2026-11-28 | 0.1.0, packaged DLL (I1) | v81 | None (main menu only) | Test profile | First launch to the main menu | 4401 MB; 0 at once |
| 2026-11-28 | Header reader | None (file check) | None | None | `check_headers.py`: LazyMoons' entries against LLL's own list | 31 of 31 found, scene names matched; bundle name differs for Bozoros |
