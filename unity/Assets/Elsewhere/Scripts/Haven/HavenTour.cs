using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// A scripted check of Haven Isle's people and creatures in a real build. Run the game with
    ///   Elsewhere.app/Contents/MacOS/Elsewhere -elsewhereHaven -havenOut DIR
    /// and it visits all of them, saves a picture of each, plays every battle out, logs who stands where
    /// and how each battle ended, then quits. It uses a separate test journal, so the player's own is untouched.
    /// Does nothing in normal play.
    /// </summary>
    public class HavenTour : MonoBehaviour
    {
        string dir;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Early() { if (Array.IndexOf(Environment.GetCommandLineArgs(), "-elsewhereHaven") >= 0) Journal.UseTestCopy(); }

        public static void MaybeStart(GameObject host)
        {
            var args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "-elsewhereHaven") < 0) return;
            int o = Array.IndexOf(args, "-havenOut");
            var t = host.AddComponent<HavenTour>();
            t.dir = o >= 0 && o + 1 < args.Length ? args[o + 1] : Path.Combine(Application.persistentDataPath, "haven-tour");
            Directory.CreateDirectory(t.dir);
            Application.runInBackground = true;
        }

        IEnumerator Start()
        {
            yield return new WaitForSeconds(4f);
            var life = GetComponent<HavenLife>();
            BattleStage.Auto = Choose;
            foreach (var p in HavenData.People)
            {
                yield return life.TourTalk(p.Id);
                yield return Snap("islander-" + p.Id);
                life.TourStop();
            }
            foreach (var b in life.beasts)
            {
                Journal.Nerve = Journal.NerveMax;
                string end = "";
                life.TourFight(b, e => end = e.ToString());
                yield return new WaitForSeconds(1.6f);
                yield return Snap("creature-" + b.C.Id);
                for (float t = 0f; end == "" && t < 150f; t += Time.deltaTime) yield return null;
                Debug.Log($"Elsewhere tour: {b.C.Name} at {b.At}: {(end == "" ? "STUCK" : end)}");
                yield return new WaitForSeconds(0.5f);
            }
            BattleStage.Auto = null;
            Debug.Log("Elsewhere tour: finished.");
            Application.Quit();
        }

        static Spell Choose(BattleCore c) => c.Intends == "heavy" ? Spell.Ward : Spell.Kindness;

        IEnumerator Snap(string name)
        {
            yield return new WaitForSeconds(1f);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
            yield return null;
        }
    }
}
