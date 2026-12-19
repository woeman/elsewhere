using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Elsewhere.Welkin
{
    /// <summary>
    /// Getting to the Welkin and back. Like the Pale, the Welkin needs no scene file: Enter makes an empty
    /// scene called "Welkin" at runtime, builds the world in it and unloads Haven Isle. Two ways in:
    /// the Wander card "dragon" (registered here, so it replaces the placeholder), or on foot, by blowing
    /// the dragon horn at the twin peak lookout. Landing goes back to Haven Isle beside the horn.
    /// </summary>
    public static class WelkinTrip
    {
        public const string SceneName = "Welkin";
        /// <summary>Set while flying home, so the horn puts the warlock beside it.</summary>
        public static bool ReturnToHorn;
        static bool busy;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            Wander.Register(new WanderWorld
            {
                Id = "dragon", Activity = "a soar on the Welkin",
                Blurb = "Ride the dragon up through the grey and out over the Fleece, to where the sky runs thin.",
                Scene = Wander.IslandScene, Card = "Wander/Cards/dragon",
                TintTop = new Color(0.55f, 0.75f, 0.95f), TintBottom = new Color(0.75f, 0.8f, 0.88f),
                Arrive = () => Enter(false),
            });
            SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded;
        }

        static void Loaded(Scene s, LoadSceneMode mode)
        {
            if (s.name != Wander.IslandScene) return;
            var go = new GameObject("Dragon horn");
            SceneManager.MoveGameObjectToScene(go, s);
            go.AddComponent<DragonHorn>();
        }

        public static bool InWelkin => SceneManager.GetActiveScene().name == SceneName;

        /// <summary>Leave Haven Isle for the Welkin. fromHorn skips the title card (you called the dragon).</summary>
        public static void Enter(bool fromHorn)
        {
            if (busy || InWelkin) return;
            busy = true;
            var runner = new GameObject("Welkin trip").AddComponent<Runner>();
            Object.DontDestroyOnLoad(runner.gameObject);
            runner.StartCoroutine(Go(runner, fromHorn));
        }

        static IEnumerator Go(Runner runner, bool fromHorn)
        {
            var old = SceneManager.GetActiveScene();
            var sky = SceneManager.CreateScene(SceneName);
            SceneManager.SetActiveScene(sky);
            foreach (var go in old.GetRootGameObjects()) go.SetActive(false);   // never two cameras in one frame
            var root = new GameObject("The Welkin");
            SceneManager.MoveGameObjectToScene(root, sky);
            var game = root.AddComponent<WelkinGame>();
            game.fromHorn = fromHorn;
            Cursor.lockState = CursorLockMode.None;
            yield return SceneManager.UnloadSceneAsync(old);
            busy = false;
            Object.Destroy(runner.gameObject);
        }

        /// <summary>Land: Haven Isle again, warlock beside the dragon horn.</summary>
        public static void Home()
        {
            ReturnToHorn = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene(Wander.IslandScene, LoadSceneMode.Single);
        }

        class Runner : MonoBehaviour { }
    }

    /// <summary>
    /// A brass dragon horn on a post inside the twin peak lookout's stone ring, across from the telescope.
    /// E / X blows it: a long call, the dragon answers with a roar, and you're away to the Welkin.
    /// </summary>
    [DefaultExecutionOrder(100)]   // after WarlockController, which clears the prompt each frame
    public class DragonHorn : MonoBehaviour
    {
        public const float X3 = 37.8f, Z3 = -129.2f;   // island file coordinates (inside the lookout ring)
        float blowT = -1f;
        Transform horn;
        AudioSource voice;

        void Start()
        {
            float g = HavenIsle.Height(X3, Z3);
            transform.position = Build.U(X3, g, Z3);
            var post = new MeshBuilder();
            post.Tapered(new Vector3(0, -0.3f, 0), 0.12f, 0.09f, 1.45f, 8);
            post.Cylinder(new Vector3(0, 1.1f, 0), 0.16f, 0.08f, 10);
            Build.Soft(transform, "Horn post", post, "darkwood", "a slim post; walk round it");
            // The horn: a brass cone that curls up from the mouthpiece to a wide bell, facing the sea.
            horn = new GameObject("Horn").transform;
            horn.SetParent(transform, false);
            horn.localPosition = new Vector3(0, 1.25f, 0);
            horn.localRotation = Quaternion.Euler(0, 160f, 0);
            var mb = new MeshBuilder();
            const int segs = 9;
            for (int i = 0; i < segs; i++)
            {
                float t0 = i / (float)segs, t1 = (i + 1) / (float)segs;
                Vector3 a = Curl(t0), b = Curl(t1);
                float r0 = Mathf.Lerp(0.03f, 0.2f, t0 * t0), r1 = Mathf.Lerp(0.03f, 0.2f, t1 * t1);
                mb.Lathe(a, Quaternion.FromToRotation(Vector3.up, b - a), Vector3.one, new[] { new Vector2(r0, 0), new Vector2(r1, (b - a).magnitude) }, 12);
            }
            Build.Soft(horn, "Brass horn", mb, "gold", "a horn on a post");
            voice = gameObject.AddComponent<AudioSource>();
            voice.spatialBlend = 0.6f; voice.playOnAwake = false;
            StartCoroutine(PlaceReturningWarlock());
        }

        static Vector3 Curl(float t) => new Vector3(0, Mathf.Sin(t * 1.9f) * 0.35f, -0.25f + t * 0.95f);

        IEnumerator PlaceReturningWarlock()
        {
            if (!WelkinTrip.ReturnToHorn) yield break;
            WelkinTrip.ReturnToHorn = false;
            yield return null; yield return null;   // let Haven Isle place the warlock first
            var w = WarlockController.Current ? WarlockController.Current : FindFirstObjectByType<WarlockController>();
            if (w) w.Teleport(transform.position + new Vector3(-1.6f, 0.3f, 0.8f));
        }

        void Update()
        {
            var w = WarlockController.Current;
            if (blowT >= 0f)
            {
                blowT += Time.deltaTime;
                horn.localScale = Vector3.one * (1f + Mathf.Sin(blowT * 30f) * 0.02f * Mathf.Clamp01(2f - blowT));
                PlaceHud.Prompt = blowT < 1.6f ? "The horn's call rolls out over the sea…" : "A roar answers from the clouds.";
                if (blowT > 3.2f) { blowT = -1f; WelkinTrip.Enter(true); }
                return;
            }
            if (w && w.Riding == null && Vector3.Distance(w.transform.position, transform.position) < 3.2f)
            {
                PlaceHud.Prompt = "E / X: blow the dragon horn (a soar on the Welkin)";
                if (WarlockInput.Interact)
                {
                    blowT = 0f;
                    voice.PlayOneShot(HornCall(AudioSettings.outputSampleRate));
                }
            }
        }

        /// <summary>A low brass call with a rising swell, made in code.</summary>
        static AudioClip HornCall(int sr)
        {
            int n = (int)(sr * 2.6f);
            var d = new float[n];
            double ph = 0;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)sr;
                double hz = 98 + 12 * System.Math.Min(1, t / 0.35) + System.Math.Sin(t * 5.5 * 6.283) * 1.5 * System.Math.Min(1, t);
                ph += hz / sr;
                float env = (float)(System.Math.Min(1, t / 0.25) * System.Math.Min(1, (2.6 - t) / 0.6));
                double s = 0;
                for (int k = 1; k <= 7; k++) s += System.Math.Sin(ph * k * 6.283) / k * (k == 1 ? 1 : 0.7 * System.Math.Min(1, t * 2));
                d[i] = (float)System.Math.Tanh(s * 0.9) * env * 0.45f;
            }
            var clip = AudioClip.Create("Dragon horn", n, 1, sr, false);
            clip.SetData(d, 0);
            return clip;
        }
    }
}
