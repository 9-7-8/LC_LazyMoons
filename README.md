# LazyMoons

![Lethal Company: tested on v81](https://img.shields.io/badge/Lethal%20Company-tested%20on%20v81-5b6ee1?style=flat-square&labelColor=1d1f24)
[![needs: BepInEx 5](https://img.shields.io/badge/needs-BepInEx%205-5b6ee1?style=flat-square&labelColor=1d1f24)](https://thunderstore.io/c/lethal-company/p/BepInEx/BepInExPack/)
[![needs: LethalLevelLoader](https://img.shields.io/badge/needs-LethalLevelLoader-5b6ee1?style=flat-square&labelColor=1d1f24)](https://thunderstore.io/c/lethal-company/p/IAmBatby/LethalLevelLoader/)
[![licence: GPL-3.0](https://img.shields.io/badge/licence-GPL--3.0-5b6ee1?style=flat-square&labelColor=1d1f24)](LICENSE)

**Less RAM on the first launch after you add or update custom moons.** Normally that launch loads every new moon into memory at once, before the main menu. With LazyMoons each moon loads only when you route to it. In our test with 31 custom moons, that launch used about 1 GB less memory.

## What you get

- The first launch after adding or updating moon mods loads each new moon only when you route to it, not all of them together.
- Nothing to set up. It has no settings and never changes your moons' files.
- If it can't safely read a moon file, it leaves that moon to LethalLevelLoader, which loads it the usual way.
- It is quick: reading 31 moons took less than a tenth of a second.

| Our test: 6 moon mods, 31 moon scenes | Memory at the main menu | Moons loaded at once |
|---|---|---|
| First launch without LazyMoons | 5.3 to 5.4 GB | 31 |
| **First launch with LazyMoons** | **4.4 GB** | **0** |
| Later launches without LazyMoons | 4.4 GB | 0 |

Three launches per row, Lethal Company v81, LethalLevelLoader 1.7.13, a laptop with 16 GB of RAM. Your saving depends on your moons.

## What it needs

- Lethal Company v81, BepInEx 5 and [LethalLevelLoader](https://thunderstore.io/c/lethal-company/p/IAmBatby/LethalLevelLoader/) 1.7.13.
- It only affects the PC it is installed on. Host and guests don't have to match; each player who wants the saving installs it.
- Worked with [Faster Load AssetBundles](https://thunderstore.io/c/lethal-company/p/DiFFoZ/BepInEx_Faster_Load_AssetBundles_Patcher/) 1.2.0 in one test. BundleSlimmer and BaconMemory are not tested.

## Settings

None. It is on whenever it is installed.

## Install

Use a mod manager: [LazyMoons on Thunderstore](https://thunderstore.io/c/lethal-company/p/9_7_8/LazyMoons/). By hand, put `LazyMoons.dll` in `BepInEx/patchers/LazyMoons/`, not in `plugins`. To check it is working, search for `LazyMoons` in `BepInEx/LogOutput.log`.

To undo everything, remove LazyMoons and delete `BepInEx/cache/scenebundles.txt`. LethalLevelLoader makes a new list on the next launch.

## Known limits

- It only helps the first launch after moons are added or updated. If your moons haven't changed, LethalLevelLoader already skips them.
- It only covers moon scenes (`.lethalbundle` files). Interiors, scrap, enemies, suits and cosmetics still load as usual, so it won't fix every out-of-memory crash.
- Moons still load when you route to them, so there can be a short wait there, as usual.
- It was written for LethalLevelLoader 1.7.13. Other versions are not tested.

## Testing

Checked by our own automated runs with one player on Lethal Company v81: first launches measured with and without it, then landing on two custom moons. Automated two-copies-on-one-PC LAN checks have also run. It has not yet been played with a second player. Details are in [TESTING.md](TESTING.md).

## Licence and credits

GPL-3.0, see [LICENSE](LICENSE).

- [LethalLevelLoader](https://thunderstore.io/c/lethal-company/p/IAmBatby/LethalLevelLoader/) by IAmBatby: LazyMoons writes into LLL's own scene-bundle cache, in the format its code defines.
- The UnityFS header layout and the LZ4 block format are public formats; the reader in `BundleHeader.cs` and `Lz4.cs` was written for this mod.
- [BepInEx](https://github.com/BepInEx/BepInEx) (preloader patcher API, `Paths`, logging).

Developers: how it works, building and the test detail are in [DEVELOPERS.md](DEVELOPERS.md). Changes are in the [changelog](release/CHANGELOG.md).
