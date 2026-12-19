using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Elsewhere.Car
{
    /// <summary>
    /// Getting to the Braes and back. Like the skate planets there's no scene file: Enter makes an empty
    /// scene called "Braes" at runtime, builds the game in it and unloads Haven Isle. Home loads Haven Isle
    /// again and puts the warlock outside the garage door. The Wander card "car" goes straight in
    /// (registered here, so it replaces the placeholder card).
    /// </summary>
    public static class CarTrip
    {
        public const string SceneName = "Braes";
        public static bool ReturnToGarage;
        static bool busy;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            Wander.Register(new WanderWorld
            {
                Id = "car", Activity = CarTheme.Current.Activity,
                Blurb = CarTheme.Current.Tagline,
                Scene = Wander.IslandScene, Card = "Wander/Cards/car",
                TintTop = new Color(0.36f, 0.5f, 0.3f), TintBottom = new Color(0.06f, 0.08f, 0.1f),
                Arrive = () => Enter(false),
            });
            SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded;
        }

        static void Loaded(Scene s, LoadSceneMode mode)
        {
            if (s.name != Wander.IslandScene) return;
            var go = new GameObject("Garage door (car portal)");
            SceneManager.MoveGameObjectToScene(go, s);
            go.AddComponent<GarageDoor>();
        }

        public static bool InBraes => SceneManager.GetActiveScene().name == SceneName;

        public static void Enter(bool fromDoor)
        {
            if (busy || InBraes) return;
            busy = true;
            var runner = new GameObject("Braes trip").AddComponent<Runner>();
            Object.DontDestroyOnLoad(runner.gameObject);
            runner.StartCoroutine(Go(runner, fromDoor));
        }

        static IEnumerator Go(Runner runner, bool fromDoor)
        {
            var old = SceneManager.GetActiveScene();
            var scene = SceneManager.CreateScene(SceneName);
            SceneManager.SetActiveScene(scene);
            foreach (var go in old.GetRootGameObjects()) go.SetActive(false);   // never two cameras in one frame
            var root = new GameObject("The Braes");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<CarGame>().fromDoor = fromDoor;
            Cursor.lockState = CursorLockMode.None;
            yield return SceneManager.UnloadSceneAsync(old);
            busy = false;
            Object.Destroy(runner.gameObject);
        }

        /// <summary>Back through the portal: Haven Isle, warlock outside the garage door.</summary>
        public static void Home()
        {
            ReturnToGarage = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene(Wander.IslandScene, LoadSceneMode.Single);
        }

        class Runner : MonoBehaviour { }
    }

    /// <summary>
    /// The garage door on Haven Isle (the web garage sits "off the boat shed, by the water"): a stone
    /// and timber garage front on the shore behind the longship jetty, the next add-on past the board
    /// shed, with a ribbed roller door that glows with the portal's colours at its foot. E / X by the door:
    /// it rolls up and you're through to the garage.
    /// </summary>
    [DefaultExecutionOrder(100)]   // after WarlockController, which clears the prompt each frame
    public class GarageDoor : MonoBehaviour
    {
        Transform door, swirl;
        Material swirlMat;
        float goT = -1;

        IEnumerator Start()
        {
            float wait = 0;
            while (!Longship.JettyReady && wait < 5) { wait += Time.deltaTime; yield return null; }
            if (!Longship.JettyReady) yield break;
            // On the shore behind the jetty's root, past the board shed on the side away from the bell (agreed
            // with the skate thread: the car garage is the next add-on along from the board shed).
            Vector3 spot = Vector3.zero; bool found = false;
            for (float r = Longship.JettyStart - 6; r > Longship.JettyStart - 40 && !found; r -= 1.5f)
            {
                var p = Longship.OnJetty(r, -26, 0);
                float g = HavenIsle.HeightUnity(p.x, p.z);
                if (g > HavenIsle.SeaLevel + 0.4f) { spot = new Vector3(p.x, g, p.z); found = true; }
            }
            if (!found) yield break;
            Vector3 side = Longship.OnJetty(0, 1, 0) - Longship.OnJetty(0, 0, 0); side.y = 0;
            transform.position = spot;
            transform.rotation = Quaternion.LookRotation(side.normalized, Vector3.up);   // the door faces back toward the jetty
            BuildFront();
            StartCoroutine(PlaceReturningWarlock());
        }

        void BuildFront()
        {
            var t = CarTheme.Current;
            // stone walls and a slate roof: a short garage, deep enough to read as a building
            var walls = new MeshBuilder();
            walls.Slab(-3.6f, 3.6f, -5f, 0.4f, -0.8f, 0.12f);                 // floor, sunk into the slope
            walls.Slab(-3.6f, -2.9f, -5f, 0.4f, 0.12f, 3.6f);                 // side walls
            walls.Slab(2.9f, 3.6f, -5f, 0.4f, 0.12f, 3.6f);
            walls.Slab(-3.6f, 3.6f, -5f, -4.4f, 0.12f, 3.6f);                 // back wall
            walls.Slab(-2.9f, 2.9f, -0.2f, 0.4f, 3.0f, 3.6f);                 // lintel wall over the door
            Build.Solid(transform, "Garage walls", walls, "stone");
            var roof = new MeshBuilder();
            roof.GableRoof(-3.7f, 3.7f, -5.1f, 0.5f, 3.6f, 1.4f, 0.35f, false);
            Build.Solid(transform, "Garage roof", roof, "slate");
            var trim = new MeshBuilder();
            trim.Beam(new Vector3(-2.95f, 0.12f, 0.45f), new Vector3(-2.95f, 3.05f, 0.45f), 0.24f, 0.2f);
            trim.Beam(new Vector3(2.95f, 0.12f, 0.45f), new Vector3(2.95f, 3.05f, 0.45f), 0.24f, 0.2f);
            trim.Beam(new Vector3(-3.1f, 3.05f, 0.45f), new Vector3(3.1f, 3.05f, 0.45f), 0.26f, 0.26f);
            Build.Soft(transform, "Garage door frame", trim, "darkwood", "door frame trim against the walls");

            // the roller door: ribbed steel, rolls up into the lintel
            door = new GameObject("Roller door").transform; door.SetParent(transform, false);
            door.localPosition = new Vector3(0, 0.12f, 0.15f);
            var ribs = new CarMesh();
            for (int i = 0; i < 12; i++) ribs.At(new Vector3(0, 0.12f + i * 0.24f, 0)).Box(5.8f, 0.22f, 0.08f);
            var doorGo = ribs.Make(door, "Door ribs", CarArt.Lit(CarTheme.Hex(t.ShellDoor), 0.45f, 0.6f));
            doorGo.AddComponent<Passable>().why = "the roller door (you go through it by the portal, not by walking)";

            // the portal glow along the door's foot, a swirl seen through the gap as it lifts
            var m = new CarMesh();
            const int seg = 40, rings = 5;
            Color a = CarTheme.Hex(t.PortalA), b = CarTheme.Hex(t.PortalB);
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < seg; s++)
                {
                    float r0 = 1.4f * r / rings, r1 = 1.4f * (r + 1) / rings;
                    float a0 = s * Mathf.PI * 2 / seg, a1 = (s + 1) * Mathf.PI * 2 / seg;
                    Color col = Mathf.Repeat(s / (float)seg * 3 + r * 0.37f, 1) < 0.5f ? a : b;
                    col *= 0.45f + 0.55f * r / rings;
                    var p00 = new Vector3(Mathf.Cos(a0) * r0, Mathf.Sin(a0) * r0, 0); var p01 = new Vector3(Mathf.Cos(a1) * r0, Mathf.Sin(a1) * r0, 0);
                    var p10 = new Vector3(Mathf.Cos(a0) * r1, Mathf.Sin(a0) * r1, 0); var p11 = new Vector3(Mathf.Cos(a1) * r1, Mathf.Sin(a1) * r1, 0);
                    m.Paint(col); m.Tri(p00, p10, p11); m.Tri(p00, p11, p01);
                }
            swirlMat = CarArt.Fx(0, Color.white, 1.3f, true);
            var sg = m.Make(transform, "Portal swirl", swirlMat, false);
            sg.AddComponent<Passable>().why = "a portal of light";
            swirl = sg.transform;
            swirl.localPosition = new Vector3(0, 1.5f, -1.2f);
            swirl.localRotation = Quaternion.Euler(0, 180, 0);

            // a sign over the door, and lamps either side
            var sign = new GameObject("Sign").AddComponent<TextMesh>();
            sign.transform.SetParent(transform, false);
            sign.transform.localPosition = new Vector3(0, 3.3f, 0.62f);
            sign.transform.localRotation = Quaternion.Euler(0, 180, 0);
            sign.text = "THE BRAES"; sign.anchor = TextAnchor.MiddleCenter; sign.characterSize = 0.07f; sign.fontSize = 64;
            sign.color = CarTheme.Hex(t.SignBoard);
            Build.PointLight(transform, "Garage lamp L", new Vector3(-3.3f, 2.6f, 1.0f), CarTheme.Hex(t.ShellLight), 8f, 1.4f, true);
            Build.PointLight(transform, "Garage lamp R", new Vector3(3.3f, 2.6f, 1.0f), CarTheme.Hex(t.ShellLight), 8f, 1.4f, false);
            Build.PointLight(transform, "Portal glow", new Vector3(0, 0.6f, 1.2f), a, 5f, 1.0f, false);
        }

        IEnumerator PlaceReturningWarlock()
        {
            if (!CarTrip.ReturnToGarage) yield break;
            CarTrip.ReturnToGarage = false;
            yield return null; yield return null;   // let Haven Isle place the warlock first
            var w = WarlockController.Current ? WarlockController.Current : FindFirstObjectByType<WarlockController>();
            if (w) w.Teleport(transform.TransformPoint(new Vector3(0, 0.4f, 3.6f)));
        }

        float lift;

        void Update()
        {
            if (!door) return;
            swirl.Rotate(0, 0, (goT >= 0 ? 300 + goT * 700 : 30) * Time.deltaTime, Space.Self);
            swirlMat.SetFloat("_Intensity", goT >= 0 ? 1.3f + goT * 2.5f : 1.1f + Mathf.Sin(Time.time * 2) * 0.15f);
            float want = goT >= 0 ? 1 : 0.06f;                         // the door sits just off the ground, glowing underneath
            lift = Mathf.MoveTowards(lift, want, Time.deltaTime * (goT >= 0 ? 1.1f : 0.5f));
            door.localScale = new Vector3(1, 1 - lift * 0.92f, 1);
            door.localPosition = new Vector3(0, 0.12f + lift * 2.7f, 0.15f);
            var w = WarlockController.Current;
            if (goT >= 0)
            {
                goT += Time.deltaTime;
                PlaceHud.Prompt = "The door rolls up. The portal is waiting…";
                if (goT > 1.3f) { goT = -1; CarTrip.Enter(true); }
                return;
            }
            if (w && w.Riding == null && Vector3.Distance(w.transform.position, transform.TransformPoint(new Vector3(0, 0, 1.2f))) < 3.4f)
            {
                PlaceHud.Prompt = "E / X: open the garage (to the Braes)";
                if (WarlockInput.Interact) goT = 0;
            }
        }
    }
}
