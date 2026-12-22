using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Elsewhere.Car;

namespace Elsewhere.Fray
{
    /// <summary>
    /// Getting to the Fray and back. Like the Braes there's no scene file: Enter makes an empty scene called
    /// "Fray" at runtime, builds the game in it and unloads Haven Isle; the Hoofstone menu picks a battle.
    /// Home loads Haven Isle again and puts the warlock beside the Hoofstone. The Wander card "horse" goes
    /// straight in (registered here, so it replaces the placeholder card).
    /// </summary>
    public static class FrayTrip
    {
        public const string SceneName = "Fray";
        public static bool ReturnToStone;
        static bool busy;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            Wander.Register(new WanderWorld
            {
                Id = "horse", Activity = FrayWords.Activity, Blurb = FrayWords.Tagline,
                Scene = Wander.IslandScene, Card = "Wander/Cards/horse",
                TintTop = new Color(0.55f, 0.42f, 0.28f), TintBottom = new Color(0.1f, 0.07f, 0.06f),
                Arrive = Enter,
            });
            SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded;
        }

        static void Loaded(Scene s, LoadSceneMode mode)
        {
            if (s.name != Wander.IslandScene) return;
            var go = new GameObject("The Hoofstone (horse portal)");
            SceneManager.MoveGameObjectToScene(go, s);
            go.AddComponent<Hoofstone>();
        }

        public static bool InFray => SceneManager.GetActiveScene().name == SceneName;

        public static void Enter()
        {
            if (busy || InFray) return;
            busy = true;
            var runner = new GameObject("Fray trip").AddComponent<Runner>();
            Object.DontDestroyOnLoad(runner.gameObject);
            runner.StartCoroutine(Go(runner));
        }

        static IEnumerator Go(Runner runner)
        {
            var old = SceneManager.GetActiveScene();
            var scene = SceneManager.CreateScene(SceneName);
            SceneManager.SetActiveScene(scene);
            foreach (var go in old.GetRootGameObjects()) go.SetActive(false);   // never two cameras in one frame
            var root = new GameObject("The Fray");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<FrayGame>();
            Cursor.lockState = CursorLockMode.None;
            yield return SceneManager.UnloadSceneAsync(old);
            busy = false;
            Object.Destroy(runner.gameObject);
        }

        /// <summary>Back through the Hoofstone: Haven Isle, warlock beside the stones.</summary>
        public static void Home()
        {
            ReturnToStone = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene(Wander.IslandScene, LoadSceneMode.Single);
        }

