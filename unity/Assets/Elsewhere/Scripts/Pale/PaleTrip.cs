using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Elsewhere.Pale
{
    /// <summary>
    /// Getting to the Pale and back. The Pale needs no scene file: Enter makes an empty scene called
    /// "Pale" at runtime, builds the game in it and unloads Haven Isle. Home loads Haven Isle again and
    /// puts the warlock on the floating saucer pad. The Wander card "pale" opens Haven Isle and goes
    /// straight in (registered here, so it replaces the placeholder card).
    /// </summary>
    public static class PaleTrip
    {
        public const string SceneName = "Pale";
        /// <summary>Set while coming home from the Pale, so the pad puts the warlock beside it.</summary>
        public static bool ReturnToPad;
        static bool busy;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            Wander.Register(new WanderWorld
            {
                Id = "pale", Activity = "a drop on the Pale",
                Blurb = "Fall from the saucer and ski the white slope to the bottom of the world.",
                Scene = Wander.IslandScene, Card = "Wander/Cards/pale",
                TintTop = new Color(0.85f, 0.88f, 0.95f), TintBottom = new Color(0.35f, 0.4f, 0.55f),
                Arrive = () => Enter(false),
            });
        }

        public static bool InPale => SceneManager.GetActiveScene().name == SceneName;

        /// <summary>Leave Haven Isle for the Pale. fromPad skips the title card (you boarded the saucer).</summary>
        public static void Enter(bool fromPad)
        {
            if (busy || InPale) return;
            busy = true;
            var runner = new GameObject("Pale trip").AddComponent<Runner>();
            Object.DontDestroyOnLoad(runner.gameObject);
            runner.StartCoroutine(Go(runner, fromPad));
        }

        static IEnumerator Go(Runner runner, bool fromPad)
        {
            var old = SceneManager.GetActiveScene();
            var pale = SceneManager.CreateScene(SceneName);
            SceneManager.SetActiveScene(pale);
            // Haven Isle's camera and listener go with its scene; switch off its objects first so two
            // cameras never draw the same frame.
            foreach (var go in old.GetRootGameObjects()) go.SetActive(false);
            var root = new GameObject("The Pale");
            SceneManager.MoveGameObjectToScene(root, pale);
            var game = root.AddComponent<PaleGame>();
            game.fromPad = fromPad;
            Cursor.lockState = CursorLockMode.None;
            yield return SceneManager.UnloadSceneAsync(old);
            busy = false;
            Object.Destroy(runner.gameObject);
        }

        /// <summary>Fly home: Haven Isle again, warlock on the saucer pad.</summary>
        public static void Home()
        {
            ReturnToPad = true;
            SceneManager.LoadScene(Wander.IslandScene, LoadSceneMode.Single);
        }

        class Runner : MonoBehaviour { }
    }
}
