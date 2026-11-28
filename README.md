# LazyMoons

**Custom moons don't have to load the first time you start the game.** LazyMoons is a small Lethal Company mod for modpacks with lots of custom moons. The first launch after you add or update moons uses less memory, so it's less likely to crash a PC that's low on RAM.

## What it does

[LethalLevelLoader](https://thunderstore.io/c/lethal-company/p/IAmBatby/LethalLevelLoader/) (LLL) already loads each moon's scene when you route to that moon, and unloads it when you route somewhere else. But the **first launch** after a moon is added or updated is different. To find out what's inside the new moon files, LLL loads all of them, and unloads them only once every bundle has finished loading. In a big pack, that can take gigabytes of memory.

Each file has a small header that already says which scenes are inside. Before LLL starts, LazyMoons reads those headers and adds the moons to LLL's own list. LLL then treats them as moons it already knows and leaves them alone until you visit. It's quick and doesn't change any mod files.

## Does it help?

Measured with 6 moon mods (31 moon scenes), Lethal Company v81 and LLL 1.7.13, on a laptop with 16 GB of RAM. "Memory" is the memory Windows has promised the game (its commit). Each result covers three launches.

| | Memory at the main menu | Moon scenes loaded at once |
|---|---|---|
| First launch without LazyMoons | 5.3–5.4 GB | 31 |
| **First launch with LazyMoons** | **4.4 GB** | **0** |
| Later launch without LazyMoons | 4.4 GB | 0 |

Reading all 31 moons' headers took less than a tenth of a second. Your savings depend on your moons. [TESTING.md](TESTING.md) has the full results and what hasn't been tested.

## What it doesn't do

- **It won't help on later launches** if your moons haven't changed. LLL already skips them.
- **It only covers moon scenes** in `.lethalbundle` files. Interiors, scrap, enemies, cosmetics and other mod files still load as usual, and they can be most of a big pack. Compression mods such as [Faster Load AssetBundles](https://thunderstore.io/c/lethal-company/p/DiFFoZ/BepInEx_Faster_Load_AssetBundles_Patcher/) work on those too. Faster Load 1.2.0 and LazyMoons worked together in one test, with Faster Load's copies of the moons already made; see [TESTING.md](TESTING.md).
- **Moons still load when you route to them**, so you may wait a moment there, just as on any later launch.
- LLL keeps a moon loaded after takeoff, until you route to another one.

## If something looks wrong

If LazyMoons can't safely read a moon file, it leaves that one to LLL. If LLL's list is in a format it doesn't recognise, it leaves the whole list alone. To see what it did, search for `LazyMoons` in `BepInEx/LogOutput.log`.

To undo everything, remove LazyMoons and delete `BepInEx/cache/scenebundles.txt`. LLL makes a new list on the next launch.

## Building it

You need the .NET SDK and a mod manager profile with BepInEx. `src/LazyMoons/LazyMoons.csproj` expects a profile called `RnD-SelfTest`; change `Core` in that file if yours is different. Then run `dotnet build -c Release src/LazyMoons`. The file goes in `BepInEx/patchers/LazyMoons/`, **not** `plugins`.

Licensed under the GPL-3.0; see [LICENSE](LICENSE).
