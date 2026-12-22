using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Elsewhere
{
    /// <summary>
    /// A scripted play-test of a realm trip, for a real build that nobody can sit at:
    ///   Elsewhere.app/Contents/MacOS/Elsewhere -elsewhereRealmTrip -tripOut ~/Desktop/trip [-tripRealm garden]
    ///       -screen-width 1280 -screen-height 720 -screen-fullscreen 0
    /// It stands the warlock at the great hall's gateway, presses E to wake it and E again to step
    /// through to the realm, looks and walks about there, walks into the realm's way home, then checks
    /// Haven Isle's fog, light, sky, camera and theme switching are as they were before the trip.
    /// It saves screenshots and report.txt (PASS / FAIL per step, every error logged), then quits.
    /// Does nothing in normal play.
    /// </summary>
    public class RealmTripAutopilot : MonoBehaviour
    {
        public static bool Running { get; private set; }
        static Vector2 move; static bool interact;

        string outDir, realmId = "garden";
        int shots, errors, fails;
        readonly StringBuilder report = new StringBuilder();
        readonly StringBuilder errorLog = new StringBuilder();

        /// <summary>The build opens on the Wander title screen; the trip goes straight to Haven Isle, as its card does.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void SkipTitle()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-elsewhereRealmTrip") < 0) return;
            if (SceneManager.GetActiveScene().name != Wander.IslandScene) Wander.GoHavenIsle();
        }

        public static void MaybeStart(GameObject host)
        {
            var args = System.Environment.GetCommandLineArgs();
            if (System.Array.IndexOf(args, "-elsewhereRealmTrip") < 0) return;
            var t = host.AddComponent<RealmTripAutopilot>();
            int o = System.Array.IndexOf(args, "-tripOut");
            t.outDir = o >= 0 && o + 1 < args.Length ? args[o + 1] : Path.Combine(Application.persistentDataPath, "realm-trip");
            int r = System.Array.IndexOf(args, "-tripRealm");
            if (r >= 0 && r + 1 < args.Length) t.realmId = args[r + 1];
            Directory.CreateDirectory(t.outDir);
            Running = true;
            Application.runInBackground = true;
        }

        /// <summary>Called at the end of WarlockInput.Poll: replaces the devices while the trip runs.</summary>
        public static void Apply()
        {
            if (!Running) return;
            WarlockInput.Move = move;
            WarlockInput.Run = false;
            WarlockInput.Look = Vector2.zero;
            WarlockInput.Interact = interact;
            interact = false;
        }

        void OnEnable() { Application.logMessageReceived += OnLog; }
        void OnDisable() { Application.logMessageReceived -= OnLog; }

        void OnLog(string msg, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            errors++;
            errorLog.Append(type).Append(": ").Append(msg).Append('\n');
            if (type == LogType.Exception) errorLog.Append(stack).Append('\n');
        }

        void Start() { StartCoroutine(Trip()); }

        void Line(string s) { report.Append(s).Append('\n'); Debug.Log("Elsewhere realm trip: " + s); }
        void Check(string what, bool ok, string detail = "")
        {
            if (!ok) fails++;
            Line((ok ? "PASS  " : "FAIL  ") + what + (detail.Length > 0 ? "  (" + detail + ")" : ""));
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            string file = (++shots).ToString("00") + "-" + name + ".png";
            ScreenCapture.CaptureScreenshot(Path.Combine(outDir, file));
            Line("      screenshot " + file);
            yield return null;
        }

        static IEnumerator Press() { interact = true; yield return null; yield return null; }

        static void Yaw(float y, float pitch = 12f)
        {
            var w = WarlockController.Current;
            if (w && w.cam) { w.cam.yaw = y; w.cam.pitch = pitch; }
        }

        static string Air()
        {
            var c = Look.Cam;
            return "fog " + RenderSettings.fog + " " + RenderSettings.fogColor + " density " + RenderSettings.fogDensity.ToString("0.0000")
                 + ", ambient " + RenderSettings.ambientMode + " " + RenderSettings.ambientLight
                 + ", skybox " + (RenderSettings.skybox ? RenderSettings.skybox.name : "none")
                 + ", sun " + (Look.Sun ? (Look.Sun.enabled ? "on " : "OFF ") + Look.Sun.intensity.ToString("0.00") : "MISSING")
                 + ", camera " + (c ? c.name + " " + c.clearFlags + " " + c.backgroundColor : "MISSING")
                 + ", Camera.main " + (Camera.main ? Camera.main.name : "none");
        }

        IEnumerator Trip()
        {
            Line("Realm trip test, " + System.DateTime.Now + ", realm '" + realmId + "', Unity " + Application.unityVersion);
            yield return new WaitForSeconds(2f);
            var w = WarlockController.Current;
            Check("warlock exists", w != null);
            if (!w) { Finish(); yield break; }

            int entry = RealmGate.All.FindIndex(e => e.Id == realmId);
            Check("realm '" + realmId + "' is first in the gateway list", entry == 0, "index " + entry);
            if (entry != 0) { Finish(); yield break; }
            if (entry < 0) { Finish(); yield break; }
            var realm = RealmGate.All[entry];
            Check("realm scene '" + realm.Scene + "' is in the build", Application.CanStreamedLevelBeLoaded(realm.Scene));

            // Before: Haven Isle as it should look afterwards.
            var theme = Mats.Current;
            string before = Air();
            Line("Haven Isle before: theme " + theme + "; " + before);
            int scenesBefore = SceneManager.sceneCount;

            // Stand in front of the arch on the west dais, facing it.
            float F = HavenIsle.CastleFloor;
            w.Teleport(Build.U(-11.2f, F + 0.15f, -127f));
            Yaw(-90f, 8f);
            yield return new WaitForSeconds(1.5f);
            yield return Shot("great-hall-gateway");
            Check("prompt shows at the gateway", PlaceHud.Prompt.Contains("gateway"), "prompt: '" + PlaceHud.Prompt + "'");

            // E wakes it and E steps through. The picker opens on the first realm, so only the first can be tested.
            yield return Press();
            yield return new WaitForSeconds(0.6f);
            yield return Shot("gateway-picker");
            Check("picker offers " + realm.Title, PlaceHud.Prompt.Contains(realm.Title), "prompt: '" + PlaceHud.Prompt + "'");
            float t0 = Time.realtimeSinceStartup;
            yield return Press();
            float waited = 0f;
            while (!RealmGate.InRealm && waited < 30f) { waited += Time.unscaledDeltaTime; yield return null; }
            Check("stepped through to " + realm.Title, RealmGate.InRealm && RealmGate.RealmTitle == realm.Title,
                  "load took " + (Time.realtimeSinceStartup - t0).ToString("0.0") + " s");
            if (!RealmGate.InRealm) { yield return Shot("did-not-arrive"); Finish(); yield break; }

            yield return new WaitForSeconds(2.5f);
            var arrived = w.transform.position;
            Line("In the realm: active scene '" + SceneManager.GetActiveScene().name + "', warlock at " + arrived + "; " + Air());
            Check("active scene is the realm", SceneManager.GetActiveScene().name == realm.Scene);
            Check("one camera renders (no second camera from the realm)", Camera.allCamerasCount == 1, Camera.allCamerasCount + " cameras");
            yield return Shot("realm-arrival");

            // Look about.
            float yaw0 = w.cam ? w.cam.yaw : 0f;
            for (int k = 1; k <= 3; k++)
            {
                Yaw(yaw0 + 90f * k, 10f);
                yield return new WaitForSeconds(1.2f);
                yield return Shot("realm-look-" + (90 * k));
            }
            Yaw(yaw0, 12f);
            yield return new WaitForSeconds(0.8f);

            // Walk forward for a few seconds and see that the ground holds him.
            move = Vector2.up;
            yield return new WaitForSeconds(4f);
            move = Vector2.zero;
            yield return new WaitForSeconds(1f);
            var walked = w.transform.position;
            Check("walked in the realm", (walked - arrived).magnitude > 2f, "moved " + (walked - arrived).magnitude.ToString("0.0") + " m");
            Check("did not fall through the ground", walked.y > arrived.y - 6f, "height " + arrived.y.ToString("0.0") + " -> " + walked.y.ToString("0.0"));
            yield return Shot("realm-walk");

            // Find the way home and walk into it.
            Transform back = null;
            var rs = SceneManager.GetSceneByName(realm.Scene);
            if (rs.IsValid())
                foreach (var go in rs.GetRootGameObjects())
                    foreach (var tr in go.GetComponentsInChildren<Transform>(true))
                        if (tr.name == "RealmReturn") { back = tr; break; }
            Check("realm has a RealmReturn marker", back != null);
            if (back)
            {
                Vector3 toArrive = arrived - back.position; toArrive.y = 0f;
                Vector3 start = back.position + (toArrive.sqrMagnitude > 0.01f ? toArrive.normalized : Vector3.back) * 5f;
                w.Teleport(start + Vector3.up * 0.5f);
                Vector3 d = back.position - start; d.y = 0f;
                Yaw(Quaternion.LookRotation(d).eulerAngles.y, 8f);
                yield return new WaitForSeconds(1.5f);
                yield return Shot("realm-return-arch");
                move = Vector2.up;
                float walk = 0f;
                while (RealmGate.InRealm && walk < 8f) { walk += Time.deltaTime; yield return null; }
                move = Vector2.zero;
                Check("walking into the return arch goes home", !RealmGate.InRealm, RealmGate.InRealm ? "still in the realm after 8 s; nearest " + (w.transform.position - back.position).magnitude.ToString("0.0") + " m" : "took " + walk.ToString("0.0") + " s");
                if (RealmGate.InRealm)
                {
                    w.Teleport(back.position + Vector3.up * 0.3f);
                    float t2 = 0f;
                    while (RealmGate.InRealm && t2 < 3f) { t2 += Time.deltaTime; yield return null; }
                    Check("standing on the RealmReturn marker goes home", !RealmGate.InRealm);
                }
            }
            if (RealmGate.InRealm) { yield return Shot("stuck-in-realm"); Finish(); yield break; }

            // Home again: everything as it was?
            yield return new WaitForSeconds(2.5f);
            Check("back in the great hall", w.transform.position.y > F - 1f && Mathf.Abs(w.transform.position.x + 11.2f) < 3f, "at " + w.transform.position);
            Check("realm scene unloaded", SceneManager.sceneCount == scenesBefore, SceneManager.sceneCount + " scenes, " + scenesBefore + " before");
            string after = Air();
            Line("Haven Isle after: theme " + Mats.Current + "; " + after);
            Check("Haven Isle's fog, light, sky and camera are as before", after == before);
            yield return Shot("home-after");

            // The T key's theme switching still works (it broke before the hookup fixes).
            Look.Next();
            yield return new WaitForSeconds(1f);
            Check("theme switch after the trip", Look.Sun != null && Look.Cam != null && Mats.Current != theme, "now " + Mats.Current);
            Yaw(180f, 14f);
            yield return Shot("home-theme-" + Mats.Current);
            while (Mats.Current != theme) Look.Next();
            yield return new WaitForSeconds(0.5f);
            Check("theme cycles back to " + theme + " with the same air", Air() == before);
            Finish();
        }

        void Finish()
        {
            Running = false;
            Check("no errors or exceptions logged during the trip", errors == 0, errors + " logged");
            if (errorLog.Length > 0) Line("Errors:\n" + errorLog);
            Line(fails == 0 ? "RESULT: PASS" : "RESULT: FAIL (" + fails + " checks failed)");
            File.WriteAllText(Path.Combine(outDir, "report.txt"), report.ToString());
            StartCoroutine(Quit());
        }

        IEnumerator Quit() { yield return new WaitForSeconds(0.5f); Application.Quit(); }
    }
}
