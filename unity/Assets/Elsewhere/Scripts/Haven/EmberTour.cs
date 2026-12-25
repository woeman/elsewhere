using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// A scripted check of the hearth quest's island end in a real build. Run the game with
    ///   Elsewhere.app/Contents/MacOS/Elsewhere -elsewhereEmbers -embersOut DIR
    /// It uses a separate test journal (the player's own is untouched), begins the quest, finds and lays each ember,
    /// takes pictures of the hearth, the feast and every guest, logs what happened, then quits.
    /// It does not visit the worlds: their deeds need a player. Does nothing in normal play.
    /// </summary>
    public class EmberTour : MonoBehaviour
    {
        static bool Asked => Array.IndexOf(Environment.GetCommandLineArgs(), "-elsewhereEmbers") >= 0;
        string dir;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Early() { if (Asked) Journal.UseTestCopy(); }

        public static void MaybeStart(GameObject host)
        {
            if (!Asked) return;
            var args = Environment.GetCommandLineArgs();
            int o = Array.IndexOf(args, "-embersOut");
            var t = host.AddComponent<EmberTour>();
            t.dir = o >= 0 && o + 1 < args.Length ? args[o + 1] : Path.Combine(Application.persistentDataPath, "ember-tour");
            Directory.CreateDirectory(t.dir);
            Application.runInBackground = true;
        }

        IEnumerator Start()
        {
            yield return new WaitForSeconds(4f);
            var life = GetComponent<HavenLife>();
            var w = WarlockController.Current;
            Vector3 fire = Hearth.Front, back = Build.U(-5f, HavenIsle.CastleFloor + 0.1f, -129.8f);
            w.Teleport(back);
            WarlockCamera.Stage = (Build.U(-3f, HavenIsle.CastleFloor + 2.4f, -125.5f), fire + Vector3.up * 0.8f);
            yield return Snap("hearth-0-low");
            Embers.Begin();
            foreach (var e in Embers.All)
            {
                bool got = Embers.Find(e.World);
                yield return Snap("found-" + e.World);
                life.LayEmbers();
                Debug.Log($"Elsewhere embers: {e.World} found {got}, laid {Journal.LaidCount} of {Embers.All.Length}, relit {Embers.Relit}");
                yield return new WaitForSeconds(1.5f);
            }
            Debug.Log($"Elsewhere embers: jumps {w.maxJumps}, glide sink {w.glideSink}, fly boost {w.flyBoost}, climb {w.flyClimb}, nerve {Journal.NerveMax}");
            yield return new WaitForSeconds(3f);
            yield return Snap("feast-hearth");
            FrayRook.Make(transform);
            w.Teleport(Build.U(-5f, HavenIsle.CastleFloor + 0.1f, -124.8f));
            WarlockCamera.Stage = (Build.U(-3.4f, HavenIsle.CastleFloor + 2.2f, -122f), Build.U(-5f, HavenIsle.CastleFloor + 1.6f, -124.8f));
            yield return Snap("rook");
            WarlockCamera.Stage = (Build.U(3f, HavenIsle.CastleFloor + 4.5f, -121.8f), Build.U(-6f, HavenIsle.CastleFloor + 1f, -129f));
            yield return Snap("feast-hall");
            foreach (var p in HavenData.People)
            {
                yield return life.TourTalk(p.Id);
                yield return Snap("guest-" + p.Id);
                life.TourStop();
            }
            Debug.Log("Elsewhere embers: finished.");
            Application.Quit();
        }

        IEnumerator Snap(string name)
        {
            yield return new WaitForSeconds(1.2f);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
            yield return null;
        }
    }
}
