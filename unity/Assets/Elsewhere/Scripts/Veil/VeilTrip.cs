using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Elsewhere.Veil
{
    /// <summary>
    /// Getting to the Veil and back. Like the Braes and the Fray there's no scene file: Enter makes an empty
    /// scene called "Veil" at runtime, builds the game in it and unloads Haven Isle. Home loads Haven Isle
    /// again and puts the warlock beside the flight console at the launch pad. The Wander card "space" goes
    /// straight in (registered here, so it replaces the placeholder card).
    ///
    /// The island's own spaceship (Spaceship.cs, from the other chat) still flies around Haven Isle as before;
    /// the console beside the pad is the way into the full ascent through the layers.
    /// </summary>
    public static class VeilTrip
    {
        public const string SceneName = "Veil";
        public static bool ReturnToConsole;
        static bool busy;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            Wander.Register(new WanderWorld
            {
                Id = "space", Activity = VeilArt.Activity, Blurb = VeilArt.Tagline,
                Scene = Wander.IslandScene, Card = "Wander/Cards/space",
                TintTop = new Color(0.08f, 0.1f, 0.25f), TintBottom = new Color(0.01f, 0.01f, 0.03f),
                Arrive = Enter,
            });
            SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded;
        }

        static void Loaded(Scene s, LoadSceneMode mode)
        {
            if (s.name != Wander.IslandScene) return;
            var go = new GameObject("Veil flight console");
            SceneManager.MoveGameObjectToScene(go, s);
            go.AddComponent<VeilConsole>();
        }

        public static bool InVeil => SceneManager.GetActiveScene().name == SceneName;

        public static void Enter()
        {
            if (busy || InVeil) return;
            busy = true;
            var runner = new GameObject("Veil trip").AddComponent<Runner>();
            Object.DontDestroyOnLoad(runner.gameObject);
            runner.StartCoroutine(Go(runner));
        }

        static IEnumerator Go(Runner runner)
        {
            var old = SceneManager.GetActiveScene();
            var scene = SceneManager.CreateScene(SceneName);
            SceneManager.SetActiveScene(scene);
            foreach (var go in old.GetRootGameObjects()) go.SetActive(false);   // never two cameras in one frame
            var root = new GameObject("A burn through the Veil");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<VeilGame>();
            Cursor.lockState = CursorLockMode.None;
            yield return SceneManager.UnloadSceneAsync(old);
            busy = false;
            Object.Destroy(runner.gameObject);
        }

        /// <summary>Back to Haven Isle, warlock beside the console at the launch pad.</summary>
        public static void Home()
        {
            ReturnToConsole = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene(Wander.IslandScene, LoadSceneMode.Single);
        }

        class Runner : MonoBehaviour { }
    }

    /// <summary>
    /// A flight console on a stone plinth on the west side of the launch pad, with a little screen showing
    /// the layers to the edge of space. E / X beside it: "fly the Rebethan through the Veil".
    /// </summary>
    [DefaultExecutionOrder(100)]   // after WarlockController, which clears the prompt each frame
    public class VeilConsole : MonoBehaviour
    {
        Material screen;
        float goT = -1;

        void Start()
        {
            Elsewhere.Car.CarArt.HubGlobals();
            float ix = LaunchPad.X - LaunchPad.Radius - 2.6f, iz = LaunchPad.Z + 1.5f;
            float g = HavenIsle.Height(ix, iz);
            transform.position = Build.U(ix, g, iz);
            // face the pad, so you stand on the far side looking over the console at the ship
            var pad = Build.U(LaunchPad.X, g, LaunchPad.Z);
            var toPad = pad - transform.position; toPad.y = 0;
            transform.rotation = Quaternion.LookRotation(toPad.normalized, Vector3.up);

            var plinth = new MeshBuilder();
            plinth.Slab(-0.55f, 0.55f, -0.4f, 0.4f, -0.4f, 0.95f);
            Build.Solid(transform, "Console plinth", plinth, "slate");
            var desk = new MeshBuilder();
            desk.Slab(-0.65f, 0.65f, -0.5f, 0.5f, 0.95f, 1.05f);
            desk.Slab(-0.05f, 0.05f, 0.1f, 0.2f, 1.05f, 1.75f);
            Build.Solid(transform, "Console desk", desk, "iron");

            // the screen: a little panel tilted toward you, the layers drawn as bands
            var sc = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(sc.GetComponent<Collider>());
            sc.name = "Console screen";
            sc.transform.SetParent(transform, false);
            sc.transform.localPosition = new Vector3(0, 1.45f, 0.1f);
            sc.transform.localRotation = Quaternion.Euler(20, 0, 0);   // faces the warlock, who stands on the far side from the pad
            sc.transform.localScale = new Vector3(0.9f, 0.55f, 1);
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            screen = new Material(sh) { name = "Veil console screen" };
            var tex = LayersTexture();
            screen.SetTexture("_BaseMap", tex); screen.mainTexture = tex;
            sc.GetComponent<MeshRenderer>().sharedMaterial = screen;
            Build.PointLight(transform, "Console glow", new Vector3(0, 1.5f, -0.4f), new Color(0.45f, 0.75f, 1f), 4f, 0.8f, false);

            var sign = Build.Font(new GameObject("Sign").AddComponent<TextMesh>());
            sign.transform.SetParent(transform, false);
            sign.transform.localPosition = new Vector3(0, 2.05f, 0.1f);
            sign.transform.localRotation = Quaternion.Euler(0, 180, 0);
            sign.text = "THE VEIL"; sign.anchor = TextAnchor.MiddleCenter; sign.characterSize = 0.05f; sign.fontSize = 64;
            sign.color = new Color(0.6f, 0.85f, 1f);
            // readable from both sides (TextMesh draws one face only)
            Object.Instantiate(sign.gameObject, transform).transform.localRotation = Quaternion.identity;
            StartCoroutine(PlaceReturningWarlock());
        }

        /// <summary>A small picture of the climb: sea, cloud deck, blue, ozone, the Veil, the dark.</summary>
        static Texture2D LayersTexture()
        {
            const int W = 64, H = 96;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
            {
                float v = y / (H - 1f);
                Color c = v < 0.12f ? new Color(0.03f, 0.18f, 0.24f) : v < 0.25f ? new Color(0.85f, 0.85f, 0.9f)
                        : v < 0.55f ? Color.Lerp(new Color(0.35f, 0.6f, 0.95f), new Color(0.1f, 0.2f, 0.5f), (v - 0.25f) / 0.3f)
                        : v < 0.6f ? new Color(0.9f, 0.55f, 0.85f) : v < 0.7f ? new Color(0.06f, 0.08f, 0.25f) : new Color(0.01f, 0.01f, 0.04f);
                for (int x = 0; x < W; x++)
                {
                    var k = c;
                    if (v > 0.7f && ((x * 7 + y * 13) % 53) == 0) k = Color.white;            // stars
                    if (Mathf.Abs(x - W / 2) < 2 && v > 0.08f && v < 0.82f) k = new Color(1f, 0.6f, 0.25f);   // the climb
                    px[y * W + x] = k;
                }
            }
            t.SetPixels32(px); t.Apply();
            return t;
        }

        IEnumerator PlaceReturningWarlock()
        {
            if (!VeilTrip.ReturnToConsole) yield break;
            VeilTrip.ReturnToConsole = false;
            yield return null; yield return null;   // let Haven Isle place the warlock first
            var w = WarlockController.Current ? WarlockController.Current : FindAnyObjectByType<WarlockController>();
            if (w) w.Teleport(transform.TransformPoint(new Vector3(0, 0.4f, -1.6f)));
        }

        void Update()
        {
            if (screen) screen.SetColor("_BaseColor", Color.white * (goT >= 0 ? 1.6f + goT : 1.0f + Mathf.Sin(Time.time * 2.1f) * 0.08f));
            var w = WarlockController.Current;
            if (goT >= 0)
            {
                goT += Time.deltaTime;
                PlaceHud.Prompt = "Systems warm. The Rebethan's radio crackles…";
                if (goT > 1.0f) { goT = -1; VeilTrip.Enter(); }
                return;
            }
            if (w && w.Riding == null && Vector3.Distance(w.transform.position, transform.position) < 2.6f)
            {
                PlaceHud.Prompt = "E / X: fly the Rebethan through the Veil";
                if (WarlockInput.Interact) goT = 0;
            }
        }
    }
}
