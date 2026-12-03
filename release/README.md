# LazyMoons

![Lethal Company: tested on v81](https://img.shields.io/badge/Lethal%20Company-tested%20on%20v81-5b6ee1?style=flat-square&labelColor=1d1f24)
[![needs: BepInEx 5](https://img.shields.io/badge/needs-BepInEx%205-5b6ee1?style=flat-square&labelColor=1d1f24)](https://thunderstore.io/c/lethal-company/p/BepInEx/BepInExPack/)
[![needs: LethalLevelLoader](https://img.shields.io/badge/needs-LethalLevelLoader-5b6ee1?style=flat-square&labelColor=1d1f24)](https://thunderstore.io/c/lethal-company/p/IAmBatby/LethalLevelLoader/)
[![licence: GPL-3.0](https://img.shields.io/badge/licence-GPL--3.0-5b6ee1?style=flat-square&labelColor=1d1f24)](https://github.com/9-7-8/LC_LazyMoons/blob/HEAD/LICENSE)

**Lots of custom moons, not a lot of RAM?** Every time you add or update moon mods, the next Lethal Company launch loads **all the new moons into memory at once**, before you've even reached the main menu. LazyMoons lets them sleep in: each moon loads only when you fly to it. In our test with 31 custom moons on Lethal Company v81, that first launch used **about 1 GB less memory**.

Drop it in and forget about it: there's nothing to set up, and it never touches your moons' files.

## Why install it

- **Less memory on the launch that needs it most:** the first one after adding or updating moons, when it's usually highest.
- **Made for big moon modpacks** that use LethalLevelLoader: the more new moons, the bigger the saving.
- **Nothing to configure, nothing to break.** If it can't safely read a moon file, it simply leaves that moon to LethalLevelLoader as usual.
- **Tiny and quick.** Reading all 31 moons took less than a tenth of a second.

## Problems this helps with

- Lethal Company uses a lot of RAM, or runs out of memory, on startup after installing or updating custom moons
- The first launch of a new modpack with lots of moons is the heaviest one
- High memory use with LethalLevelLoader and many `.lethalbundle` moons
- A 16 GB PC struggling with a moon-heavy modpack

## How much memory does it save?

About **0.9–1 GB** at the main menu in our test, on a first launch with 6 moon mods (31 moon scenes):

| | Memory at the main menu | Moons loaded at once |
|---|---|---|
| First launch without LazyMoons | 5.3–5.4 GB | 31 |
| **First launch with LazyMoons** | **4.4 GB** | **0** |
| Later launches without LazyMoons | 4.4 GB | 0 |

*Each row is three launches of the game (v81) with LethalLevelLoader 1.7.13, on a laptop with 16 GB of RAM. "Memory" is what Windows calls commit; running out of it can crash the game. The LazyMoons row was measured on the prototype, which has the same code under another name. One run of the released build matched it. Your savings depend on your moons.*

## How it works

LethalLevelLoader already loads most moons only when you route to them, and unloads them when you route somewhere else. But when a moon is new or updated, it loads the moon at launch just to see what's inside. With lots of new moons, they're all in memory together. Each moon file carries a small label saying which scenes are inside: LazyMoons reads those labels before LethalLevelLoader starts, so it doesn't need to load the moons to find out.

## Good to know

- **It helps on the first launch after adding or updating moons.** If your moons haven't changed, LethalLevelLoader already skips them, so you won't see a difference.
- **It only covers moon scenes** (in `.lethalbundle` files). Interiors, scrap, enemies, suits and cosmetics still load as usual, so it won't fix every "out of memory" crash, including ones that happen later in a lobby or on a moon.
- **Moons still load when you route to them**, so you may wait a moment, just as you normally would.
- **Multiplayer:** nobody has played with it in a real multiplayer game yet (see Testing).

## Works with

- **LethalLevelLoader** 1.7.13 (needed).
- **Faster Load AssetBundles** 1.2.0: worked together in one test, with its copies of the moon files already made. We haven't tested visiting a moon before it has a copy. In that test, the game logged an error twice about a piece of an interior (`Cylinder.002`). It's probably from the random interior, but we haven't ruled out either mod.
- **BundleSlimmer** and **BaconMemory**: not tested.

## Installing

Use a mod manager. If you install it by hand, put `LazyMoons.dll` in `BepInEx/patchers/LazyMoons/`, **not** in `plugins`. To check that it's working, search for `LazyMoons` in `BepInEx/LogOutput.log`.

**To undo everything:** remove LazyMoons and delete `BepInEx/cache/scenebundles.txt`. LethalLevelLoader makes a new list the next time you start the game.

## Links

- Source code and full test notes: [LC_LazyMoons on GitHub](https://github.com/9-7-8/LC_LazyMoons)
- Something broke? [Report it on GitHub](https://github.com/9-7-8/LC_LazyMoons/issues) with your `LogOutput.log` (check it for anything private first).

## Making a video?

**We'd love to see our mods in YouTube videos!** If you use one, please [open an issue on GitHub](https://github.com/9-7-8/LC_LazyMoons/issues/new) and leave us a comment with the link, so we can watch it.

## Licence

GPL-3.0. LazyMoons was made with AI help (Claude Code).

## Testing

Checked on Lethal Company v81 with LethalLevelLoader 1.7.13 by our own automated runs with **one player**, on a laptop with 16 GB of RAM, using a test profile with 6 moon mods (31 moon scenes): first launches measured with and without it, then landing on Bozoros and Xenos and routing to Experimentation. Nobody has played it by hand yet, and **human multiplayer play hasn't been done yet**. Not tested: landing on the other 29 moons, a full modpack, other LethalLevelLoader versions.

On 2026-12-02 there were also two automated two-client LAN checks (two copies of the game on one PC, driven by a test plugin; not human play): 0.1.0 with LethalLevelLoader passed, with only the two errors the game itself logs in that setup; in the combined pack of all our mods the client couldn't join because of another mod (the Diversity v81 Patch). Their logs are in [test-logs on GitHub](https://github.com/9-7-8/LC_LazyMoons/tree/main/test-logs).

<details><summary>Every test run (14)</summary>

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
