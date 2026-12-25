using System;
using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere.Living
{
    /// <summary>
    /// Fills a roaming world with its creatures and its one keeper. A world makes one of these when it is built and tells it
    /// where the player is and where the ground is; the rest comes from living.json. Creatures got close to go in the
    /// journal (Journal.Spot) under their display name, so those names should not change.
    /// </summary>
    public class LivingWorlds : MonoBehaviour
    {
        /// <summary>Wander's id for the world ("wend", "pale", "skate", "skate-lab", "car", "horse", "dragon", "space").</summary>
        public string World;
        /// <summary>For worlds that say where the player is each frame instead of being asked.</summary>
        [NonSerialized] public Vector3 At;
        /// <summary>Where the player is, in the world.</summary>
        public Func<Vector3> Focus;
        /// <summary>False while paused, in a menu or loading: the creatures hold still.</summary>
        public Func<bool> Awake_ = () => true;
        public LivingPlace Place = new LivingPlace();
        /// <summary>The ground's height at (x, z) on a group's map.</summary>
        public Func<LivingPlace, float, float, float> Ground = (p, x, z) => 0f;
        /// <summary>True where the ground is a moving sea, so its height can't be remembered.</summary>
        public bool GroundMoves;
        /// <summary>Whether a kind of creature should be about just now, given where the player is.</summary>
        public Func<string, Vector3, bool> Lives = (id, at) => true;
        /// <summary>Whether (x, z) would do as a home; null for anywhere.</summary>
        public Func<string, float, float, bool> Suits;
        /// <summary>Which planet the player is on, for worlds with more than one.</summary>
        public Func<object> Ball;
        /// <summary>The world's own exposure, for worlds whose shaders multiply by one.</summary>
        public Func<float> Gain = () => 1f;

        class Keeper { public LivingData.Person P; public HavenFigure Fig; public Transform Spot; public float Reach, NextAt; public int Line = -1; public bool Close; }
        readonly List<Keeper> keepers = new List<Keeper>();
        readonly List<LivingGroup> groups = new List<LivingGroup>();
        Vector3 was; bool started;
        Vector3 pace;
        string toastName, toastSays; float toastUntil;
        Keeper speaking;
        static readonly int Sky = Shader.PropertyToID("_LvSky"), Low = Shader.PropertyToID("_LvGround"), GainId = Shader.PropertyToID("_LvGain");

        public static LivingWorlds Make(Transform parent, string world, Func<Vector3> focus)
        {
            var go = new GameObject("Living things");
            go.transform.SetParent(parent, false);
            var w = go.AddComponent<LivingWorlds>();
            w.World = world; w.Focus = focus;
            return w;
        }

        /// <summary>Stand the world's keeper somewhere. They follow the parent, so they can stand on a moving planet.</summary>
        public void Stand(string id, Transform parent, Vector3 at, Vector3 up, Vector3 face, float reach)
        {
            var p = LivingData.Folk.Find(q => q.Id == id);
            if (p == null) return;
            var f = HavenFigure.Make(parent, p.Id, p.Art);
            var d = Vector3.ProjectOnPlane(face - at, up);
            f.transform.SetPositionAndRotation(at, Quaternion.LookRotation(d.sqrMagnitude > .01f ? d : Vector3.ProjectOnPlane(Vector3.forward, up), up));
            keepers.Add(new Keeper { P = p, Fig = f, Spot = f.transform, Reach = reach });
        }

        void Begin()
        {
            started = true;
            was = Focus();
            var shader = Resources.Load<Shader>("Living/LivingCrowd");
            if (!shader || !shader.isSupported) { Debug.LogWarning("Elsewhere: LivingCrowd shader unavailable, so there are no creatures here."); return; }
            foreach (var c in LivingData.Creatures) if (c.World == World) groups.Add(new LivingGroup(this, c, shader));
        }

        void OnDestroy() { foreach (var g in groups) g.Dispose(); groups.Clear(); }

        // Late, so the player has already moved this frame.
        void LateUpdate()
        {
            if (!started) Begin();
            float dt = Mathf.Min(.05f, Time.deltaTime);
            bool awake = Awake_();
            Vector3 at = Focus();
            if (dt > 0f && awake)
            {
                Vector3 step = at - was;
                // A reset or a portal is a jump, not a burst of speed.
                if (step.magnitude < Mathf.Max(20f, pace.magnitude * dt * 4f)) pace = Vector3.Lerp(pace, step / Mathf.Max(.001f, Time.deltaTime), 1f - Mathf.Exp(-dt * 6f));
                else pace = Vector3.zero;
            }
            was = at;

            Color sky = RenderSettings.ambientSkyColor.linear, low = RenderSettings.ambientGroundColor.linear;
            if (RenderSettings.ambientMode == UnityEngine.Rendering.AmbientMode.Flat) low = sky * .6f;
            Shader.SetGlobalVector(Sky, (Vector4)sky); Shader.SetGlobalVector(Low, (Vector4)low); Shader.SetGlobalFloat(GainId, Gain());

            foreach (var g in groups)
            {
                if (awake) g.Tick(dt, at, pace);
                g.Draw();
                if (awake && g.Out && g.Nearest < g.C.Near && Journal.Spot(World, g.C.Name)) { toastName = g.C.Name; toastSays = g.C.Says; toastUntil = Time.time + 7f; }
            }
            Speak(at, awake);
        }

        /// <summary>For WorldTour: each keeper, and the nearest animal of each group that is about.</summary>
        public IEnumerable<(string name, Func<Vector3> at, float size)> TourSpots()
        {
            foreach (var k in keepers) if (k.Spot) yield return ("keeper-" + k.P.Id, () => k.Spot.position + k.Spot.up * k.Fig.height * .5f, k.Fig.height);
            foreach (var g in groups)
            {
                if (g.Out) yield return ("group-" + g.C.Id, () => g.NearestAt, 3f);
                else Debug.Log($"Elsewhere tour: {World}: the {g.C.Name} are not about");
            }
        }

        void Speak(Vector3 at, bool awake)
        {
            speaking = null;
            foreach (var k in keepers)
            {
                if (!k.Spot) continue;
                bool close = awake && k.Spot.gameObject.activeInHierarchy && (k.Spot.position - at).sqrMagnitude < k.Reach * k.Reach;
                // Somewhere new to begin each time he comes back; then a line every so often while he stays.
                if (close && (!k.Close || Time.time > k.NextAt)) { k.Line = k.Line < 0 ? UnityEngine.Random.Range(0, k.P.Lines.Length) : (k.Line + 1) % k.P.Lines.Length; k.NextAt = Time.time + 11f; }
                k.Close = close;
                k.Fig.lookAt = close ? at : (Vector3?)null;
                k.Fig.talking = close && k.NextAt - Time.time > 6f;
                if (k.Fig.talking) speaking = k;
            }
        }

        void OnGUI()
        {
            bool toast = Time.time < toastUntil;
            if (Event.current.type != EventType.Repaint || (!toast && speaking == null)) return;
            HavenUi.Begin();
            if (toast)
            {
                float tall = HavenUi.Tall(toastSays, 15, 300f);
                var r = new Rect(24f, 170f, 332f, 66f + tall);
                HavenUi.Panel(r);
                HavenUi.Text(new Rect(r.x + 16f, r.y + 12f, 300f, 18f), "New in your journal", 13, HavenUi.Teal);
                HavenUi.Text(new Rect(r.x + 16f, r.y + 29f, 300f, 26f), toastName, 19, HavenUi.Gold, true);
                HavenUi.Text(new Rect(r.x + 16f, r.y + 55f, 300f, tall + 4f), toastSays, 15, HavenUi.Paper);
            }
            if (speaking != null)
            {
                string line = speaking.P.Lines[speaking.Line];
                float w = 560f, tall = HavenUi.Tall(line, 18, w - 40f);
                var r = new Rect((HavenUi.W - w) / 2f, HavenUi.H - 190f - tall, w, tall + 50f);
                HavenUi.Panel(r);
                HavenUi.Text(new Rect(r.x + 20f, r.y + 12f, w - 40f, 20f), speaking.P.Name, 14, HavenUi.Gold, true);
                HavenUi.Text(new Rect(r.x + 20f, r.y + 32f, w - 40f, tall + 4f), line, 18, HavenUi.Paper);
            }
            HavenUi.End();
        }
    }
}
