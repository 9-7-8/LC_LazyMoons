# LazyMoons

![Lethal Company: tested on v81](https://img.shields.io/badge/Lethal%20Company-tested%20on%20v81-5b6ee1?style=flat-square&labelColor=1d1f24)
[![needs: BepInEx 5](https://img.shields.io/badge/needs-BepInEx%205-5b6ee1?style=flat-square&labelColor=1d1f24)](https://thunderstore.io/c/lethal-company/p/BepInEx/BepInExPack/)
[![needs: LethalLevelLoader](https://img.shields.io/badge/needs-LethalLevelLoader-5b6ee1?style=flat-square&labelColor=1d1f24)](https://thunderstore.io/c/lethal-company/p/IAmBatby/LethalLevelLoader/)
[![licence: GPL-3.0](https://img.shields.io/badge/licence-GPL--3.0-5b6ee1?style=flat-square&labelColor=1d1f24)](https://github.com/9-7-8/LC_LazyMoons/blob/HEAD/LICENSE)

**Lots of custom moons, not a lot of RAM?** Every time you add or update moon mods, the next Lethal Company launch loads **all the new moons into memory at once**, before you've even reached the main menu. LazyMoons lets them sleep in: each moon loads only when you fly to it. In our test with 31 custom moons on Lethal Company v81, that first launch used **about 1 GB less memory**.

Drop it in and forget about it: there's nothing to set up, and it never touches your moons' files.

## Why install it

- **Less memory on the launch that needs it most:** the first one after adding or updating moons.
- **Made for big moon modpacks** that use LethalLevelLoader: the more new moons, the bigger the saving.
- **Nothing to configure.** If it can't safely read a moon file, it leaves that moon to LethalLevelLoader as usual.
- **Tiny and quick.** Reading all 31 moons took less than a tenth of a second.

## Problems this helps with

- Lethal Company uses a lot of RAM, or runs out of memory, on startup after installing or updating custom moons
- The first launch of a new modpack with lots of moons is the heaviest one
- High memory use with LethalLevelLoader and many `.lethalbundle` moons
- A 16 GB PC struggling with a moon-heavy modpack

## How much memory does it save?

| Our test: 6 moon mods, 31 moon scenes | Memory at the main menu | Moons loaded at once |
|---|---|---|
| First launch without LazyMoons | 5.3 to 5.4 GB | 31 |
| **First launch with LazyMoons** | **4.4 GB** | **0** |
| Later launches without LazyMoons | 4.4 GB | 0 |

Three launches per row, Lethal Company v81, LethalLevelLoader 1.7.13, a laptop with 16 GB of RAM. Your saving depends on your moons.

## What it needs

- Lethal Company v81, BepInEx 5 and LethalLevelLoader 1.7.13.
- It only affects the PC it is installed on. Host and guests don't have to match; each player who wants the saving installs it.
- Worked with Faster Load AssetBundles 1.2.0 in one test. BundleSlimmer and BaconMemory are not tested.
- No settings. It is on whenever it is installed.

## Good to know

- It only helps the first launch after moons are added or updated. If your moons haven't changed, LethalLevelLoader already skips them.
- It only covers moon scenes (`.lethalbundle` files). Interiors, scrap, enemies, suits and cosmetics still load as usual, so it won't fix every out-of-memory crash.
- Moons still load when you route to them, so there can be a short wait there, as usual.

## Installing

Use a mod manager. By hand, put `LazyMoons.dll` in `BepInEx/patchers/LazyMoons/`, not in `plugins`. To check it is working, search for `LazyMoons` in `BepInEx/LogOutput.log`.

To undo everything, remove LazyMoons and delete `BepInEx/cache/scenebundles.txt`. LethalLevelLoader makes a new list the next time you start the game.

## Testing

Checked by our own automated runs with one player on Lethal Company v81: first launches measured with and without it, then landing on two custom moons. Automated two-copies-on-one-PC LAN checks have also run. It has not yet been played with a second player. Full results: [TESTING.md on GitHub](https://github.com/9-7-8/LC_LazyMoons/blob/main/TESTING.md).

## Links

- Source code and developer notes: [LC_LazyMoons on GitHub](https://github.com/9-7-8/LC_LazyMoons)
- Something broke? [Report it on GitHub](https://github.com/9-7-8/LC_LazyMoons/issues) with your `LogOutput.log` (check it for anything private first).

## Making a video?

We'd love to see our mods in YouTube videos. If you use one, please [open an issue on GitHub](https://github.com/9-7-8/LC_LazyMoons/issues/new) and leave us a comment with the link, so we can watch it.

## Licence and credits

GPL-3.0. Built on [LethalLevelLoader](https://thunderstore.io/c/lethal-company/p/IAmBatby/LethalLevelLoader/) by IAmBatby and [BepInEx](https://github.com/BepInEx/BepInEx).
