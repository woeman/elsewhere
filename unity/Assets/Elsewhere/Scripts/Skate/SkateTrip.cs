using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Elsewhere.Skate
{
    /// <summary>
    /// Getting to the skate planets and back. Like the Pale and the Welkin there's no scene file: Enter
    /// makes an empty scene called "Skate" at runtime, builds the game in it and unloads Haven Isle. Home
    /// loads Haven Isle again and puts the warlock outside the board shed. The Wander card "skate" goes
    /// straight in (registered here, so it replaces the placeholder card).
    /// </summary>
    public static class SkateTrip
    {
        public const string SceneName = "Skate";
        public static bool ReturnToShed;
        static bool busy;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            Wander.Register(new WanderWorld
            {
                Id = "skate", Activity = "a sesh on the Orrery",
                Blurb = "Five skate parks orbiting a black hole. Flick tricks, grind, and leap planet to planet.",
                Scene = Wander.IslandScene, Card = "Wander/Cards/skate",
                TintTop = new Color(0.35f, 0.12f, 0.5f), TintBottom = new Color(0.02f, 0.02f, 0.06f),
                Arrive = () => Enter(false),
            });
            SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded;
        }

        static void Loaded(Scene s, LoadSceneMode mode)
        {
            if (s.name != Wander.IslandScene) return;
            var go = new GameObject("Board shed (skate portal)");
            SceneManager.MoveGameObjectToScene(go, s);
            go.AddComponent<SkateShed>();
        }

        public static bool InSkate => SceneManager.GetActiveScene().name == SceneName;

        public static void Enter(bool fromShed)
        {
            if (busy || InSkate) return;
            busy = true;
            var runner = new GameObject("Skate trip").AddComponent<Runner>();
            Object.DontDestroyOnLoad(runner.gameObject);
            runner.StartCoroutine(Go(runner, fromShed));
        }

        static IEnumerator Go(Runner runner, bool fromShed)
        {
            var old = SceneManager.GetActiveScene();
            var scene = SceneManager.CreateScene(SceneName);
            SceneManager.SetActiveScene(scene);
            foreach (var go in old.GetRootGameObjects()) go.SetActive(false);   // never two cameras in one frame
            var root = new GameObject("The Orrery");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<SkateGame>().fromShed = fromShed;
            Cursor.lockState = CursorLockMode.None;
            yield return SceneManager.UnloadSceneAsync(old);
            busy = false;
            Object.Destroy(runner.gameObject);
        }

        /// <summary>Back through the portal: Haven Isle, warlock outside the board shed.</summary>
        public static void Home()
        {
            ReturnToShed = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene(Wander.IslandScene, LoadSceneMode.Single);
        }

        class Runner : MonoBehaviour { }
    }

    /// <summary>
    /// The board shed on Haven Isle (Will: the skate portal is in a dense skateboard room, a garage add-on
    /// to the boat shed by the water). A small open-fronted timber shed on the shore beside the longship
    /// jetty, on the side away from the vesper bell, with boards on the wall and a swirling portal on the
    /// back wall. E / X by the portal: through to the skate planets. The back wall has a second way out on
    /// its right: the concrete doorway to Skate Lab (SkateLabDoor, which sets otherDoor so only the nearer
    /// of the two offers its prompt).
    /// </summary>
    [DefaultExecutionOrder(100)]   // after WarlockController, which clears the prompt each frame
    public class SkateShed : MonoBehaviour
    {
        Transform portal;
        Material portalMat;
        /// <summary>The shed's other doorway (Skate Lab), if one has been built. The nearer one prompts.</summary>
        public Transform otherDoor;
        /// <summary>Where on the back wall the Orrery portal hangs (left of centre, Skate Lab's door is on the right).</summary>
        public static readonly Vector3 PortalSpot = new Vector3(-1.3f, 1.55f, -2.38f);
        public bool Built => portal != null;
        float goT = -1;

        IEnumerator Start()
        {
            float wait = 0;
            while (!Longship.JettyReady && wait < 5) { wait += Time.deltaTime; yield return null; }
            if (!Longship.JettyReady) yield break;
            // On the shore behind the jetty's root, about ten metres to the side away from the bell.
            Vector3 spot = Vector3.zero; bool found = false;
            for (float r = Longship.JettyStart - 6; r > Longship.JettyStart - 40 && !found; r -= 1.5f)
            {
                var p = Longship.OnJetty(r, -11, 0);
                float g = HavenIsle.HeightUnity(p.x, p.z);
                if (g > HavenIsle.SeaLevel + 0.4f) { spot = new Vector3(p.x, g, p.z); found = true; }
            }
            if (!found) yield break;
            Vector3 side = Longship.OnJetty(0, 1, 0) - Longship.OnJetty(0, 0, 0); side.y = 0;
            transform.position = spot;
            transform.rotation = Quaternion.LookRotation(side.normalized, Vector3.up);   // open front faces the jetty
            BuildShed();
            StartCoroutine(PlaceReturningWarlock());
        }

        void BuildShed()
        {
            var t = SkateTheme.Current;
            var walls = new MeshBuilder();
            walls.Slab(-3.2f, 3.2f, -2.7f, 2.7f, -0.6f, 0.15f);              // floor, sunk into the slope
            walls.Slab(-3.2f, 3.2f, -2.7f, -2.45f, 0.15f, 3.0f);             // back wall
            walls.Slab(-3.2f, -2.95f, -2.7f, 2.7f, 0.15f, 3.0f);             // side walls
            walls.Slab(2.95f, 3.2f, -2.7f, 2.7f, 0.15f, 3.0f);
            Build.Solid(transform, "Shed walls", walls, "darkwood");
            var roof = new MeshBuilder();
            roof.GableRoof(-3.2f, 3.2f, -2.7f, 2.7f, 3.0f, 1.3f, 0.35f, false);
            Build.Solid(transform, "Shed roof", roof, "slate");
            var trim = new MeshBuilder();
            trim.Beam(new Vector3(-3.1f, 0.15f, 2.6f), new Vector3(-3.1f, 3.0f, 2.6f), 0.22f, 0.22f);
            trim.Beam(new Vector3(3.1f, 0.15f, 2.6f), new Vector3(3.1f, 3.0f, 2.6f), 0.22f, 0.22f);
            trim.Beam(new Vector3(-3.2f, 2.9f, 2.6f), new Vector3(3.2f, 2.9f, 2.6f), 0.24f, 0.24f);
            Build.Soft(transform, "Shed trim", trim, "wood", "door frame trim against the walls");

            // Boards on both side walls.
            var boardMat = SkateArt.Lit(0.35f, 1.2f);
            for (int i = 0; i < t.Boards.Length; i++)
            {
                bool left = i % 2 == 0;
                int k = i / 2;
                var b = SkateRider.BuildBoard(t.Boards[i], boardMat).transform;
                b.SetParent(transform, false);
                b.localPosition = new Vector3(left ? -2.82f : 2.82f, 1.55f, -1.8f + k * 0.62f);
                b.localRotation = Quaternion.Euler(0, left ? -90 : 90, 0) * Quaternion.Euler(-90, 0, 0);   // nose up, deck facing into the shed
                b.gameObject.AddComponent<Passable>().why = "boards hung on the wall";
            }

            // The portal: a swirl of the theme's three portal colours in a ring on the back wall.
            var m = new SkateMesh();
            Color a = SkateTheme.Hex(t.PortalA), b2 = SkateTheme.Hex(t.PortalB), c = SkateTheme.Hex(t.PortalC);
            const int seg = 48, rings = 6;
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < seg; s++)
                {
                    float r0 = 1.15f * r / rings, r1 = 1.15f * (r + 1) / rings;
                    float a0 = s * Mathf.PI * 2 / seg, a1 = (s + 1) * Mathf.PI * 2 / seg;
                    float swirl = Mathf.Repeat(s / (float)seg * 3 + r * 0.37f, 1);
                    Color col = swirl < 0.33f ? a : swirl < 0.66f ? b2 : c;
                    float glow = 0.35f + 0.65f * (r / (float)rings);
                    Vector3 p00 = new Vector3(Mathf.Cos(a0) * r0, Mathf.Sin(a0) * r0, 0), p01 = new Vector3(Mathf.Cos(a1) * r0, Mathf.Sin(a1) * r0, 0);
                    Vector3 p10 = new Vector3(Mathf.Cos(a0) * r1, Mathf.Sin(a0) * r1, 0), p11 = new Vector3(Mathf.Cos(a1) * r1, Mathf.Sin(a1) * r1, 0);
                    m.Tri(p00, p10, p11, col, glow); m.Tri(p00, p11, p01, col, glow);
                }
            portalMat = SkateArt.Fx(0, Color.white, 1.4f);
            var pg = m.Make(transform, "Portal", portalMat);
            pg.AddComponent<Passable>().why = "a portal of light";
            portal = pg.transform;
            portal.localPosition = PortalSpot;
            portal.localScale = Vector3.one * 0.82f;   // two ways out share the back wall now
            var ring = new MeshBuilder();
            ring.Torus(Vector3.zero, 1.25f, 0.12f, 24, 6);
            var rg = Build.Soft(portal, "Portal ring", ring, "iron", "the portal's iron ring, flat to the wall");
            if (rg) rg.transform.localRotation = Quaternion.Euler(90, 0, 0);
            Build.PointLight(transform, "Shed lantern", new Vector3(0, 2.6f, 0.5f), SkateTheme.Hex(t.ShedLantern), 9f, 1.6f, true);
            Build.PointLight(transform, "Portal glow", new Vector3(PortalSpot.x, 1.55f, -1.6f), a, 6f, 1.2f, false);
        }

        IEnumerator PlaceReturningWarlock()
        {
            if (!SkateTrip.ReturnToShed) yield break;
            SkateTrip.ReturnToShed = false;
            yield return null; yield return null;   // let Haven Isle place the warlock first
            var w = WarlockController.Current ? WarlockController.Current : FindFirstObjectByType<WarlockController>();
            if (w) w.Teleport(transform.TransformPoint(new Vector3(0, 0.4f, 4.2f)));
        }

        void Update()
        {
            if (!portal) return;
            float speed = goT >= 0 ? 400 + goT * 900 : 40;
            portal.Rotate(0, 0, speed * Time.deltaTime, Space.Self);
            portalMat.SetFloat("_Intensity", goT >= 0 ? 1.4f + goT * 3 : 1.2f + Mathf.Sin(Time.time * 2) * 0.2f);
            var w = WarlockController.Current;
            if (goT >= 0)
            {
                goT += Time.deltaTime;
                PlaceHud.Prompt = "The portal pulls you through…";
                if (goT > 1.1f) { goT = -1; SkateTrip.Enter(true); }
                return;
            }
            float near = w ? Vector3.Distance(w.transform.position, portal.position) : 99;
            if (w && w.Riding == null && near < 3.0f && (!otherDoor || near <= Vector3.Distance(w.transform.position, otherDoor.position)))
            {
                PlaceHud.Prompt = "E / X: ride through the portal (to the Orrery)";
                if (WarlockInput.Interact) goT = 0;
            }
        }
    }
}
