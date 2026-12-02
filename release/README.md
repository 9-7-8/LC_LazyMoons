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

Checked on Lethal Company v81 with LethalLevelLoader 1.7.13 by our own automated runs with **one player**: first launches with 6 moon mods, then landing on and leaving three moons. Nobody has played it by hand yet, and **multiplayer hasn't been tested yet**. The runs and what hasn't been checked are in [TESTING.md on GitHub](https://github.com/9-7-8/LC_LazyMoons/blob/main/TESTING.md).

If something breaks, please [report it on GitHub](https://github.com/9-7-8/LC_LazyMoons/issues) and include your `LogOutput.log`. Check it for anything private first.

## Installing

Use a mod manager. If you install it by hand, put `LazyMoons.dll` in `BepInEx/patchers/LazyMoons/`, **not** in `plugins`. To check that it's working, search for `LazyMoons` in `BepInEx/LogOutput.log`.

**To undo everything:** remove LazyMoons and delete `BepInEx/cache/scenebundles.txt`. LethalLevelLoader makes a new list the next time you start the game.

The source code is on [GitHub](https://github.com/9-7-8/LC_LazyMoons) (GPL-3.0). LazyMoons was made with AI help (Claude Code).

## Making a video?

**We'd love to see our mods in YouTube videos!** If you use one, please [open an issue on GitHub](https://github.com/9-7-8/LC_LazyMoons/issues/new) and leave us a comment with the link, so we can watch it.
