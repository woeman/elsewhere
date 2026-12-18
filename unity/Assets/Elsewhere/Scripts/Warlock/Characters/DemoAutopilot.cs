using System.Collections;
using System.IO;
using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// A scripted tour for recording a video of the warlocks in a real build: run the game with
    ///   Elsewhere.app/Contents/MacOS/Elsewhere -elsewhereDemo -demoOut ~/Desktop/frames -screen-width 1280 -screen-height 720 -screen-fullscreen 0
    /// and it plays itself (The Commuter idles, walks, sprints through the hens, quintuple-jumps and
    /// glides, casts Earl Grey Catastrophe at the loose things; then The Committee runs, casts Motion
    /// Carried; both fly, switch mid-air, and finish at the practice range), saving every frame at
    /// 30 fps as PNGs, then quits. ffmpeg turns the frames into an MP4. Does nothing in normal play.
    /// </summary>
    public class DemoAutopilot : MonoBehaviour
    {
        public static bool Running { get; private set; }
        /// <summary>While the demo casts, where the spell should go (a scripted camera can't line a crosshair up).</summary>
        public static Vector3? AimAt;
        static Vector2 move; static bool run, jumpHeld, jumpTap, fire, sig, swap, fly;
        static float lookYaw = float.NaN, lookPitch = float.NaN;

        string outDir;
        int frame;

        public static void MaybeStart(GameObject host)
        {
            var args = System.Environment.GetCommandLineArgs();
            int at = System.Array.IndexOf(args, "-elsewhereDemo");
            if (at < 0) return;
            var d = host.AddComponent<DemoAutopilot>();
            int o = System.Array.IndexOf(args, "-demoOut");
            d.outDir = o >= 0 && o + 1 < args.Length ? args[o + 1] : Path.Combine(Application.persistentDataPath, "demo-frames");
            Directory.CreateDirectory(d.outDir);
            Running = true;
            Time.captureFramerate = 30;
            Application.runInBackground = true;   // keep recording when the window isn't in front
        }

        /// <summary>Called at the end of WarlockInput.Poll: replaces the devices while the tour runs.</summary>
        public static void Apply()
        {
            if (!Running) return;
            WarlockInput.Move = move; WarlockInput.Run = run;
            WarlockInput.JumpHeld = jumpHeld || jumpTap; WarlockInput.JumpPressed = jumpTap;
            WarlockInput.Fire = fire; WarlockInput.Signature = sig; WarlockInput.NextCharacter = swap; WarlockInput.FlyToggle = fly;
            WarlockInput.Look = Vector2.zero;
            jumpTap = fire = sig = swap = fly = false;
        }

        void Start() { StartCoroutine(Tour()); }

        /// <summary>Diagnostic: lists what is drawn close to the lens, so a stray shape in a frame can be named.</summary>
        void LogNearCamera()
        {
            var cam = Camera.main;
            if (!cam) return;
            var sb = new System.Text.StringBuilder("Elsewhere demo: near the camera at frame " + frame + " (cam " + cam.transform.position + "):\n");
            foreach (var r in Resources.FindObjectsOfTypeAll<Renderer>())
            {
                if (!r.enabled || !r.gameObject.scene.IsValid() || !r.gameObject.activeInHierarchy || !r.isVisible) continue;
                float d = Mathf.Sqrt(r.bounds.SqrDistance(cam.transform.position));
                bool cyan = false;
                foreach (var m in r.sharedMaterials)
                {
                    if (!m) continue;
                    Color e = m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.black;
                    Color b = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.HasProperty("_Color") ? m.GetColor("_Color") : Color.black;
                    if ((e.g > 0.5f && e.b > 0.5f && e.r < e.g * 0.75f) || (b.g > 0.7f && b.b > 0.7f && b.r < b.g * 0.7f)) cyan = true;
                }
                if (d > 4f && !(cyan && d < 30f)) continue;
                string path = r.name;
                for (var p = r.transform.parent; p && path.Length < 160; p = p.parent) path = p.name + "/" + path;
                sb.Append("  ").Append(d.ToString("0.00")).Append(" m  ").Append(path).Append("  [")
                  .Append(r.sharedMaterial ? r.sharedMaterial.name : "-").Append("] size ").Append(r.bounds.size).Append(cyan ? " CYAN at " + r.bounds.center : "").Append('\n');
            }
            Debug.Log(sb.ToString());
        }

        void LateUpdate()
        {
            var w = WarlockController.Current;
            if (w && w.cam)
            {
                if (!float.IsNaN(lookYaw)) w.cam.yaw = Mathf.LerpAngle(w.cam.yaw, lookYaw, 1f - Mathf.Exp(-Time.deltaTime * 4f));
                if (!float.IsNaN(lookPitch)) w.cam.pitch = Mathf.Lerp(w.cam.pitch, lookPitch, 1f - Mathf.Exp(-Time.deltaTime * 4f));
            }
            if (Running && (frame == 45 || frame == 75)) LogNearCamera();
            if (Running && Time.frameCount > 3) ScreenCapture.CaptureScreenshot(Path.Combine(outDir, "f" + (frame++).ToString("00000") + ".png"));
        }

        static Vector3 U(float x, float z) => Build.U(x, HavenIsle.Height(x, z), z);

        static void Face(Vector3 target, float pitch = 10f)
        {
            var w = WarlockController.Current;
            Vector3 d = target - w.transform.position; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) lookYaw = Quaternion.LookRotation(d).eulerAngles.y;
            lookPitch = pitch;
        }

        /// <summary>Camera pitch that aims the view (and so the spells) at a point.</summary>
        static float PitchTo(Vector3 target)
        {
            var w = WarlockController.Current;
            Vector3 from = w.transform.position + Vector3.up * 1.6f;
            Vector3 d = target - from;
            return Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg + 6f, 16f, 40f);
        }

        static IEnumerator Hold(float seconds, Vector2 m, bool sprint)
        {
            move = m; run = sprint;
            yield return new WaitForSeconds(seconds);
            move = Vector2.zero; run = false;
        }

        IEnumerator Cast(Vector3 target, float minPitch = 0f)
        {
            Face(target, Mathf.Max(minPitch, PitchTo(target)));
            AimAt = target;
            yield return new WaitForSeconds(0.45f);
            sig = true;
            yield return new WaitForSeconds(1.4f);   // the release comes about a second after the press
            AimAt = null;
        }

        IEnumerator Tour()
        {
            yield return new WaitForSeconds(0.5f);
            var w = WarlockController.Current;
            if (!w) { Finish(); yield break; }
            Look.Set(Theme.SunnyFarm);
            if (w.Appearance && w.Appearance.Index != 0) swap = true;   // start as The Commuter
            yield return new WaitForSeconds(0.6f);

            // The Commuter, standing reading the paper, the camera drifting round him.
            Face(w.transform.position + Quaternion.Euler(0f, 200f, 0f) * Vector3.forward, 8f);
            yield return new WaitForSeconds(1.2f);
            Face(w.transform.position + Quaternion.Euler(0f, 120f, 0f) * Vector3.forward, 8f);
            yield return new WaitForSeconds(1.6f);

            // Walk, then sprint through the hens, hopping as he goes.
            var hens = U(-5f, 14f);
            Face(hens, 10f);
            yield return Hold(1.8f, Vector2.up * 0.45f, false);
            yield return Hold(1.2f, Vector2.up, false);
            move = Vector2.up; run = true;
            yield return new WaitForSeconds(1.3f);
            jumpTap = true;
            yield return new WaitForSeconds(1.2f);
            Face(U(-14f, 24f), 8f);
            yield return new WaitForSeconds(1.0f);

            // Quintuple jump into a glide.
            for (int i = 0; i < 5; i++) { jumpTap = true; yield return new WaitForSeconds(0.32f); }
            jumpHeld = true;
            yield return new WaitForSeconds(2.2f);
            jumpHeld = false; move = Vector2.zero; run = false;
            yield return new WaitForSeconds(1.2f);

            // Earl Grey Catastrophe at the loose things in the lane.
            yield return Cast(U(-15f, 12f) + Vector3.up * 0.5f);
            yield return new WaitForSeconds(2.0f);
            yield return Cast(U(-6f, 9f) + Vector3.up * 0.5f);
            yield return new WaitForSeconds(1.8f);

            // Switch to The Committee mid-stride.
            Face(U(-2f, 28f), 9f);
            move = Vector2.up; run = false;
            yield return new WaitForSeconds(0.8f);
            swap = true;
            yield return new WaitForSeconds(1.5f);
            run = true;
            yield return new WaitForSeconds(2.2f);
            move = Vector2.zero; run = false;
            yield return new WaitForSeconds(0.6f);

            // Motion Carried into the yard, then near the cows.
            yield return Cast(U(1f, 16f) + Vector3.up * 0.5f, 32f);   // high, to see over the grass bank
            yield return new WaitForSeconds(2.4f);
            yield return Cast(U(-3.5f, 33f), 32f);
            yield return new WaitForSeconds(2.4f);

            // Wings out: up, away towards the castle, switch back to The Commuter in the air.
            fly = true;
            jumpHeld = true;
            yield return new WaitForSeconds(1.6f);
            jumpHeld = false;
            Face(U(-3f, -100f), 6f);
            move = Vector2.up; run = true;
            jumpHeld = true;   // keep climbing: the castle gatehouse is on this heading
            yield return new WaitForSeconds(2.2f);
            swap = true;
            yield return new WaitForSeconds(0.9f);
            jumpHeld = false;
            {   // at the ground well ahead of him, along the way he is flying
                var me = WarlockController.Current.transform;
                Vector3 ahead = me.position + Vector3.ProjectOnPlane(me.forward, Vector3.up).normalized * 45f;
                yield return Cast(new Vector3(ahead.x, HavenIsle.HeightUnity(ahead.x, ahead.z), ahead.z));
            }
            yield return new WaitForSeconds(1.4f);
            move = Vector2.zero; run = false;
            fly = true;   // fold the wings: drop, then glide down
            yield return new WaitForSeconds(0.7f);
            jumpHeld = true;
            yield return new WaitForSeconds(1.8f);
            jumpHeld = false;
            yield return new WaitForSeconds(1.0f);

            // The practice range: both spells at the dummies and targets, and a fireball.
            w.Teleport(Build.U(64f, HavenIsle.Height(64f, 46f) + 0.3f, 46f));
            Face(Build.U(75f, HavenIsle.Height(75f, 46f) + 1f, 46f), 4f);
            yield return new WaitForSeconds(1.2f);
            yield return Cast(Build.U(70.5f, HavenIsle.Height(70.5f, 51f) + 1f, 51f));
            yield return new WaitForSeconds(2.0f);
            swap = true;
            yield return new WaitForSeconds(1.3f);
            yield return Cast(Build.U(75f, HavenIsle.Height(75f, 46f) + 1f, 46f));
            yield return new WaitForSeconds(2.4f);
            Face(Build.U(69f, HavenIsle.Height(69f, 39.5f) + 1f, 39.5f), 3f);
            yield return new WaitForSeconds(0.5f);
            fire = true;
            yield return new WaitForSeconds(1.5f);
            Finish();
        }

        void Finish()
        {
            Running = false;
            Debug.Log("Elsewhere demo: " + frame + " frames in " + outDir);
            Application.Quit();
        }
    }
}