        class Runner : MonoBehaviour { }
    }

    /// <summary>
    /// The Hoofstone on Haven Isle: the Fray's standing stones (smaller than on the battlefields), behind the
    /// jetty on the bell's side, with a timber stable and a paddock where Brannoch grazes while you're away
    /// (agreed with the skate and car threads: the car garage west of the board shed, the stable east).
    /// E / X by the stones: the veil brightens and you ride through to choose a battle.
    /// </summary>
    [DefaultExecutionOrder(100)]   // after WarlockController, which clears the prompt each frame
    public class Hoofstone : MonoBehaviour
    {
        Material veil;
        Transform stones;
        FrayArt.Horse horse;
        float goT = -1, graze;

        IEnumerator Start()
        {
            float wait = 0;
            while (!Longship.JettyReady && wait < 5) { wait += Time.deltaTime; yield return null; }
            if (!Longship.JettyReady) yield break;
            if (!Land(-30, 12, -24, -50, out var spot)) yield break;
            CarArt.HubGlobals();
            Vector3 along = Longship.OnJetty(1, 0, 0) - Longship.OnJetty(0, 0, 0); along.y = 0; along.Normalize();
            transform.position = spot;
            transform.rotation = Quaternion.LookRotation(along, Vector3.up);   // you ride through toward the jetty
            stones = FrayArt.BuildPortal(transform, out veil);
            stones.localScale = Vector3.one * 0.5f;
            foreach (var r in stones.GetComponentsInChildren<Renderer>()) if (r.sharedMaterial == veil) r.gameObject.AddComponent<Passable>().why = "a portal veil";
            Build.PointLight(transform, "Hoofstone glow", new Vector3(0, 1.6f, 0.8f), FrayArt.Hex(FrayArt.PortalCol), 7f, 1.1f, false);
            var sign = Build.Font(new GameObject("Sign").AddComponent<TextMesh>());
            sign.transform.SetParent(transform, false);
            sign.transform.localPosition = new Vector3(0, 4.6f, 0.4f);
            sign.transform.localRotation = Quaternion.Euler(0, 180, 0);
            sign.text = "THE FRAY"; sign.anchor = TextAnchor.MiddleCenter; sign.characterSize = 0.06f; sign.fontSize = 64;
            sign.color = FrayArt.Hex("#d8c8a0");
            // readable from both sides (TextMesh draws one face only)
            Object.Instantiate(sign.gameObject, transform).transform.localRotation = Quaternion.identity;
            if (Land(-12, 16, -8, -24, out var stableSpot)) BuildStable(stableSpot, along);
            if (Land(-20, 6, -16, -30, out var paddock)) BuildPaddock(paddock, along);
            StartCoroutine(PlaceReturningWarlock());
        }

        /// <summary>The first land along the jetty's line at side offset s, searching r from r0 to r1.</summary>
        static bool Land(float rWant, float s, float r0, float r1, out Vector3 spot)
        {
            spot = Vector3.zero;
            float best = float.MaxValue; bool found = false;
            for (float r = Longship.JettyStart + r0; r >= Longship.JettyStart + r1; r -= 1.5f)
            {
                var p = Longship.OnJetty(r, s, 0);
                float g = HavenIsle.HeightUnity(p.x, p.z);
                if (g <= HavenIsle.SeaLevel + 0.4f) continue;
                float d = Mathf.Abs(r - (Longship.JettyStart + rWant));
                if (d < best) { best = d; spot = new Vector3(p.x, g, p.z); found = true; }
            }
            return found;
        }

        void BuildStable(Vector3 at, Vector3 along)
        {
            var root = new GameObject("Brannoch's stable").transform; root.SetParent(transform.parent, false);
            root.position = at; root.rotation = Quaternion.LookRotation(Vector3.Cross(Vector3.up, along), Vector3.up);
            var walls = new MeshBuilder();
            walls.Slab(-4f, 4f, -2.8f, 2.8f, -0.8f, 0.1f);       // floor, sunk into the slope
            walls.Slab(-4f, 4f, -2.8f, -2.5f, 0.1f, 2.6f);       // back wall
            walls.Slab(-4f, -3.7f, -2.8f, 2.8f, 0.1f, 2.6f);     // ends
            walls.Slab(3.7f, 4f, -2.8f, 2.8f, 0.1f, 2.6f);
            walls.Slab(-4f, 4f, 2.5f, 2.8f, 0.1f, 1.2f);         // half doors along the front
            Build.Solid(root, "Stable walls", walls, "wood");
            var roof = new MeshBuilder(); roof.GableRoof(-4.2f, 4.2f, -3f, 3f, 2.6f, 1.5f, 0.35f, true);
            Build.Solid(root, "Stable roof", roof, "slate");
            var posts = new MeshBuilder();
            for (int i = -2; i <= 2; i++) posts.Beam(new Vector3(i * 1.9f, 0.1f, 2.7f), new Vector3(i * 1.9f, 2.65f, 2.7f), 0.2f, 0.2f);
            posts.Beam(new Vector3(-4.1f, 2.6f, 2.75f), new Vector3(4.1f, 2.6f, 2.75f), 0.24f, 0.22f);
            Build.Solid(root, "Stable posts", posts, "darkwood");
            Build.PointLight(root, "Stable lantern", new Vector3(0, 2.3f, 3.1f), FrayArt.Hex(FrayArt.Torch), 7f, 1.2f, true);
        }

        void BuildPaddock(Vector3 at, Vector3 along)
        {
            var root = new GameObject("Paddock").transform; root.SetParent(transform.parent, false);
            root.position = at; root.rotation = Quaternion.LookRotation(along, Vector3.up);
            var fence = new MeshBuilder();
            const int N = 18; const float R = 5.5f;
            for (int i = 0; i < N; i++)
            {
                if (i == 0) continue;   // a gap toward the jetty
                float a0 = i / (float)N * Mathf.PI * 2, a1 = (i + 1) / (float)N * Mathf.PI * 2;
                Vector3 P(float a, float y)
                {
                    var p = new Vector3(Mathf.Sin(a) * R, 0, Mathf.Cos(a) * R);
                    var w = root.TransformPoint(p);
                    return new Vector3(p.x, HavenIsle.HeightUnity(w.x, w.z) - at.y + y, p.z);
                }
                fence.Beam(P(a0, -0.2f), P(a0, 1.2f), 0.14f, 0.14f);
                fence.Beam(P(a0, 1.05f), P(a1, 1.05f), 0.08f, 0.12f); fence.Beam(P(a0, 0.55f), P(a1, 0.55f), 0.08f, 0.12f);
            }
            Build.Soft(root, "Paddock fence", fence, "wood", "a low fence you can see over");
            horse = FrayArt.BuildHorse(root);
            horse.root.localPosition = new Vector3(1.2f, 0, -1f);
            horse.root.localRotation = Quaternion.Euler(0, 130, 0);
            foreach (var c in horse.root.GetComponentsInChildren<Renderer>()) c.gameObject.AddComponent<Passable>().why = "Brannoch steps aside";
        }

        IEnumerator PlaceReturningWarlock()
        {
            if (!FrayTrip.ReturnToStone) yield break;
            FrayTrip.ReturnToStone = false;
            yield return null; yield return null;   // let Haven Isle place the warlock first
            var w = WarlockController.Current ? WarlockController.Current : FindAnyObjectByType<WarlockController>();
            if (w) w.Teleport(transform.TransformPoint(new Vector3(0, 0.4f, 3.5f)));
        }

        void Update()
        {
            if (!stones) return;
            if (horse != null)
            {
                // Brannoch grazes: head down, a slow tail swish, now and then a look up
                graze += Time.deltaTime;
                float neck = Mathf.Sin(graze * 0.6f) * 0.06f - 0.25f - Mathf.Max(0, Mathf.Sin(graze * 0.17f)) * 0.5f;   // as the web's standing horse
                horse.neckPivot.localRotation = Quaternion.Euler(neck * Mathf.Rad2Deg, 0, 0);
                horse.tail.localRotation = CarMesh.Rxyz(-0.3f, Mathf.Sin(graze * 2.2f) * 0.25f, 0);
            }
            if (veil) veil.SetFloat("_Intensity", goT >= 0 ? 1 + goT * 3 : 1 + Mathf.Sin(Time.time * 1.7f) * 0.15f);
            var w = WarlockController.Current;
            if (goT >= 0)
            {
                goT += Time.deltaTime;
                PlaceHud.Prompt = "The veil brightens. Hoofbeats beyond…";
                if (goT > 1.2f) { goT = -1; FrayTrip.Enter(); }
                return;
            }
            if (w && w.Riding == null && Vector3.Distance(w.transform.position, transform.position) < 4f)
            {
                PlaceHud.Prompt = "E / X: ride through the Hoofstone (to the Fray)";
                if (WarlockInput.Interact) goT = 0;
            }
        }
    }
}
