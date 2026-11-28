using System;
using System.Collections;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using BepInEx;
using UnityEngine;

namespace MoonMemProbe
{
    /// <summary>Measures how much memory the game uses while it launches, then closes the game. Test profile only, and
    /// only with --moonmem on the command line. Never ship this.
    /// Writes BepInEx/moonmem.csv (four samples a second, from its own thread so loading hitches don't hide anything) and
    /// BepInEx/moonmem.txt (the summary). "Commit" is the memory Windows has promised the game, and running out of it is
    /// what crashes it. The peak comes from Windows itself, so short spikes count too.
    /// Safety: if the PC runs low, it asks the game to quit; if that isn't quick enough, it ends its own process.</summary>
    [BepInPlugin("moonmem.probe", "Moon memory probe", "1.0.0")]
    public partial class Probe : BaseUnityPlugin
    {
        const double QuitBelowMB = 2500, KillBelowMB = 1200;
        static readonly float GiveUpAfter = Environment.GetCommandLineArgs().Contains("--moonland") ? 840f : 420f;

        static readonly Stopwatch clock = Stopwatch.StartNew();
        static volatile string phase = "starting";
        static volatile bool lowMemory, stop;
        static volatile int bundles, sceneBundles, maxSceneBundles;
        static double peakWorkingSetSeen, lowestFree = double.MaxValue;
        static StreamWriter csv;

        void Awake()
        {
            if (!Environment.GetCommandLineArgs().Contains("--moonmem")) return;
            csv = new StreamWriter(Path.Combine(Paths.BepInExRootPath, "moonmem.csv"), false) { AutoFlush = true };
            csv.WriteLine("seconds,phase,commit_mb,working_set_mb,peak_commit_mb,pc_free_commit_mb,bundles,scene_bundles");
            File.WriteAllText(Summary, "RUNNING\n");
            new Thread(Sample) { IsBackground = true, Priority = System.Threading.ThreadPriority.AboveNormal }.Start();
            var go = new GameObject("MoonMemProbe") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<Driver>();
            Logger.LogInfo("measuring");
        }

        static string Summary => Path.Combine(Paths.BepInExRootPath, "moonmem.txt");
        static string F(double v) => v.ToString("0", CultureInfo.InvariantCulture);

        static void Sample()
        {
            while (!stop)
            {
                var m = Mem(); double free = FreeCommit();
                peakWorkingSetSeen = Math.Max(peakWorkingSetSeen, m.ws);
                lowestFree = Math.Min(lowestFree, free);
                try { csv.WriteLine(string.Join(",", clock.Elapsed.TotalSeconds.ToString("0.00", CultureInfo.InvariantCulture), phase, F(m.commit), F(m.ws), F(m.peak), F(free), bundles, sceneBundles)); } catch { }
                if (free < QuitBelowMB) lowMemory = true;
                if (free < KillBelowMB)
                {
                    try { File.WriteAllText(Summary, $"STOPPED: the PC was down to {F(free)} MB of free commit during '{phase}'. Game commit {F(m.commit)} MB, peak {F(m.peak)} MB\n"); } catch { }
                    Process.GetCurrentProcess().Kill(); // this game only: it's our own process
                }
                Thread.Sleep(250);
            }
        }

        internal partial class Driver : MonoBehaviour
        {
            readonly System.Text.StringBuilder notes = new System.Text.StringBuilder();
            bool quitting;

            void Start() => StartCoroutine(Run());

            void Update()
            {
                var all = AssetBundle.GetAllLoadedAssetBundles().Where(b => b != null).ToList();
                bundles = all.Count;
                sceneBundles = all.Count(b => b.isStreamedSceneAssetBundle);
                if (sceneBundles > maxSceneBundles) maxSceneBundles = sceneBundles;
                if (lowMemory && !quitting) Finish($"STOPPED EARLY: the PC was low on memory during '{phase}'");
                else if (clock.Elapsed.TotalSeconds > GiveUpAfter && !quitting) Finish($"GAVE UP after {GiveUpAfter:0} s during '{phase}'");
            }

