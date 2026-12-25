# LazyMoons: developer notes

How the mod works, what it touches, how to build it and how it is tested. The player page is [README.md](README.md); the store page is [release/README.md](release/README.md); full test results are in [TESTING.md](TESTING.md).

## What it does

[LethalLevelLoader](https://thunderstore.io/c/lethal-company/p/IAmBatby/LethalLevelLoader/) (LLL) loads each moon's scene when you route to that moon, and unloads it when you route somewhere else. The first launch after a moon is added or updated is different: to find out which scenes are inside new `.lethalbundle` files, LLL loads all of them, and unloads them only once every bundle has finished loading.

Each bundle file has a small header that already lists the scenes inside. Before LLL starts, LazyMoons reads those headers and adds the moons to LLL's list (`BepInEx/cache/scenebundles.txt`). LLL then treats them as moons it already knows and leaves them alone until they are visited. No moon is loaded or unpacked, and no mod file is changed.

- Adds every new or updated `.lethalbundle` in `BepInEx/plugins` (searched recursively) to LLL's list, with its scene names, before any plugin's `Awake` runs.
- Keeps lines LLL already wrote; an updated bundle keeps the bundle name LLL found for it before.
- Leaves to LLL, untouched: a list in a format other than `2`; a bundle file name used by more than one file; a bundle whose header can't be read (not UnityFS, LZMA-compressed header, header over 16 MB, truncated or bad LZ4 data); a bundle with no scenes; a file name that contains `;`; scene names that contain `;`, `,`, `/` or `\`.
- Replaces the list in one step through a temporary file (`scenebundles.txt.lazymoons`, then `File.Replace` or `File.Move`), so a crash can't leave half a list.
- Writes one summary line to the BepInEx log (source `LazyMoons`): how many files were added, how many were left to LLL, and how long it took.

**Configuration:** none. No config file and no `Config.Bind` calls. It does not use LethalConfig, because a preloader patcher runs before any plugin is loaded and has nothing a player needs to set.

## Architecture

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

## Flow (preload time)

1. Read `BepInEx/cache/scenebundles.txt` if it exists. If the first line isn't `2` (the format LLL 1.7.13 writes), log a warning and stop. Every later line is `file;bundle name;last-write ticks (local time);scene paths, comma-separated`; lines without exactly 4 parts are dropped, first entry per file name wins.
2. List every `*.lethalbundle` under `BepInEx/plugins`, grouped by file name (LLL matches by file name alone). A name that appears more than once is logged and left to LLL.
3. For each file whose name is new, or whose `File.GetLastWriteTime(...).Ticks` differs from the list (what LLL compares), read its header:
   - check the `UnityFS` signature, skip the two Unity version strings and the file size, read the compressed and uncompressed directory sizes and the flags;
   - align to 16 bytes for format 7+, and seek to the end of the file if the directory is stored at the end (flag `0x80`);
   - decompress the directory if it is LZ4/LZ4HC (compression 2 or 3); anything else but 0 is refused;
   - walk the directory's file entries: names starting with `BuildPlayer-` are scenes, except names ending in `.sharedAssets`, `.resource` or `.resS`.
4. Write an entry `file;bundle name;ticks;Scene1.unity,Scene2.unity,...`. The bundle name is the file name, or the name LLL saved before for that file. The header has no scene folder, and LLL takes only the scene's **name** from the path, so `SceneName.unity` is enough; the `.unity` stays because LLL's pattern needs it.
5. If anything was added, write format `2` plus every entry to `scenebundles.txt.lazymoons` and swap it in.

**Run time:** nothing. Once `Initialize` returns, LazyMoons does no more work. LLL reads the list, sees the moons as known, skips loading them at launch, and loads each moon's scene when it's routed to, exactly as on any later launch.

**Networking:** none. LazyMoons only edits a local cache file before the game starts, and sends nothing. In the LLL source read for this (1.7.13), the scene-bundle list is not part of what LLL syncs over the network. Each player's copy only affects their own first launch.

## Dependencies

- **Hard:** BepInExPack 5.4.2305 and LethalLevelLoader 1.7.13 (Thunderstore manifest). The list format and the parts of LLL it relies on were read from LLL 1.7.13's `AssetBundles/AssetBundleInfo.cs`, `AssetBundleLoader.cs`, `LethalBundleManager.cs` and `LethalBundleManifest.cs`; check them again when LLL updates.
- **Soft:** none. No LethalConfig (nothing to configure) and no Coroner (adds no way to die).
- **Other mods:** works with Faster Load AssetBundles 1.2.0 in one test (see [TESTING.md](TESTING.md)). It doesn't touch interiors, scrap, enemies or any non-moon bundle.

## Patched game methods

**Count: 0.** LazyMoons patches no game method and no mod method.

| Type::Method | Patch kind | Can skip original? | Why |
|---|---|---|---|
| (none) | n/a | n/a | `Patcher.TargetDLLs` is an empty array and `Patcher.Patch(AssemblyDefinition)` is empty, so BepInEx's preloader hands it no assembly and no IL is rewritten. There are no Harmony patches and no MonoMod hooks. Its only effect is the file write to `BepInEx/cache/scenebundles.txt` described above. |

## Building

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

## Testing

Results, the table of every test run, what is not tested and how to run the tests yourself are in [TESTING.md](TESTING.md). Logs of the automated two-client LAN checks are in [test-logs/](test-logs/). To help test it with two players: [how to test](https://9-7-8.github.io/LC_LazyMoons/test-logs/HOW-TO-TEST.html).

In short: every run is one of our own automated checks with one player (a probe plugin drives the game), on Lethal Company v81 with LLL 1.7.13 and 6 moon mods (31 moon scenes). The automated two-client LAN checks catch basic multiplayer errors; they are not human play.

## Known limits (developer detail)

- **Bundle name:** the header has no bundle name, so a new file gets its file name. That matched LLL for 30 of 31 moons; Bozoros (really `bozoros_moon/bozorosscene.lethalbundle`) differed and still worked. LLL uses this name for a group's display name, as a fallback source name for some content, and when a mod asks for a bundle by name; other mods could also read it.
- **Scene path:** written as `SceneName.unity` without folders. In the LLL source read, only the scene name is used.
- **List format:** only format `2` (LLL 1.7.13) is edited. If there's no list yet, LazyMoons writes one in format 2; if a later LLL expects another format, LLL 1.7.13's code would ignore it and make a new one.
- **Unreadable headers** (LZMA-compressed, damaged, or unusual) and duplicate file names are left to LLL, which then loads them on the first launch as usual.
- **A crash partway through a first launch** is not tested; from reading LLL's code, such a crash could repeat on every launch.
