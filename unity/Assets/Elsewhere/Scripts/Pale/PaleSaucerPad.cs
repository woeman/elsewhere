using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Elsewhere.Pale
{
    /// <summary>
    /// Haven Isle's way to the Pale: a floating pad on the water with a small, conventional one-person
    /// flying saucer parked on it (Will, 19 Dec 2026: "a floating heli space pad... the UFO, which is like
    /// a sensible distance away from the main spaceship... a conventional, normal UFO... only really fit
    /// one person, so quite small"). Floating stepping stones lead out to it from the shore.
    /// E / X beside the saucer boards it; it lifts off and the Pale opens. H / Start before it leaves
    /// steps back off. Built after Haven Isle loads; nothing in the scene file.
    /// The spot (86, 34) in the island file's coordinates keeps 15 m+ clear of the Wend jetty and the
    /// skate boat shed (agreed with those threads).
    /// </summary>
    [DefaultExecutionOrder(100)]   // after WarlockController, which clears the prompt each frame
    public class PaleSaucerPad : MonoBehaviour, IRide
    {
        public const float PadX3 = 86, PadZ3 = 34;   // island file (three.js) coordinates
        const float BoardRange = 5f;

        Transform saucerT, seat;
        SaucerLook look;
        Vector3 parkedAt, deckTop;
        float launchT = -1;
        WarlockController rider;

        public string Label => "in the saucer";
        public float FollowDistance => 12f;
        public float FollowHeight => 4f;
        public Transform Seat => null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook() { SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded; }

        static void Loaded(Scene s, LoadSceneMode mode)
        {
            if (s.name != Wander.IslandScene) return;
            var go = new GameObject("Pale saucer pad");
            SceneManager.MoveGameObjectToScene(go, s);
            go.AddComponent<PaleSaucerPad>();
        }

        void Start()
        {
            var art = PaleArt.Current;
            float ground = HavenIsle.Height(PadX3, PadZ3);
            float y = Mathf.Max(HavenIsle.SeaLevel, ground) + 1.4f;
            transform.position = Build.U(PadX3, y, PadZ3);
            var pad = art.MakePad(transform);
            foreach (var mf in pad.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.name == "Deck") mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                else mf.gameObject.AddComponent<Passable>().why = "glow and keel under the deck";
            }
            deckTop = transform.position + Vector3.up * 0.6f;
            // The saucer, parked on its landing ring.
            look = art.MakeSaucer(transform);
            saucerT = look.root;
            parkedAt = deckTop + Vector3.up * 0.85f;
            saucerT.position = parkedAt;
            look.pilot.gameObject.SetActive(false);
            var hull = look.body.GetComponent<MeshFilter>();
            if (hull) hull.gameObject.AddComponent<MeshCollider>().sharedMesh = hull.sharedMesh;
            foreach (var r in saucerT.GetComponentsInChildren<MeshRenderer>())
                if (!r.GetComponent<Collider>()) r.gameObject.AddComponent<Passable>().why = "saucer lights, dome and beam";
            Stones(art);
            StartCoroutine(PlaceReturningWarlock());
        }

        // Floating stepping stones from the nearest shore toward the pad, so it can be reached on foot.
        void Stones(PaleArt art)
        {
            Vector2 pad = new Vector2(PadX3, PadZ3);
            Vector2 toIsland = -pad.normalized;
            float shoreAt = -1;
            for (float d = 6; d < 140; d += 1f)
            {
                var p = pad + toIsland * d;
                if (HavenIsle.Height(p.x, p.y) > HavenIsle.SeaLevel + 0.3f) { shoreAt = d; break; }
            }
            if (shoreAt < 0) return;
            var m = new PaleMesh();
            for (float d = 8.5f; d < shoreAt - 0.5f; d += 2.3f)
            {
                var p = pad + toIsland * d + new Vector2(-toIsland.y, toIsland.x) * Mathf.Sin(d * 0.7f) * 0.6f;
                var u = Build.U(p.x, HavenIsle.SeaLevel + 0.35f, p.y) - transform.position;
                m.Paint(PaleDusk.Stone).At(u, Quaternion.Euler(0, d * 37, 0), Vector3.one);
                m.Column(1.0f, 0.85f, 0.35f, 7, true, true);
                m.Paint(PaleDusk.RimLights[(int)d % 3]).At(u + Vector3.up * 0.36f);
                m.Octa(0.12f);
            }
            var go = m.Make(transform, "Stepping stones", PaleArt.Current.Terrain);
            if (go.GetComponent<MeshFilter>()) go.AddComponent<MeshCollider>().sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
        }

        IEnumerator PlaceReturningWarlock()
        {
            if (!PaleTrip.ReturnToPad) yield break;
            PaleTrip.ReturnToPad = false;
            yield return null; yield return null;   // let Haven Isle place the warlock first
            var w = WarlockController.Current ? WarlockController.Current : FindFirstObjectByType<WarlockController>();
            if (w) w.Teleport(deckTop + new Vector3(-3.5f, 0.2f, 0));
        }

        void Update()
        {
            float t = Time.time;
            // The pad bobs gently on the water; the saucer idles with its rim lights chasing.
            if (launchT < 0)
            {
                saucerT.position = parkedAt + Vector3.up * (Mathf.Sin(t * 1.3f) * 0.06f);
                look.Tick(t, false, 0);
                var w = WarlockController.Current;
                if (w && w.Riding == null && Vector3.Distance(w.transform.position, saucerT.position) < BoardRange)
                {
                    PlaceHud.Prompt = "E / X: board the saucer (to the Pale)";
                    if (WarlockInput.Interact) w.Board(this);
                }
            }
        }

        // ---- IRide -----------------------------------------------------------------------------------
        public void Launch() { launchT = 0; rider = WarlockController.Current; }

        public void Drive(float camYaw, float camPitch, WarlockController ctl)
        {
            launchT += Time.deltaTime;
            // Beam the warlock up, then rise and slip away into the cloud.
            float u = Mathf.Clamp01((launchT - 0.8f) / 2.4f);
            look.pilot.gameObject.SetActive(launchT > 0.7f);
            look.Tick(Time.time, launchT < 0.8f, 2);
            saucerT.position = parkedAt + Vector3.up * (u * u * 60);
            saucerT.rotation = Quaternion.Euler(0, launchT * 90, 0);
            if (launchT > 3.4f)
            {
                launchT = -1;
                PaleTrip.Enter(true);
            }
        }

        public void ReturnHome(WarlockController ctl)
        {
            // Changed your mind before it left: step back onto the pad.
            launchT = -1;
            saucerT.position = parkedAt; saucerT.rotation = Quaternion.identity;
            look.pilot.gameObject.SetActive(false);
            ctl.Alight(deckTop + new Vector3(-3.5f, 0.2f, 0));
        }
    }
}
