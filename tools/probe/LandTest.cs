using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace MoonMemProbe
{
    public partial class Probe
    {
        /// <summary>--moonland: hosts a LAN game on a throwaway save (deleted before and after), then routes to two custom
        /// moons LLL skipped at launch, landing on and leaving each, and finally routes to a vanilla moon. After each step
        /// it checks which scene bundles are in memory. The local player can't die.</summary>
        internal partial class Driver
        {
            const string SaveName = "MoonMemTest";
            static readonly string[] Visit = { "BozorosScene", "Xenos" };

            static bool LandMode => Environment.GetCommandLineArgs().Contains("--moonland");

            internal static void DeleteTestSave()
            {
                foreach (var name in new[] { SaveName, SaveName + ".moddata" })
                    try { var f = Path.Combine(Application.persistentDataPath, name); if (File.Exists(f)) File.Delete(f); } catch { }
            }

            static bool Loaded(string scene) => AssetBundle.GetAllLoadedAssetBundles().Any(b => b != null && b.isStreamedSceneAssetBundle
                && b.GetAllScenePaths().Any(p => Path.GetFileNameWithoutExtension(p) == scene));

            static bool LLLReady()
            {
                var t = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "LethalLevelLoader")?.GetType("LethalLevelLoader.NetworkBundleManager");
                return t?.GetProperty("AllowedToLoadLevel", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static)?.GetValue(null) as bool? ?? false;
            }

            void Result(bool pass, string what) => Mark((pass ? "PASS " : "FAIL ") + what);

            IEnumerator LandRun()
            {
                phase = "hosting";
                DeleteTestSave();
                var gnm = GameNetworkManager.Instance;
                gnm.currentSaveFileName = SaveName;
                gnm.lobbyHostSettings = new HostSettings("Moon memory test", false);
                gnm.StartHost();
                for (float t = 0; t < 90; t += 0.5f)
                {
                    var s = StartOfRound.Instance;
                    if (s != null && s.localPlayerController != null && s.inShipPhase && TimeOfDay.Instance != null) break;
                    yield return new WaitForSecondsRealtime(0.5f);
                }
                var sor = StartOfRound.Instance;
                if (sor == null || sor.localPlayerController == null) { Result(false, "never got into the ship"); Finish("INCOMPLETE"); yield break; }
                yield return new WaitForSecondsRealtime(15f);
                sor.allowLocalPlayerDeath = false;
                Mark("in the ship, " + sor.levels.Length + " moons");

                string last = null;
                foreach (var scene in Visit)
                {
                    phase = "visiting " + scene;
                    int id = Array.FindIndex(sor.levels, l => l != null && l.sceneName == scene);
                    if (id < 0) { Result(false, scene + " is not in the moon list"); continue; }
                    Result(!Loaded(scene), scene + " not loaded before the visit");
                    yield return Route(id);
                    float began = Time.realtimeSinceStartup;
                    while (!(Loaded(scene) && LLLReady()) && Time.realtimeSinceStartup - began < 90f) yield return new WaitForSecondsRealtime(0.25f);
                    Result(Loaded(scene) && LLLReady(), $"{scene} loaded after routing ({Time.realtimeSinceStartup - began:0.0} s more)");
                    if (last != null) Result(!Loaded(last), last + " unloaded after routing on");
                    if (!Loaded(scene)) continue;

                    yield return new WaitForSecondsRealtime(3f);
                    sor.StartGameServerRpc();
                    for (float t = 0; t < 120 && !(sor.shipHasLanded && RoundManager.Instance.dungeonCompletedGenerating); t += 1f) yield return new WaitForSecondsRealtime(1f);
                    bool landed = sor.shipHasLanded && RoundManager.Instance.dungeonCompletedGenerating;
                    bool right = UnityEngine.SceneManagement.SceneManager.GetSceneByName(scene).isLoaded;
                    Result(landed && right, $"landed on {sor.currentLevel.PlanetName} (facility {RoundManager.Instance.dungeonCompletedGenerating}, right scene {right})");
                    yield return new WaitForSecondsRealtime(10f);
                    Mark("on " + scene);
                    sor.EndGameServerRpc((int)sor.localPlayerController.playerClientId);
                    for (float t = 0; t < 90 && !sor.inShipPhase; t += 1f) yield return new WaitForSecondsRealtime(1f);
                    Result(sor.inShipPhase, "took off from " + scene);
                    yield return new WaitForSecondsRealtime(12f);
                    Mark("in orbit; " + scene + (Loaded(scene) ? " still loaded" : " unloaded"));
                    if (!sor.inShipPhase) { Finish("INCOMPLETE"); yield break; }
                    last = scene;
                }

                phase = "routing to a vanilla moon";
                yield return Route(Array.FindIndex(sor.levels, l => l != null && l.sceneName == "Level1Experimentation"));
                yield return new WaitForSecondsRealtime(10f);
                foreach (var scene in Visit) Result(!Loaded(scene), scene + " unloaded after routing to Experimentation");
                Finish("DONE");
            }

            static IEnumerator Route(int id)
            {
                var sor = StartOfRound.Instance;
                var term = FindObjectOfType<Terminal>();
                sor.ChangeLevelServerRpc(id, term != null ? term.groupCredits : 0);
                yield return new WaitForSecondsRealtime(2f);
                for (float t = 0; t < 30 && sor.travellingToNewLevel; t += 0.5f) yield return new WaitForSecondsRealtime(0.5f);
            }
        }
    }
}