            void Mark(string what)
            {
                var m = Mem();
                notes.AppendLine($"{clock.Elapsed.TotalSeconds,6:0.0} s  {what,-34} commit {F(m.commit),6}  working set {F(m.ws),6}  peak so far {F(m.peak),6} MB  bundles {bundles} ({sceneBundles} with scenes)");
            }

            static string LLLStatus()
            {
                var t = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "LethalLevelLoader")?.GetType("LethalLevelLoader.LethalBundleManager");
                return t?.GetProperty("CurrentStatus", BindingFlags.Public | BindingFlags.Static)?.GetValue(null)?.ToString() ?? "absent";
            }

            IEnumerator Run()
            {
                phase = "before LLL loads";
                Mark("plugins loaded");
                while (LLLStatus() == "Inactive") yield return null;
                phase = "LLL loading bundles";
                Mark("LLL started loading");
                while (LLLStatus() == "Loading") yield return null;
                Mark("LLL finished (" + LLLStatus() + ")");
                phase = "after LLL finished";
                yield return new WaitForSecondsRealtime(20f); // its unloading and clean-up
                Mark("20 s later");

                phase = "main menu";
                PreInitSceneScript pre = null;
                for (float t = 0; t < 30 && pre == null; t += 0.5f) { pre = FindObjectOfType<PreInitSceneScript>(); yield return new WaitForSecondsRealtime(0.5f); }
                if (pre != null) pre.ChooseLaunchOption(false); // LAN: no lobby is made, this only opens the menu
                MenuManager menu = null;
                for (float t = 0; t < 60; t += 0.5f)
                {
                    menu = FindObjectOfType<MenuManager>();
                    if (menu != null && !menu.isInitScene) break;
                    menu = null;
                    yield return new WaitForSecondsRealtime(0.5f);
                }
                yield return new WaitForSecondsRealtime(15f);
                Mark(menu != null ? "main menu, settled" : "main menu NEVER LOADED");
                if (menu != null && LandMode) { yield return LandRun(); yield break; }
                Finish(menu != null ? "DONE" : "INCOMPLETE");
            }

            void Finish(string how)
            {
                if (quitting) return;
                quitting = true;
                Mark("end");
                var m = Mem();
                File.WriteAllText(Summary, $"{how}\npeak commit {F(m.peak)} MB | peak working set {F(m.peakWs)} MB | commit at end {F(m.commit)} MB | " +
                    $"most scene bundles at once {maxSceneBundles} | lowest free commit on the PC {F(lowestFree)} MB\n{notes}");
                stop = true;
                if (LandMode) { Application.quitting += DeleteTestSave; DeleteTestSave(); }
                Application.Quit();
            }
        }

        // ---------------- Windows' own numbers ----------------
        [StructLayout(LayoutKind.Sequential)]
        struct Counters
        {
            public uint cb, faults;
            public UIntPtr peakWs, ws, a, b, c, d, pagefile, peakPagefile, priv;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct Status { public uint len, load; public ulong totalPhys, availPhys, totalPage, availPage, totalVirt, availVirt, ext; }
        [DllImport("psapi.dll")] static extern bool GetProcessMemoryInfo(IntPtr h, out Counters c, uint size);
        [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
        [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref Status s);

        const double MB = 1048576.0;
        static (double commit, double ws, double peak, double peakWs) Mem()
        {
            uint size = (uint)Marshal.SizeOf(typeof(Counters));
            if (!GetProcessMemoryInfo(GetCurrentProcess(), out var c, size)) return (-1, -1, -1, -1);
            return (c.priv.ToUInt64() / MB, c.ws.ToUInt64() / MB, c.peakPagefile.ToUInt64() / MB, c.peakWs.ToUInt64() / MB);
        }
        static double FreeCommit()
        {
            var s = new Status { len = (uint)Marshal.SizeOf(typeof(Status)) };
            return GlobalMemoryStatusEx(ref s) ? s.availPage / MB : double.MaxValue;
        }
    }
}
