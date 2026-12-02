# LazyMoons

![Lethal Company: tested on v81](https://img.shields.io/badge/Lethal%20Company-tested%20on%20v81-5b6ee1?style=flat-square&labelColor=1d1f24)
[![needs: BepInEx 5](https://img.shields.io/badge/needs-BepInEx%205-5b6ee1?style=flat-square&labelColor=1d1f24)](https://thunderstore.io/c/lethal-company/p/BepInEx/BepInExPack/)
[![needs: LethalLevelLoader](https://img.shields.io/badge/needs-LethalLevelLoader-5b6ee1?style=flat-square&labelColor=1d1f24)](https://thunderstore.io/c/lethal-company/p/IAmBatby/LethalLevelLoader/)
[![licence: GPL-3.0](https://img.shields.io/badge/licence-GPL--3.0-5b6ee1?style=flat-square&labelColor=1d1f24)](https://github.com/9-7-8/LC_LazyMoons/blob/HEAD/LICENSE)

**Lots of custom moons, not a lot of RAM?** After you add or update custom moons, the next time you start Lethal Company it loads **all the new ones at once**. LazyMoons lets them sleep in, so that launch uses less memory. Each moon loads when you fly to it.

It's a small performance mod for **moon modpacks** that use **LethalLevelLoader**. There's nothing to set up, and it doesn't change your moons' files.

## How much memory does it save?

About **0.9–1 GB** at the main menu in our test, on a first launch with 6 moon mods (31 moon scenes):

| | Memory at the main menu | Moons loaded at once |
|---|---|---|
| First launch without LazyMoons | 5.3–5.4 GB | 31 |
| **First launch with LazyMoons** | **4.4 GB** | **0** |
| Later launches without LazyMoons | 4.4 GB | 0 |

*Each row is three launches of the game (v81) with LethalLevelLoader 1.7.13, on a laptop with 16 GB of RAM. "Memory" is what Windows calls commit; running out of it can crash the game. The LazyMoons row was measured on the prototype, which has the same code under another name. One run of the released build matched it. Your savings depend on your moons.*

## How it works

LethalLevelLoader already loads most moons only when you route to them, and unloads them when you route somewhere else. But when a moon is new or updated, it loads the moon's file at launch just to see what's inside. With lots of new moons, they're all in memory together.

Each moon file has a small label that says which scenes are inside. Before LethalLevelLoader starts, LazyMoons reads those labels and adds the moons to LethalLevelLoader's list of moons it knows. For all 31 moons, this took less than a tenth of a second.

## Good to know

- **It helps on the first launch after adding or updating moons.** If your moons haven't changed, LethalLevelLoader already skips them, so you won't see a difference.
- **It only covers moon scenes** (in `.lethalbundle` files). Interiors, scrap, enemies, suits and cosmetics still load as usual, so it won't fix every "out of memory" crash, including ones that happen later in a lobby or on a moon.
- **Moons still load when you route to them**, so you may wait a moment, just as you normally would. LethalLevelLoader keeps a moon loaded until you route to a different one.
- **If LazyMoons can't safely read a moon file**, it leaves that moon to LethalLevelLoader.

## Does it work with other mods?

- **Faster Load AssetBundles** 1.2.0: worked together in one test, with its copies of the moon files already made. We haven't tested visiting a moon before it has a copy. In that test, the game logged an error twice about a piece of an interior (`Cylinder.002`). It's probably from the random interior, but we haven't ruled out either mod.
- **BundleSlimmer** and **BaconMemory**: not tested.

## Testing

All tests were on 2026-11-28, on Lethal Company v81 with LethalLevelLoader (LLL) 1.7.13, on one Windows laptop with 16 GB of RAM, with **one player** hosting a LAN game alone. **Multiplayer hasn't been tested.** The memory comparison used the prototype (then called MoonIndex, the same code under another name); the 0.1.0 build, and then the packaged 0.1.0 DLL, were run again afterwards. The full numbers are in [TESTING.md](https://github.com/9-7-8/LC_LazyMoons/blob/main/TESTING.md).

### How a test run works

1. `tools/measure.sh` starts the game through Steam with the `MoonMem-Test` profile. For a "first launch" it deletes LLL's list of known moons (`BepInEx/cache/scenebundles.txt`) first, so LLL treats every moon as new.
2. A small probe plugin (`tools/probe`, test profile only) records the game's memory (Windows commit) and how many moon scenes are loaded at once, at fixed points: plugins loaded, LLL finished, 20 seconds later, and the main menu.
3. For a landing run, the probe also hosts a LAN game on a throwaway save and checks 11 things: Bozoros and Xenos aren't loaded before they're visited and load when routed to; each landing uses the right scene and generates the facility; each takeoff works; Bozoros unloads after routing to Xenos, and both unload after routing to Experimentation.
4. The probe writes a timeline with PASS or FAIL for each check, then closes the game. The game log is also kept and read for errors.
5. Separately, `tools/check_headers.py` compares the moon entries LazyMoons writes with the list LLL made itself.

The test profile had LLL, 6 moon mods (Bozoros, Xenos, Tartarus, Kenjis_Moons, Beanies_Moons and Syndication_moon: 31 moon scenes, 44 moons in the terminal), the libraries they need, and the probe. No other content mods.

### Runs

| Date | Version | Mods installed | What was checked | Result |
|---|---|---|---|---|
| 2026-11-28 | none (control) | Test profile | 3 first launches and 3 later launches, to the main menu | First launch: 5.3–5.4 GB at the menu, 31 moon scenes loaded at once. Later launch: 4.4 GB, 0 |
| 2026-11-28 | Prototype | Test profile | 3 first launches, to the main menu | 4.4 GB at the menu, 0 moon scenes loaded; LLL skipped all 31 |
| 2026-11-28 | Prototype | Test profile | First launch and landing run | 11 of 11 |
| 2026-11-28 | 0.1.0 | Test profile | First launch and landing run | 11 of 11; 4.4 GB at the menu |
| 2026-11-28 | 0.1.0 | Test profile + Faster Load AssetBundles 1.2.0 (its moon copies already made) | First launch and landing run | 11 of 11. Unity logged a warning about an interior mesh (`Cylinder.002`) twice; one run can't say which mod, or the random interior, caused it |
| 2026-11-28 | 0.1.0, packaged DLL | Test profile | First launch, to the main menu | 0 moon scenes loaded, 4.4 GB at the menu |
| 2026-11-28 | Header reader | none (file check) | `check_headers.py` against LLL's own list | 31 of 31 moons found, scene names all matched; the bundle name differed for 1 of 31 (Bozoros), which still worked |

No run failed.

### Not tested

- Multiplayer, with anyone joining.
- Landing on the other 29 moons.
- A full modpack, or BundleSlimmer or BaconMemory. Faster Load was tested only as above, not visiting a moon before it has a copy.
- A crash partway through a first launch (from reading LLL's code, such a crash could repeat on every launch; it hasn't been reproduced).
- Versions of LLL other than 1.7.13.

If something breaks, please [report it on GitHub](https://github.com/9-7-8/LC_LazyMoons/issues) and include your `LogOutput.log`. Check it for anything private first.

## Installing

Use a mod manager. If you install it by hand, put `LazyMoons.dll` in `BepInEx/patchers/LazyMoons/`, **not** in `plugins`. To check that it's working, search for `LazyMoons` in `BepInEx/LogOutput.log`.

**To undo everything:** remove LazyMoons and delete `BepInEx/cache/scenebundles.txt`. LethalLevelLoader makes a new list the next time you start the game.

The source code is on [GitHub](https://github.com/9-7-8/LC_LazyMoons) (GPL-3.0). LazyMoons was made with AI help (Claude Code).

## Making a video?

**We'd love to see our mods in YouTube videos!** If you use one, please [open an issue on GitHub](https://github.com/9-7-8/LC_LazyMoons/issues/new) and leave us a comment with the link, so we can watch it.

<details>
<summary>Every test run (14)</summary>

All runs used the test profile described under Testing (LethalLevelLoader 1.7.13 and 6 moon mods). Memory is the game's commit at the main menu. Runs of Faster Load on its own, without LazyMoons, aren't listed.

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

</details>
