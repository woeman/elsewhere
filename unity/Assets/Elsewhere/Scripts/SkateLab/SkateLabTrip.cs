using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Elsewhere.Skate;

namespace Elsewhere.SkateLab
{
    /// <summary>
    /// Getting to Skate Lab and back. Like the Orrery there's no scene file: Enter makes an empty scene called
    /// "SkateLab" at runtime, builds the plaza in it and unloads Haven Isle. Home loads Haven Isle again and
    /// puts the warlock in the board shed by Skate Lab's door. The Wander card "skate-lab" goes straight in
    /// (registered here, the same id as the web card in preview/wander/worlds.js).
    /// </summary>
    public static class SkateLabTrip
    {
        public const string SceneName = "SkateLab";
        public static bool ReturnToDoor;
        static bool busy;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            Wander.Register(new WanderWorld
            {
                Id = "skate-lab", Activity = "a session at Skate Lab",
                Blurb = "Skate with the Commuter through a concrete plaza of rails and quarter pipes.",
                Scene = Wander.IslandScene, Card = "Wander/Cards/skate-lab",
                TintTop = new Color(0.62f, 0.68f, 0.6f), TintBottom = new Color(0.16f, 0.2f, 0.17f),
                Arrive = () => Enter(false),
            });
            SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded;
        }

        static void Loaded(Scene s, LoadSceneMode mode)
        {
            if (s.name != Wander.IslandScene) return;
            var go = new GameObject("Skate Lab door (board shed)");
            SceneManager.MoveGameObjectToScene(go, s);
            go.AddComponent<SkateLabDoor>();
        }

        public static bool InLab => SceneManager.GetActiveScene().name == SceneName;

        public static void Enter(bool fromDoor)
        {
            if (busy || InLab) return;
            busy = true;
            var runner = new GameObject("Skate Lab trip").AddComponent<Runner>();
            Object.DontDestroyOnLoad(runner.gameObject);
            runner.StartCoroutine(Go(runner, fromDoor));
        }

        static IEnumerator Go(Runner runner, bool fromDoor)
        {
            var old = SceneManager.GetActiveScene();
            var scene = SceneManager.CreateScene(SceneName);
            SceneManager.SetActiveScene(scene);
            foreach (var go in old.GetRootGameObjects()) go.SetActive(false);   // never two cameras in one frame
            var root = new GameObject("Skate Lab");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<SkateLabGame>().fromDoor = fromDoor;
            Cursor.lockState = CursorLockMode.None;
            yield return SceneManager.UnloadSceneAsync(old);
            busy = false;
            Object.Destroy(runner.gameObject);
        }

        /// <summary>Back through the door: Haven Isle, warlock in the board shed.</summary>
        public static void Home()
        {
            ReturnToDoor = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene(Wander.IslandScene, LoadSceneMode.Single);
        }

