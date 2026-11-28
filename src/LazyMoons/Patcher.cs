using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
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
        const string ManifestVersion = "2"; // the list format this was written for (LLL 1.7.13)

        public static IEnumerable<string> TargetDLLs { get; } = new string[0]; // changes no game code
        public static void Patch(AssemblyDefinition _) { }

        static readonly ManualLogSource Log = Logger.CreateLogSource("LazyMoons");

        public static void Initialize()
        {
            try { Run(); }
            catch (Exception e) { Log.LogWarning("Left LLL's list alone: " + e); }
        }

        static void Run()
        {
            var clock = Stopwatch.StartNew();
            string list = Path.Combine(Paths.CachePath, "scenebundles.txt");
            var known = new Dictionary<string, string[]>(StringComparer.Ordinal); // file name -> the line's 4 parts
            if (File.Exists(list))
            {
                var lines = File.ReadAllLines(list);
                if (lines.Length > 0 && lines[0].Trim() != ManifestVersion)
                {
                    Log.LogWarning($"LLL's list is format '{lines[0]}', not {ManifestVersion}. Leaving it alone.");
                    return;
                }
                foreach (var line in lines.Skip(1))
                {
                    var p = line.Split(';');
                    if (p.Length == 4 && !known.ContainsKey(p[0])) known[p[0]] = p;
                }
            }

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
                if (scenes.Count == 0 || file.Contains(';') || scenes.Any(s => s.IndexOfAny(new[] { ';', ',', '/', '\\' }) >= 0)) continue;

                // The header has no bundle name or scene folder. LLL takes only the scene's name from the path. The bundle
                // name is usually the file name; an updated moon keeps the name LLL found before.
                known[file] = new[] { file, old != null ? old[1] : file, ticks, string.Join(",", scenes.Select(s => s + ".unity")) };
                added++;
            }

            if (added > 0)
            {
                Directory.CreateDirectory(Paths.CachePath);
                string temp = list + ".lazymoons";
                File.WriteAllLines(temp, new[] { ManifestVersion }.Concat(known.Values.Select(p => string.Join(";", p))), Encoding.UTF8);
                if (File.Exists(list)) File.Replace(temp, list, null); else File.Move(temp, list);
            }
            Log.LogInfo($"Added {added} new or updated moon files to LLL's list without loading them ({unreadable} left to LLL, {clock.ElapsedMilliseconds} ms).");
        }
    }
}
