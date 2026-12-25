using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Elsewhere
{
    /// <summary>
    /// A scripted look at every world on the Wander menu in a real build. Run the game with
    ///   Elsewhere.app/Contents/MacOS/Elsewhere -elsewhereWorlds -worldsOut DIR
    /// and it goes into each world in turn, saves pictures of the opening view, of each group of creatures and of
    /// each keeper, logs the frame rate, the sounds playing and any errors, then quits. Nobody plays: it checks that
    /// worlds load and draw, not that they are fun. It uses a separate test journal. Does nothing in normal play.
    /// </summary>
    public class WorldTour : MonoBehaviour
    {
        static bool Asked => Array.IndexOf(Environment.GetCommandLineArgs(), "-elsewhereWorlds") >= 0;
        string dir;
        int errors;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Early() { if (Asked) Journal.UseTestCopy(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!Asked) return;
            var args = Environment.GetCommandLineArgs();
            int o = Array.IndexOf(args, "-worldsOut");
            var go = new GameObject("World tour");
            DontDestroyOnLoad(go);
            var t = go.AddComponent<WorldTour>();
            t.dir = o >= 0 && o + 1 < args.Length ? args[o + 1] : Path.Combine(Application.persistentDataPath, "world-tour");
            Directory.CreateDirectory(t.dir);
            Application.runInBackground = true;
        }

        void OnEnable() { Application.logMessageReceived += Count; }
        void OnDisable() { Application.logMessageReceived -= Count; }
        void Count(string message, string stack, LogType type) { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors++; }

        IEnumerator Start()
        {
            yield return new WaitForSecondsRealtime(3f);
            yield return Snap("0-title");
            foreach (var w in Wander.Worlds.ToArray())
            {
                errors = 0;
                float began = Time.realtimeSinceStartup;
                if (!Wander.Go(w)) { Debug.Log($"Elsewhere tour: {w.Id}: not in this build"); continue; }
                yield return null;
                yield return null;
                float loaded = Time.realtimeSinceStartup - began;
                yield return new WaitForSecondsRealtime(8f);
                yield return Snap(w.Id + "-1-start");
                int frames = 0; float worst = 0f, from = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - from < 8f) { frames++; worst = Mathf.Max(worst, Time.unscaledDeltaTime); yield return null; }
                float fps = frames / (Time.realtimeSinceStartup - from);
                yield return Snap(w.Id + "-2-later");
                var playing = FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Where(a => a.isPlaying && a.volume > 0.01f)
                    .Select(a => $"{(a.clip ? a.clip.name : a.name + " (made in code)")} at {a.volume:0.00}");
                Debug.Log($"Elsewhere tour: {w.Id}: loaded in {loaded:0.0} s, {fps:0} fps, worst frame {worst * 1000f:0} ms, {errors} errors, sounds: {string.Join("; ", playing)}");
                foreach (var l in FindObjectsByType<LivingWorlds>(FindObjectsSortMode.None))
                    foreach (var (name, at, size) in l.TourSpots())
                        yield return Visit(w.Id + "-3-" + name, at, size);
            }
            Debug.Log("Elsewhere tour: finished.");
            Application.Quit();
        }

        /// <summary>A second camera, so the world's own is left alone.</summary>
        IEnumerator Visit(string name, Func<Vector3> at, float size)
        {
            var main = Camera.main;
            var go = new GameObject("Tour camera");
            var cam = go.AddComponent<Camera>();
            if (main) { cam.CopyFrom(main); cam.targetTexture = null; cam.rect = new Rect(0f, 0f, 1f, 1f); }
            cam.depth = 90f; cam.fieldOfView = 45f;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime)
            {
                var p = at();
                Vector3 up = main ? main.transform.up : Vector3.up, away = main ? Vector3.ProjectOnPlane(main.transform.position - p, up) : Vector3.back;
                away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.back;
                cam.transform.position = p + away * size * 2.4f + up * size * 0.8f;
                cam.transform.rotation = Quaternion.LookRotation(p - cam.transform.position, up);
                yield return null;
            }
            yield return Snap(name);
            Debug.Log($"Elsewhere tour: {name} at {at()}");
            Destroy(go);
        }

        IEnumerator Snap(string name)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name.Replace(' ', '-').ToLowerInvariant() + ".png"));
            yield return null;
            yield return null;
        }
    }
}