        class Runner : MonoBehaviour { }
    }

    /// <summary>
    /// Skate Lab's way in on Haven Isle: a concrete doorway on the right of the board shed's back wall (the
    /// Orrery's swirling portal is on the left). Grey shimmer in a concrete frame, a lime coping stripe along
    /// the sill like the plaza's main ledge, and a small sign. E / X by the door: through to Skate Lab.
    /// </summary>
    [DefaultExecutionOrder(101)]   // after WarlockController (clears the prompt) and SkateShed (100)
    public class SkateLabDoor : MonoBehaviour
    {
        static readonly Vector3 Spot = new Vector3(1.4f, 0, -2.42f);   // shed-local, on the back wall
        Transform shimmer, centre;
        Material shimmerMat;
        SkateShed shed;
        float goT = -1;

        IEnumerator Start()
        {
            float wait = 0;
            while ((shed == null || !shed.Built) && wait < 8)
            {
                shed = FindFirstObjectByType<SkateShed>();
                wait += Time.deltaTime; yield return null;
            }
            if (shed == null || !shed.Built) yield break;   // no shed on this island: no door
            transform.SetParent(shed.transform, false);
            transform.localPosition = Spot;
            transform.localRotation = Quaternion.identity;
            BuildDoor();
            centre = new GameObject("Door centre").transform;
            centre.SetParent(transform, false);
            centre.localPosition = new Vector3(0, 1.4f, 0.05f);
            shed.otherDoor = centre;
            StartCoroutine(PlaceReturningWarlock());
        }

        void BuildDoor()
        {
            // Frame: two posts and a lintel of plain concrete, a sill with the lime coping.
            var frame = new MeshBuilder();
            frame.Slab(-0.85f, -0.62f, -0.05f, 0.12f, 0.15f, 2.45f);
            frame.Slab(0.62f, 0.85f, -0.05f, 0.12f, 0.15f, 2.45f);
            frame.Slab(-0.85f, 0.85f, -0.05f, 0.14f, 2.25f, 2.55f);
            frame.Slab(-0.85f, 0.85f, -0.05f, 0.3f, 0.15f, 0.3f);
            Build.Soft(transform, "Skate Lab door frame", frame, "stone", "a concrete door frame flat to the shed wall");

            var strip = new SkateMesh();
            strip.Paint(SkateLabArt.LedgeCoping, 0.8f);
            strip.Quad(new Vector3(-0.85f, 0.305f, 0.3f), new Vector3(0.85f, 0.305f, 0.3f), new Vector3(0.85f, 0.305f, 0.24f), new Vector3(-0.85f, 0.305f, 0.24f));
            strip.Quad(new Vector3(-0.85f, 0.3f, 0.305f), new Vector3(0.85f, 0.3f, 0.305f), new Vector3(0.85f, 0.24f, 0.305f), new Vector3(-0.85f, 0.24f, 0.305f));
            var sg = strip.Make(transform, "Coping stripe", SkateArt.Lit(0.4f, 1.4f, true));
            sg.AddComponent<Passable>().why = "a painted stripe";

            // The shimmer: soft grey-green bands that drift upward, like heat off concrete.
            var m = new SkateMesh();
            Color a = SkateTheme.Hex("#a5a899"), b = SkateTheme.Hex("#dcf96a"), c = SkateTheme.Hex("#6f8272");
            const int bands = 10;
            for (int i = 0; i < bands; i++)
            {
                float y0 = 0.32f + 1.93f * i / bands, y1 = 0.32f + 1.93f * (i + 1) / bands;
                Color col = i % 3 == 0 ? b : i % 3 == 1 ? a : c;
                m.Tri(new Vector3(-0.62f, y0, 0), new Vector3(0.62f, y0, 0), new Vector3(0.62f, y1, 0), col, 0.5f + 0.05f * i);
                m.Tri(new Vector3(-0.62f, y0, 0), new Vector3(0.62f, y1, 0), new Vector3(-0.62f, y1, 0), col, 0.5f + 0.05f * i);
            }
            shimmerMat = SkateArt.Fx(0, Color.white, 0.9f);
            var go = m.Make(transform, "Door shimmer", shimmerMat);
            go.AddComponent<Passable>().why = "a doorway of light";
            shimmer = go.transform;
            shimmer.localPosition = new Vector3(0, 0, 0.04f);

            var sign = Build.Font(new GameObject("Sign").AddComponent<TextMesh>());
            sign.transform.SetParent(transform, false);
            sign.transform.localPosition = new Vector3(0, 2.4f, 0.16f);
            sign.transform.localRotation = Quaternion.Euler(0, 180, 0);
            sign.text = "SKATE LAB"; sign.anchor = TextAnchor.MiddleCenter; sign.characterSize = 0.045f; sign.fontSize = 64;
            sign.color = SkateTheme.Hex("#2a332d");
            Build.PointLight(transform, "Door glow", new Vector3(0, 1.3f, 0.9f), SkateTheme.Hex("#dcf96a"), 4.5f, 0.7f, false);
        }

        IEnumerator PlaceReturningWarlock()
        {
            if (!SkateLabTrip.ReturnToDoor) yield break;
            SkateLabTrip.ReturnToDoor = false;
            yield return null; yield return null;   // let Haven Isle place the warlock first
            var w = WarlockController.Current ? WarlockController.Current : FindFirstObjectByType<WarlockController>();
            if (w) w.Teleport(transform.TransformPoint(new Vector3(0, 0.4f, 2.2f)));
        }

        void Update()
        {
            if (!shimmer || !centre) return;
            float pulse = goT >= 0 ? 0.9f + goT * 3 : 0.75f + Mathf.Sin(Time.time * 1.7f) * 0.15f;
            shimmerMat.SetFloat("_Intensity", pulse);
            shimmer.localScale = new Vector3(1, 1 + (goT >= 0 ? goT * 0.04f : Mathf.Sin(Time.time * 3.1f) * 0.01f), 1);
            var w = WarlockController.Current;
            if (goT >= 0)
            {
                goT += Time.deltaTime;
                PlaceHud.Prompt = "Through the door…";
                if (goT > 0.9f) { goT = -1; SkateLabTrip.Enter(true); }
                return;
            }
            if (!w || w.Riding != null) return;
            float near = Vector3.Distance(w.transform.position, centre.position);
            float other = shed && shed.Built ? Vector3.Distance(w.transform.position, shed.transform.TransformPoint(SkateShed.PortalSpot)) : 99;
            if (near < 3.0f && near < other)
            {
                PlaceHud.Prompt = "E / X: through the door (to Skate Lab)";
                if (WarlockInput.Interact) goT = 0;
            }
        }
    }
}
