---
title: Could LazyMoons keep custom moons out of memory until they are routed to?
by: claude
reviewed: no
date: 2026-12-06
---
# Study: loading moons only on route (Claude's draft)

The question: could an update to LazyMoons make the game load a custom moon into memory only when the crew routes to it? This is a study only. No mod code was changed and nothing was released.

## Short answer
- **Most of each moon already loads only on route.** LethalLevelLoader (LLL) keeps every moon's *scene* bundle out of memory until you route there and unloads it when you route somewhere else. LazyMoons makes that true on the first launch too. The 19 modded moons' scenes add up to about 1.26 GB (unpacked) on disk, and none of it is in memory at the menu.
- **The part that stays in memory all session is each moon's small "content" bundle** (its level settings, its scrap and the like). For the 19 moons in the tested pack, that is **about 880 MB of Unity's memory at the main menu**: about 290 MB is the bundles' own data, which LLL never unloads, and about 590 MB is what was loaded from them (mostly sounds and textures). **Two moons hold 44% of it:** Outpost 31 (214 MB) and 38 Crest (178 MB). Most others hold 3 to 50 MB.
- That is less than a tenth of the game's memory at the menu (10.3 to 10.4 GB commit). **The biggest growth isn't moons at all:** going from the menu into the ship added 3.4 GB (10.4 to 13.8 GB), and the session's peak (14.9 GB) was reached in orbit before any landing.
- **Recommendation: don't build load-on-route into LazyMoons.** Doing it properly means delaying content that LLL, the network code and saves need before the lobby starts (scrap and enemy network prefabs, the moon list, terminal pages, weather), on every player's game at once. It is a large, risky rewrite of LLL's job for at most about 0.9 GB. Cheaper options cover most of the same memory: try **BaconMemory** (sounds) and **Faster Load AssetBundles Patcher** (bundle data) on a copy of the pack, and look at the two heavy moons. The menu-to-ship jump deserves its own study.

## Numbers
Measured in game on a copy of a 203-plugin pack with 19 modded moons (Lethal Company v81, LLL 1.7.13, LazyMoons 0.1.0, Blame Finder 0.2.0; 16 GB laptop). "Held" = Unity's own allocated memory (`Profiler.GetTotalAllocatedMemoryLong`) freed when the moon's content bundle was unloaded at the main menu. "Bundle data" = freed by `Unload(false)` (objects kept); "loaded assets" = the rest. "Scene" = the moon's scene bundle, unpacked size from the file header, loaded only on route.

| Moon (mod) | Held all session | of which bundle data | of which loaded assets | Scene, loaded only on route (unpacked) |
|---|---|---|---|---|
| Outpost 31 (LethalMatt) | 214 MB | 127 | 87 | 12 MB |
| 38 Crest (Guodan) | 178 | 61 | 117 | 146 |
| 823 Bozoros (LethalMatt) | 91 | 9 | 82 | 59 |
| 57 Asteroid-13 (Magic_Wesley) | 77 | 15 | 62 | 61 |
| 112 Aquatis (sfDesat) | 50 | 6 | 44 | 65 |
| Crystallum (Tolian) | 43 | 6 | 37 | 71 |
| 82 Solitude (Beaniebe) | 39 | 3 | 36 | 58 |
| 84 Junic (Magic_Wesley) | 38 | 11 | 27 | 97 |
| 164 Dreck (Magic_Wesley) | 26 | 14 | 12 | 82 |
| 130 Gorgonzola (Nikki) | 25 | 7 | 18 | 69 |
| Secret Labs (Zingar) | 17 | 9 | 8 | 88 |
| 196 Baykal (DemonMae) | 17 | 5 | 12 | 24 |
| 432 Amantia (DemonMae) | 17 | 5 | 12 | 47 |
| 64 Halation (DemonMae) | 16 | 5 | 11 | 56 |
| 276 Makron (DemonMae) | 13 | 4 | 9 | 21 |
| 81 Deadlock (TheWildSkelaah) | 11 | 2 | 9 | 29 |
| 989 Scald (DemonMae) | 5 | 2 | 3 | 33 |
| 290 Summit (RosiePies) | 4 | 3 | 1 | 217 |
| 5 Halcyon (Beaniebe) | 3 | 1 | 2 | 34 |
| **All 19** | **884 MB** | **295** | **589** | **1,257 MB** |

What kind of memory the loaded assets are (estimates from each object's format and size, since the game's release build reports zero for most of them): **sounds up to about 540 MB** (if every clip is unpacked; an upper bound), **textures about 270 MB**, **meshes about 13 MB**. So sounds are likely the larger half, then textures. On disk the content bundles are 75% textures, but most of those textures are never loaded.

