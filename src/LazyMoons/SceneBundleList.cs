using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace LazyMoons
{
    /// <summary>LLL's own list of moon files and the scenes in each (BepInEx/cache/scenebundles.txt). The first line is
    /// the format; each line after it is <c>file;bundle name;last-write ticks (local time);scene paths, comma-separated</c>.</summary>
    static class SceneBundleList
    {
        public const string Version = "2"; // the list format this was written for (LLL 1.7.13)

        /// <summary>Reads the list into file name -> the line's 4 parts (empty if there's no list yet). False if the list
        /// is in a format this doesn't know: then it must be left alone.</summary>
        public static bool TryRead(string list, out Dictionary<string, string[]> known)
        {
            known = new Dictionary<string, string[]>(StringComparer.Ordinal);
            if (!File.Exists(list)) return true;
            var lines = File.ReadAllLines(list);
            if (lines.Length > 0 && lines[0].Trim() != Version)
            {
                Patcher.Log.LogWarning($"LLL's list is format '{lines[0]}', not {Version}. Leaving it alone.");
                return false;
            }
            foreach (var line in lines.Skip(1))
            {
                var p = line.Split(';');
                if (p.Length == 4 && !known.ContainsKey(p[0])) known[p[0]] = p;
            }
            return true;
        }

        /// <summary>Replaces the list in one step, through a temporary file.</summary>
        public static void Write(string list, IEnumerable<string[]> entries)
        {
            string temp = list + ".lazymoons";
            File.WriteAllLines(temp, new[] { Version }.Concat(entries.Select(p => string.Join(";", p))), Encoding.UTF8);
            if (File.Exists(list)) File.Replace(temp, list, null); else File.Move(temp, list);
        }
    }
}
