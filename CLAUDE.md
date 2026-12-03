# LazyMoons (LC_LazyMoons): read this first

A Lethal Company mod by the user. It stops LethalLevelLoader (LLL) loading every new custom moon on the first launch after they're added or updated. Started 2026-11-28.

- **Repo:** github.com/9-7-8/LC_LazyMoons (public, approved by the user on 2026-11-28). Commit **and push** after every set of changes, only when the build succeeds. Never put the user's name in any file; check before every commit.
- **Thunderstore:** `9_7_8-LazyMoons`, https://thunderstore.io/c/lethal-company/p/9_7_8/LazyMoons/. 0.1.0 was released 2026-11-28 (categories Mods, BepInEx, Moons, Performance, Client-side, AI Generated), with a GitHub release. Each new release needs the user's yes. It's in both of the user's modpacks, 2026.11.27.01 and HomeBase-dev, from Thunderstore (2026-11-28). Never put a build in either one.
- **Release:** add the version to the csproj and `release/CHANGELOG.md`, build, then run `python -I tools/package_release.py`. It stops if the package has a private name in it. The store page is `release/README.md`.
- **It's a BepInEx preloader patcher**, not a plugin: `BepInEx/patchers/LazyMoons/LazyMoons.dll`. It has to run before LLL's `Awake`, which reads the list. It patches no game code and doesn't use Unity.
- **Build:** `dotnet build -c Release src/LazyMoons`. This doesn't copy it into any profile. Never copy a build into a profile while the game is running.
- **Log:** lines from `LazyMoons` in `BepInEx/LogOutput.log`.

## How it works
1. Reads `BepInEx/cache/scenebundles.txt` if it exists. If the first line isn't format `2`, it stops. Lines after that are `file;bundle name;last-write ticks (local time);scene paths, comma-separated`.
2. For each `.lethalbundle` in `plugins` that's new or whose time changed, it reads the UnityFS header. Entries named `BuildPlayer-<scene>` are scenes; names ending in `.sharedAssets`, `.resource` or `.resS` aren't.
3. It adds those moons and replaces the list in one step, using a temporary file. LLL then skips them at launch and loads each one when the player routes there.
4. Anything unusual is left to LLL: unreadable or LZMA-compressed headers, or the same file name used twice.

LLL takes only the scene's **name** from the path, so `SceneName.unity` is enough. Keep the `.unity`, because LLL's pattern needs it. Check this again when LLL updates (`AssetBundles/AssetBundleInfo.cs`, `AssetBundleLoader.cs`, `LethalBundleManager.cs`, `LethalBundleManifest.cs`).

## Map
| Path | What |
|---|---|
| `src/LazyMoons/Patcher.cs` | Updates LLL's list (the preloader entry point) |
| `src/LazyMoons/SceneBundleList.cs` | Reads and writes LLL's list file (format `2`) |
| `src/LazyMoons/BundleHeader.cs`, `Lz4.cs` | Reads scene names from a bundle's header, including LZ4 |
| `tools/check_headers.py` | Compares headers with a list LLL made itself (a normal first launch, without LazyMoons) |
| `tools/measure.sh`, `tools/probe/` | Measured launches and the landing test, in the `MoonMem-Test` profile only |
| `TESTING.md` | Results and what hasn't been tested |
