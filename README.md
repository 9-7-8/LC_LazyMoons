# LazyMoons

**A BepInEx preloader patcher for Lethal Company v81 that stops LethalLevelLoader (LLL) loading every new or updated custom moon on the first launch after it is added.** It reads each moon bundle's file header and adds the scenes to LLL's own cache list, so LLL treats them as known and loads each moon only when it is routed to.

This is the developer document: what the mod does, how it works, what it touches, and how it has been tested.

- **Store page (player README):** [release/README.md](release/README.md), the README shipped in the Thunderstore package.
- **Thunderstore:** [9_7_8-LazyMoons](https://thunderstore.io/c/lethal-company/p/9_7_8/LazyMoons/), version 0.1.0 (released 2026-11-28).
- **Changelog:** [release/CHANGELOG.md](release/CHANGELOG.md). **Full test results:** [TESTING.md](TESTING.md).
- **Licence:** GPL-3.0, see [LICENSE](LICENSE).

## 1. What it does

[LethalLevelLoader](https://thunderstore.io/c/lethal-company/p/IAmBatby/LethalLevelLoader/) already loads each moon's scene when you route to that moon, and unloads it when you route somewhere else. But the **first launch** after a moon is added or updated is different. To find out which scenes are inside new `.lethalbundle` files, LLL loads all of them, and unloads them only once every bundle has finished loading. In a big pack, that can take gigabytes of memory at once.

Each bundle file has a small header that already lists the scenes inside. Before LLL starts, LazyMoons reads those headers and adds the moons to LLL's list (`BepInEx/cache/scenebundles.txt`). LLL then treats them as moons it already knows and leaves them alone until they are visited. No moon is loaded or unpacked, and no mod file is changed.

Features, all of them:

- Adds every new or updated `.lethalbundle` in `BepInEx/plugins` (searched recursively) to LLL's list, with its scene names, before any plugin's `Awake` runs.
- Keeps lines LLL already wrote; an updated bundle keeps the bundle name LLL found for it before.
- Leaves to LLL, untouched: a list in a format other than `2`; a bundle file name used by more than one file; a bundle whose header can't be read (not UnityFS, LZMA-compressed header, header over 16 MB, truncated or bad LZ4 data); a bundle with no scenes; names that contain `;`, `,`, `/` or `\`.
- Replaces the list in one step through a temporary file (`scenebundles.txt.lazymoons`, then `File.Replace` or `File.Move`), so a crash can't leave half a list.
- Writes one summary line to the BepInEx log (source `LazyMoons`): how many files were added, how many were left to LLL, and how long it took.

**Configuration:** none. LazyMoons has no config file and no `Config.Bind` calls; it is on whenever it is installed. It does not use LethalConfig, because a preloader patcher runs before any plugin (LethalConfig included) is loaded and has nothing a player needs to set.

**Measured effect** (6 moon mods, 31 moon scenes, Lethal Company v81, LLL 1.7.13, 16 GB laptop; Windows commit at the main menu, three launches each):

| | Memory at the main menu | Moon scenes loaded at once |
|---|---|---|
| First launch without LazyMoons | 5.3–5.4 GB | 31 |
| **First launch with LazyMoons** | **4.4 GB** | **0** |
| Later launch without LazyMoons | 4.4 GB | 0 |

Reading all 31 moons' headers took 52–88 ms. Details are in [TESTING.md](TESTING.md).

## 2. How it works

### Architecture

LazyMoons is a **BepInEx 5 preloader patcher**, not a plugin. It ships as `BepInEx/patchers/LazyMoons/LazyMoons.dll`, because it has to run before LLL's `Awake`, which reads the list. It does not use Unity, Harmony or MonoMod, and it rewrites no game or mod code: its `TargetDLLs` is empty and its `Patch(AssemblyDefinition)` does nothing. All the work happens in `Initialize()`, which BepInEx's preloader calls once, before the game's assemblies are loaded.

| File / class | Job |
|---|---|
| `src/LazyMoons/Patcher.cs` (`LazyMoons.Patcher`) | The preloader entry point. `TargetDLLs` (empty), `Patch` (no-op), `Initialize` (wraps `Run` in a try/catch: any exception logs a warning and leaves LLL's list alone). `Run` reads the list, finds new or changed bundles, asks `BundleHeader` for their scenes, and writes the new list. |
| `src/LazyMoons/SceneBundleList.cs` (`LazyMoons.SceneBundleList`) | LLL's list file format (`BepInEx/cache/scenebundles.txt`, format `2`): `TryRead` (returns false, and logs, for an unknown format, so the list is left alone) and `Write` (replaces the list in one step through a temporary file). |
| `src/LazyMoons/BundleHeader.cs` (`LazyMoons.BundleHeader`) | Reads the scene names from a UnityFS bundle's directory block, including LZ4/LZ4HC-compressed headers. Throws on anything it doesn't understand; the caller then leaves that file to LLL. |
| `src/LazyMoons/Lz4.cs` (`LazyMoons.Lz4`) | The small LZ4 block decoder for compressed headers. Throws on bad data. |
| `src/LazyMoons/LazyMoons.csproj` | netstandard2.1 project, references `BepInEx.dll` and `Mono.Cecil.dll` from a profile's `BepInEx/core` (not copied). No PDB, so no local path ends up in the DLL. |
| `tools/package_release.py` | Builds the Thunderstore zip, with the test-code and private-name checks (see Building). |
| `tools/check_headers.py` | Test tool: compares the entries LazyMoons writes with a list LLL made itself on a normal first launch. |
| `tools/measure.sh`, `tools/probe/` | Test tools: measured launches and the landing test, in a `MoonMem-Test` profile only. The probe plugin is never shipped. |

### Flow (preload time)

1. Read `BepInEx/cache/scenebundles.txt` if it exists. If the first line isn't `2` (the format LLL 1.7.13 writes), log a warning and stop. Every later line is `file;bundle name;last-write ticks (local time);scene paths, comma-separated`; lines without exactly 4 parts are dropped, first entry per file name wins.
2. List every `*.lethalbundle` under `BepInEx/plugins`, grouped by file name (LLL matches by file name alone). A name that appears more than once is logged and left to LLL.
3. For each file whose name is new, or whose `File.GetLastWriteTime(...).Ticks` differs from the list (what LLL compares), read its header:
   - check the `UnityFS` signature, skip the two Unity version strings and the file size, read the compressed and uncompressed directory sizes and the flags;
   - align to 16 bytes for format 7+, and seek to the end of the file if the directory is stored at the end (flag `0x80`);
   - decompress the directory if it is LZ4/LZ4HC (compression 2 or 3); anything else but 0 is refused;
   - walk the directory's file entries: names starting with `BuildPlayer-` are scenes, except names ending in `.sharedAssets`, `.resource` or `.resS`.
4. Write an entry `file;bundle name;ticks;Scene1.unity,Scene2.unity,...`. The bundle name is the file name, or the name LLL saved before for that file. The header has no scene folder, and LLL takes only the scene's **name** from the path, so `SceneName.unity` is enough; the `.unity` stays because LLL's pattern needs it.
5. If anything was added, write format `2` plus every entry to `scenebundles.txt.lazymoons` and swap it in.

### Run time

Nothing. Once `Initialize` returns, LazyMoons does no more work. At run time LLL reads the list, sees the moons as known, skips loading them at launch, and loads each moon's scene when it's routed to, exactly as on any later launch.

### Networking (host vs client)

None. LazyMoons only edits a local cache file before the game starts, and sends nothing. In the LLL source read for this (1.7.13), the scene-bundle list is not part of what LLL syncs over the network. Each player's copy of LazyMoons only affects their own first launch. Host and clients don't need to match, but every player who wants the memory saving needs it installed.

### Dependencies and integrations

- **Hard:** BepInExPack 5.4.2305 and LethalLevelLoader 1.7.13 (Thunderstore manifest). The list format and the parts of LLL it relies on were read from LLL 1.7.13's `AssetBundles/AssetBundleInfo.cs`, `AssetBundleLoader.cs`, `LethalBundleManager.cs` and `LethalBundleManifest.cs`; check them again when LLL updates.
- **Soft:** none. No LethalConfig (nothing to configure) and no Coroner (adds no way to die).
- **Other mods:** works with Faster Load AssetBundles 1.2.0 in one test (see Testing). It doesn't touch interiors, scrap, enemies or any non-moon bundle.

## 3. Patched game methods

**Count: 0.** LazyMoons patches no game method and no mod method.

| Type::Method | Patch kind | Can skip original? | Why |
|---|---|---|---|
| (none) | — | — | `Patcher.TargetDLLs` is an empty array and `Patcher.Patch(AssemblyDefinition)` is empty, so BepInEx's preloader hands it no assembly and no IL is rewritten. There are no Harmony patches and no MonoMod hooks. Its only effect is the file write to `BepInEx/cache/scenebundles.txt` described above. |

How this was checked: the shipped DLL (`BepInEx/patchers/LazyMoons/LazyMoons.dll` from `release/LazyMoons-0.1.0.zip`) was run through a Mono.Cecil patch inventory (Harmony attributes, manual `Harmony.Patch` calls, MonoMod `On.`/`IL.` hooks), which found nothing, and decompiled with ilspycmd, which shows the empty `TargetDLLs` and `Patch`. The source in `src/` matches the `v0.1.0` tag apart from one build-path fallback line in the csproj.

## 4. Building

You need the .NET SDK and a mod manager profile with BepInEx 5. `src/LazyMoons/LazyMoons.csproj` reads `BepInEx.dll` and `Mono.Cecil.dll` from the `BepInEx/core` folder of a profile called `RnD-SelfTest`, or `HomeBase-dev` if that one isn't there; change `Core` in the csproj if yours is different. The build copies nothing into any profile.

```
dotnet build -c Release src/LazyMoons
```

The DLL is `src/LazyMoons/bin/Release/netstandard2.1/LazyMoons.dll`. It goes in `BepInEx/patchers/LazyMoons/`, **not** `plugins`.

**Configurations:** LazyMoons has no test code in either configuration: Debug and Release build the same source (no `#if` blocks). The measuring and landing tests live in a separate probe plugin (`tools/probe`), built on its own and only ever put in the `MoonMem-Test` profile. Release is what ships.

**Packaging:** add the version to the csproj and to `release/CHANGELOG.md`, build Release, then

```
python -I tools/package_release.py
```

It makes `release/LazyMoons-<version>.zip` (manifest, icon, `release/README.md`, changelog, LICENSE, and the DLL under `BepInEx/patchers/LazyMoons/`). It refuses to package if:
- the DLL is older than any source file;
- the decompiled DLL (ilspycmd) contains any test-code pattern (`SelfTest`, `smoketest`, a `class ...Test...`, `GetCommandLineArgs`, `GetEnvironmentVariable`, `TestLog`), which is Thunderstore's rule of no test code in a release. `python -I tools/package_release.py --check <dll>` runs only this check;
- any file in the package contains a private name;
- the icon isn't 256x256 or the description is over 250 characters.

## 5. Testing

Every run so far is one of our own automated checks, not human play: a probe plugin drove the game, and nobody played it by hand. The memory and landing runs were all on 2026-11-28, on Lethal Company v81 with LLL 1.7.13, on one Windows laptop with 16 GB of RAM, with **one player** hosting a LAN game alone. **No human multiplayer play has been done yet.** The memory comparison used the prototype (then called MoonIndex, the same code under another name); the 0.1.0 build, and then the packaged 0.1.0 DLL, were run again afterwards. No run failed.

**How a test run works:**

1. `tools/measure.sh` starts the game through Steam with the `MoonMem-Test` profile. For a "first launch" it deletes LLL's list (`BepInEx/cache/scenebundles.txt`) first, so LLL treats every moon as new.
2. A small probe plugin (`tools/probe`, test profile only) records the game's memory (Windows commit) and how many moon scenes are loaded at once, at fixed points: plugins loaded, LLL finished, 20 seconds later, and the main menu.
3. For a landing run, the probe also hosts a LAN game on a throwaway save and checks 11 things: Bozoros and Xenos aren't loaded before they're visited and load when routed to; each landing uses the right scene and generates the facility; each takeoff works; Bozoros unloads after routing to Xenos, and both unload after routing to Experimentation.
4. The probe writes a timeline with PASS or FAIL for each check, then closes the game. The game log is also kept and read for errors (`tools/results/`).
5. Separately, `tools/check_headers.py` compares the moon entries LazyMoons writes with the list LLL made itself.

The test profile had LLL, 6 moon mods (Bozoros, Xenos, Tartarus, Kenjis_Moons, Beanies_Moons and Syndication_moon: 31 moon scenes, 44 moons in the terminal), the libraries they need, and the probe. No other content mods. Running the tests yourself is described in [TESTING.md](TESTING.md#running-the-tests).

**Automated two-client LAN checks** (2026-12-02): two copies of the game on one PC over LAN, driven by the Modpack Builder smoke-test plugin; logs and summaries in [test-logs/](test-logs/). With LazyMoons 0.1.0, LLL and FixPluginTypesSerialization the check passed (client joined, host landed and collected scrap, both back in orbit, no differences between host and client). In a combined-pack run the client couldn't join; the summary traces that to the Diversity v81 Patch, not this mod. These catch basic multiplayer errors; they are not human play and don't count as a multiplayer test.

**Help test it with two players:** [how to test](https://9-7-8.github.io/LC_LazyMoons/test-logs/HOW-TO-TEST.html).

**Not tested:**
- Multiplayer with people playing (only the automated two-client check above).
- Landing on the other 29 moons.
- A full modpack, or BundleSlimmer or BaconMemory. Faster Load was tested only with its moon copies already made, not visiting a moon before it has a copy.
- A crash partway through a first launch (from reading LLL's code, such a crash could repeat on every launch; it hasn't been reproduced).
- Versions of LLL other than 1.7.13.

<details><summary>Every test run (14), copied from TESTING.md</summary>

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

</details>

## 6. Known limits

- **It only helps the first launch after moons are added or updated.** On later launches LLL already skips known moons.
- **It only covers moon scenes** in `.lethalbundle` files. Interiors, scrap, enemies, cosmetics and other mod files still load as usual, and they can be most of a big pack. Compression mods such as [Faster Load AssetBundles](https://thunderstore.io/c/lethal-company/p/DiFFoZ/BepInEx_Faster_Load_AssetBundles_Patcher/) work on those too.
- **Moons still load when you route to them**, so there may be a short wait there, as on any later launch. LLL keeps a moon loaded after takeoff, until you route to another one.
- **Bundle name:** the header has no bundle name, so a new file gets its file name. That matched LLL for 30 of 31 moons; Bozoros (really `bozoros_moon/bozorosscene.lethalbundle`) differed and still worked. LLL uses this name for a group's display name, as a fallback source name for some content, and when a mod asks for a bundle by name; other mods could also read it.
- **Scene path:** written as `SceneName.unity` without folders. In the LLL source read, only the scene name is used.
- **List format:** only format `2` (LLL 1.7.13) is edited. If there's no list yet, LazyMoons writes one in format 2; if a later LLL expects another format, LLL 1.7.13's code would ignore it and make a new one.
- **Unreadable headers** (LZMA-compressed, damaged, or unusual) and duplicate file names are left to LLL, which then loads them on the first launch as usual.
- **To undo everything:** remove LazyMoons and delete `BepInEx/cache/scenebundles.txt`. LLL makes a new list on the next launch.

## 7. Licence and credits

Licensed under the GPL-3.0; see [LICENSE](LICENSE).

- [LethalLevelLoader](https://thunderstore.io/c/lethal-company/p/IAmBatby/LethalLevelLoader/) by IAmBatby: LazyMoons writes into LLL's own scene-bundle cache, in the format its code defines.
- The UnityFS header layout and the LZ4 block format are public formats; the reader in `BundleHeader.cs` and `Lz4.cs` was written for this mod.
- [BepInEx](https://github.com/BepInEx/BepInEx) (preloader patcher API, `Paths`, logging).
