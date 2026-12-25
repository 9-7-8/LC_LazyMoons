using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Logging;
using Mono.Cecil;

namespace LazyMoons
{
    /// <summary>Runs before any plugin. LethalLevelLoader (LLL) loads every moon scene file it doesn't know yet,
    /// all together, just to learn which scenes are inside. Each file's small header already says that, so this adds the
    /// missing moons to LLL's own list (BepInEx/cache/scenebundles.txt). LLL then treats them as known: it skips them at
    /// launch and loads each when it's needed. No moon is loaded or unpacked here.
    /// If anything looks unusual, that file (or the whole list) is left alone and LLL does what it normally does.</summary>
    public static class Patcher
    {
        /// <summary>The assemblies BepInEx should hand to <see cref="Patch"/>: none, this changes no game code.</summary>
        public static IEnumerable<string> TargetDLLs { get; } = Array.Empty<string>();

        /// <summary>Required by BepInEx for a preloader patcher. Never called, as there are no target assemblies.</summary>
        public static void Patch(AssemblyDefinition _) { }

        internal static readonly ManualLogSource Log = Logger.CreateLogSource("LazyMoons");

        const string ListFileName = "scenebundles.txt";
        const string SceneSuffix = ".unity"; // LLL's pattern for a scene path needs it

        // LLL's list splits on ';' and ','; a scene name with a folder in it isn't one this can describe
        static readonly char[] UnsafeInSceneName = { ';', ',', '/', '\\' };

        /// <summary>Called by BepInEx before any plugin loads. Updates LLL's list; on any error the list is left as it was.</summary>
        public static void Initialize()
        {
            try { Run(); }
            catch (Exception e) { Log.LogWarning("Left LLL's list alone: " + e); }
        }

        static void Run()
        {
            var clock = Stopwatch.StartNew();
            string list = Path.Combine(Paths.CachePath, ListFileName);
            if (!SceneBundleList.TryRead(list, out var known)) return; // file name -> the line's 4 parts

            int added = 0, unreadable = 0;
            // LLL matches by file name alone, so a name used by two files can't be described safely
            foreach (var same in Directory.GetFiles(Paths.PluginPath, "*.lethalbundle", SearchOption.AllDirectories).GroupBy(Path.GetFileName))
            {
                if (same.Count() > 1) { Log.LogWarning($"{same.Key} is there more than once. Leaving it to LLL."); continue; }
                string path = same.First(), file = same.Key;
                string ticks = File.GetLastWriteTime(path).Ticks.ToString(CultureInfo.InvariantCulture); // what LLL compares
                if (known.TryGetValue(file, out var old) && old[2] == ticks) continue;

                List<string> scenes;
                try { scenes = BundleHeader.Scenes(path); }
                catch (Exception e) { unreadable++; Log.LogDebug($"{file}: {e.Message}. Leaving it to LLL."); continue; }
                if (scenes.Count == 0 || file.Contains(';') || scenes.Any(s => s.IndexOfAny(UnsafeInSceneName) >= 0)) continue;

                // The header has no bundle name or scene folder. LLL takes only the scene's name from the path. The bundle
                // name is usually the file name; an updated moon keeps the name LLL found before.
                known[file] = new[] { file, old != null ? old[1] : file, ticks, string.Join(",", scenes.Select(s => s + SceneSuffix)) };
                added++;
            }

            if (added > 0)
            {
                Directory.CreateDirectory(Paths.CachePath);
                SceneBundleList.Write(list, known.Values);
            }
            Log.LogInfo($"Added {added} new or updated moon files to LLL's list without loading them ({unreadable} left to LLL, {clock.ElapsedMilliseconds} ms).");
        }
    }
}
