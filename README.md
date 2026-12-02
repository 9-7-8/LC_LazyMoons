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

## Building it

You need the .NET SDK and a mod manager profile with BepInEx. `src/LazyMoons/LazyMoons.csproj` expects a profile called `RnD-SelfTest`; change `Core` in that file if yours is different. Then run `dotnet build -c Release src/LazyMoons`. The file goes in `BepInEx/patchers/LazyMoons/`, **not** `plugins`.

Licensed under the GPL-3.0; see [LICENSE](LICENSE).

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