Other measurements from the same runs:

| | Commit (Windows) | Unity allocated |
|---|---|---|
| Main menu, settled (4 launches) | 10,275-10,388 MB | 4,414 MB |
| In the ship, orbit | 13,804 MB (peak so far 14,886) | 4,443 MB |
| Landed on 290 Summit (217 MB scene) | 14,614 MB | 4,757 MB (+314 vs orbit) |
| Landed on 84 Junic (97 MB scene; Summit unloaded on route) | 14,702 MB | 4,767 MB (+160 vs orbit) |
| Landed on Outpost 31 (12 MB scene) | 14,697 MB | 4,622 MB (+57 vs orbit) |
| All 120 other loaded bundles (not moons), `Unload(false)` at the menu | 36 MB freed | 941 MB freed |

- **Freed memory mostly stays with the game.** Unloading all 19 moon content bundles at the menu freed 884 MB inside Unity but lowered commit by only 410 MB; Unity keeps the rest reserved and reuses it for what loads next. So a saving shows up as less growth later in the session, not as a lower number right away. In orbit, the same unload lowered commit by 415 MB.
- A landing's own cost (scene plus interior, scrap and monsters) was 57 to 314 MB of Unity memory here, and LLL frees the scene when the crew routes to another moon.

## How it was measured
- A copy of the pack's profile, with a throwaway probe plugin (never shipped, not in this repo) and Blame Finder, driven by the Modpack Builder smoke test. The game's save and settings folder was backed up first and restored byte-identical afterwards; the copy was deleted.
- **Run 1:** menu, new save, ship, then route and land on 290 Summit, 84 Junic and Outpost 31 (20 s each, back to orbit each time). Snapshots of every loaded object at each step. Before quitting, each moon's content bundle was unloaded with `Unload(true)` in orbit.
- **Run 2 (twice) and run 3:** menu only. Run 2: `Unload(false)` on each moon content bundle, then on every other loaded bundle, one at a time (bundle data only, objects kept). Run 3: `Unload(true)` on each moon content bundle (everything it holds). Each step records commit and Unity's allocated memory.
- Bundle contents on disk were read with UnityPy (object sizes by type, including streamed texture and sound data). All 45 `.lethalbundle` files in the pack are LZMA.
- Errors: run 1 logged errors during the tour that weren't caused by the probe (a `PlayAudioAnimationEvent.PlayAudio2Oneshot` NullReferenceException repeated on landing on 290 Summit, Huntdown, Emergency Dice). Most of Blame Finder's 2,190 come after the tour, when the probe deliberately destroyed assets still in use.
- Not measured: two players, a whole session's worth of landings, and how much of the menu's 10.3 GB commit is the graphics driver (the release build doesn't report it).

## What LLL does with each bundle (LLL 1.7.13 source, decompiled from the pack's copy)
- **At launch** (`LethalBundleManager.TryLoadLethalBundles`, `AssetBundles/AssetBundleLoader.LoadAllBundles`): every `.lethalbundle` under `plugins` is found. Scene bundles it already knows (from `BepInEx/cache/scenebundles.txt`, which LazyMoons fills) are skipped. Every other bundle is loaded with `AssetBundle.LoadFromFileAsync`.
- **What it reads from a content bundle** (`FindContentInAssetBundleGroup`): `LoadAllAssets<ExtendedMod>()`, or, if there is none, `LoadAllAssets<ExtendedContent>()`. Unity loads everything those objects point to: the `ExtendedLevel` and its `SelectableLevel` (spawn tables, scrap `Item`s and their prefabs, enemies, preview text), story logs, footstep surfaces. Assets nothing points to stay in the file, which is why most of Crest's and Outpost 31's textures are never loaded.
- **What it keeps:** content bundles are "Standard" bundles and are never unloaded. `TryUnloadBundle` returns early unless `IsHotReloadable`, which is only set for scene ("Streaming") bundles. After processing, LLL calls `Resources.UnloadUnusedAssets` and `Caching.ClearCache` (`ClearCacheRoutine`), but the content objects stay referenced by `PatchedContent.ExtendedMods`, `ExtendedLevel`, `StartOfRound.levels` and the item and enemy lists.
- **What must exist before the lobby starts** (`Patches.GameNetworkManagerStart_Prefix`, `AssetBundleLoader.NetworkRegisterCustomContent`, `Patches.StartOfRoundAwake_Prefix`): network prefabs for every custom scrap item, enemy, vehicle, unlockable and dungeon object (`NetworkManager.AddNetworkPrefab`); each custom scene name for Netcode's scene list (`NetworkScenePatcher.AddScenePath`); the levels in `StartOfRound.levels`; terminal keywords and moon pages (`TerminalManager`); weather (`SetPlanetsWeather` waits for custom levels).
- **On route** (`NetworkBundleManager.Refresh`, `RefreshLoadStatus`): only groups that hold the moon's *scene* load. The host waits until every player reports the scene bundle loaded (`playersLoadStatus`, `allowedToLoadLevel`) before landing. Content groups have no scenes, so they're never part of a route.

## Options
| Option | Saves (from the numbers above) | Work | Multiplayer / desync risk | What could break |
|---|---|---|---|---|
| **(a)** Free sounds and textures of moons you're not on, reload on route | up to about 590 MB (the loaded assets); realistically the sounds, about 300-500 MB | Medium: `AudioClip.UnloadAudioData` and `Resources.UnloadAsset`, per moon, on route | Low: local only | Scrap from other moons sits in the ship and needs its textures and sounds; a texture freed while in use reloads with a hitch; sounds that play before they reload are silent. **BaconMemory already does the sound half** for `.lethalbundle` files (short sounds load on first play, long ones stay compressed). |
| **(b)** Cache each moon's metadata, register stub levels, load the whole content bundle on route on every client | at most 884 MB, minus scrap and enemies that must stay registered | Very large: a second LLL inside LazyMoons, written for many moon mods that are built differently | **High**: network prefabs must be registered with the same hashes on every player before the lobby; scrap carried home and saved needs its prefab at every load; late joiners; DawnLib and other mods read the content at launch | Saves, scrap in the ship, terminal pages, weather, other mods' moon configs; and every LLL update |
| **(c1)** Faster Load AssetBundles Patcher (DiFFoZ, LZ4 copies of bundles) | the bundle-data part: up to about 295 MB for moons and up to about 940 MB for all other bundles (not measured in this pack yet; earlier small-profile test: removed the first-launch extra, about 90 MB on later launches) | None (an existing mod) | None (local file copies) | Needs a few GB of disk; deletes copies unused for 7 days, so a slow launch can come back |
| **(c2)** BaconMemory (baconya, 1.1.0) | its page claims about 1.7 GB in a 100+ mod pack (sounds about 900 MB, shaders about 630 MB, the game's own sounds about 190 MB); covers the moon sounds above | None (an existing mod) | Low (local); not tested here | Bundle copies on disk (about 4 GB in its author's pack); a mod that unloads a `.lethalbundle` but keeps its assets loses short sounds (it detects this) |
| **(d)** `Unload(false)` each moon content bundle once LLL has registered it | about 295 MB (the bundle data) | Small | Low (local; LLL never reloads content groups on route) | Sounds set to load on demand, including BaconMemory's, can't load anymore; anything that later asks LLL for the bundle by name gets nothing. Conflicts with (c2). |
| **(e)** Leave out or replace the two heavy moons | 392 MB (Outpost 31 214, Crest 178) | None | None | Two moons fewer |

**Worth building?** Not (b). (a) and (d) would each save a few hundred MB, but (c1) and (c2) already exist, cover most of the same memory, and also work on the 120 non-moon bundles, which hold more. If any of this is tried, the order would be: **BaconMemory, then Faster Load, on a copy of the pack**, measured the same way (menu, ship, three landings).

## How it would be tested
- Solo first, on a copy of the pack with Blame Finder: launch, menu, ship, then the moon tour over all 19 modded moons, comparing commit and Unity memory with this study's runs.
- Then a **two-copy LAN test** (host plus client): both route to each modded moon; carry one moon's scrap back to the ship; save, quit and reload; a client joins late after a route; check that the client sees the same moon, scrap and monsters, and that nothing desyncs (no "network prefab not found" or hash mismatch errors).
- Every run's errors are compared with the runs above, so only new errors count.

## One test: BaconMemory + Faster Load (2026-12-06)
In plain English: with **BaconMemory 1.1.0** and **Faster Load AssetBundles Patcher 1.2.0** added to a copy of the same pack, the memory the 19 moons hold all session went from **884 MB to 249 MB** by Unity's own count: from about **47 MB to about 13 MB per moon**, about 72% less. Outpost 31 dropped from 214 to 24 MB and 38 Crest from 178 to 20 MB. The whole game also got lighter, not only the moons: about **1.6 GB less at the main menu, 1.9 GB less in orbit and at the peak**, and the menu came up about 45 s sooner. No new errors; one warning from BaconMemory (below).

One catch: when the moons' content bundles were unloaded at the menu, Windows got back about the same amount as before (479 MB now, 410 MB before). Part of what a moon holds is now outside Unity's counter (most likely its sounds kept compressed and the bundle's own data), so per moon the real saving is somewhere between that small change and the 34 MB Unity sees. The whole-game drop above is the solid number.

For a 200-moon pack, by Unity's count: about 9.3 GB of moon memory before, about 2.6 GB with both mods. By what Windows gets back on unloading, about 4.3 GB before and about 5.0 GB after, so there that part didn't shrink. Either way, a 200-moon pack is still heavy; these two mods take about 1.6-1.9 GB off everything else.

| | Before (D3, no extra mods) | With BaconMemory + Faster Load | Change |
|---|---|---|---|
| Moon memory at the menu, Unity's count (all 19, `Unload(true)` one by one) | 884 MB | 249 MB | -635 MB (-72%) |
| Per moon, average | 46.5 MB | 13.1 MB | -33 MB |
| Outpost 31 / 38 Crest | 214 / 178 MB | 24 / 20 MB | -190 / -158 |
| Biggest moon now | Outpost 31, 214 MB | 823 Bozoros, 36 MB | |
| Windows commit given back by that unload | 410 MB | 479 MB | +69 |
| Unity allocated at the menu (everything) | 4,414 MB | 2,491 MB | -1,923 MB |
| Main menu commit | 10,275-10,388 MB | 8,665-8,727 MB | about -1.6 GB |
| In the ship (orbit) commit | 13,804 MB | 11,919 MB | -1,885 MB |
| Landed on 290 Summit | 14,614 MB | 12,491 MB | -2,123 MB |
| Peak commit (whole run) | 14,886 MB | 12,987 MB | -1,899 MB |
| Game start to main menu (Blame Finder) | 164.6 s | 113.3-121.0 s | about -45 s |

Per moon, Unity's count at the menu, before -> after (MB): Outpost 31 214 -> 24, 38 Crest 178 -> 20, 823 Bozoros 91 -> 36, 57 Asteroid-13 77 -> 29, 112 Aquatis 50 -> 3, Crystallum 43 -> 8, 82 Solitude 39 -> 4, 84 Junic 38 -> 27, 164 Dreck 26 -> 13, 130 Gorgonzola 25 -> 19, Secret Labs 17 -> 7, 196 Baykal 17 -> 12, 432 Amantia 17 -> 12, 64 Halation 16 -> 11, 276 Makron 13 -> 9, 81 Deadlock 11 -> 9, 989 Scald 5 -> 3, 290 Summit 4 -> 2, 5 Halcyon 3 -> 3.

How it was run: a copy of the same pack (205 plugins with the two mods, Blame Finder, the same probe as above), nothing changed in any real profile. Launch 1 was a warm-up: Faster Load made LZ4 copies of 190 bundles (1.5 GB on disk) and BaconMemory checked 197 bundles at the menu in 28 s and made copies of 81 (1.7 GB on disk). Launch 2: menu only, then `Unload(true)` of each moon's content bundle (like run 3 above). Launch 3: menu, new save, ship, one landing on 290 Summit, back to orbit. BaconMemory reported at the menu: 59 bundles loaded from its copies, 209 long sounds kept compressed, 750 short sounds left to load on first play, "about 671 MB" saved right now. The game's save folder was restored byte-identical; the copy, the downloads and both caches were deleted afterwards.

Errors: every error Blame Finder listed in launch 3 also appeared in run 1 above (the `PlayAudio2Oneshot` NullReferenceException on 290 Summit, navmesh and fire-exit notices, and the probe's own teardown when quitting). None came from either mod. **One warning from BaconMemory:** Enemy Sound Fixes unloads its bundle but keeps what it loaded, so its short sounds that haven't played can't load in that session; BaconMemory then loads that bundle as it is from the next start. Worth a listen with Enemy Sound Fixes before adding it. Not tested: two players, more than one landing, a whole session, and the extra 3.2 GB of disk the two caches need (Faster Load deletes copies unused for 7 days).

## Status, 2026-12-07 (Claude)
- Nothing new to measure: the numbers above are still the current pack's (LLL 1.7.13, LazyMoons 0.1.0).
- Her pick on the cheaper route is done: BaconMemory and Faster Load are in the Friends Pack since 2026-12-06 (two-copy LAN run `friends-pack/group-logs/D3-2026-12-06-lan/`, no errors of theirs) and in Modpack Builder's Core essentials. That took moon memory from 884 to 249 MB (Unity's count) and about 1.6-1.9 GB off the whole game.
- What's left for load-on-route in LazyMoons: at most the remaining ~249 MB, for option (b)'s risk (network prefabs, saves, late joiners, every LLL update). Still my reading: don't build it. Asked on her Questions page (2026-12-07) so the queue item can close.
