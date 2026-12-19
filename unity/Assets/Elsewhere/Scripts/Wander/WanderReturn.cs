using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Elsewhere
{
    /// <summary>
    /// Lives for the whole run (made on first use, kept across scenes). In every world and on Haven Isle:
    /// M on the keyboard, or holding Start on a controller for half a second, jumps back to the Wander menu.
    /// It also runs a world's Arrive hook once the world's scene has finished its first frame,
    /// and shows a small "back to Wander" hint for a few seconds after arriving.
    /// </summary>
    public class WanderReturn : MonoBehaviour
    {
        public const float HoldStart = 0.5f;
        public const string Hint = "M / hold Start: back to Wander";

        static WanderReturn me;
        float startHeld, hintUntil;
        GUIStyle hintStyle;

        public static void Ensure()
        {
            if (me) return;
            var go = new GameObject("Wander (back key)");
            DontDestroyOnLoad(go);
            me = go.AddComponent<WanderReturn>();
        }

        // Present from the very first scene, so the back key works even when Play starts on the island.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() => Ensure();

        void OnEnable() { SceneManager.sceneLoaded += Loaded; }
        void OnDisable() { SceneManager.sceneLoaded -= Loaded; }

        void Loaded(Scene s, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single || s.name == Wander.MenuScene) return;
            hintUntil = Time.unscaledTime + 6f;
            var w = Wander.Current;
            if (w != null && w.Scene == s.name && w.Arrive != null) StartCoroutine(ArriveSoon(w));
        }

        IEnumerator ArriveSoon(WanderWorld w)
        {
            yield return null;   // let the scene's Start methods build the world first
            yield return null;
            if (Wander.Current == w) Wander.ArriveDone(w);
        }

        void Update()
        {
            if (SceneManager.GetActiveScene().name == Wander.MenuScene || WanderMenu.OverlayOpen) { startHeld = 0f; return; }
            bool back = false;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && kb.mKey.wasPressedThisFrame) back = true;
            var pad = Gamepad.current;
            if (pad != null && pad.startButton.isPressed)
            {
                startHeld += Time.unscaledDeltaTime;
                if (startHeld >= HoldStart) back = true;
            }
            else startHeld = 0f;
#else
            if (Input.GetKeyDown(KeyCode.M)) back = true;
#endif
            if (!back) return;
            startHeld = -999f;   // don't fire again until Start is let go
            Wander.RaiseLeaving();
            Wander.ReturnToMenu();
        }

        void OnGUI()
        {
            if (SceneManager.GetActiveScene().name == Wander.MenuScene || WanderMenu.OverlayOpen) return;
            float t = hintUntil - Time.unscaledTime;
            bool holding = startHeld > 0.08f;
            if (t <= 0f && !holding) return;
            if (hintStyle == null)
                hintStyle = new GUIStyle(GUI.skin.box) { fontSize = 15, alignment = TextAnchor.MiddleCenter };
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, holding ? 1f : Mathf.Clamp01(t));
            string text = holding ? "Back to Wander… " + Mathf.RoundToInt(100f * Mathf.Clamp01(startHeld / HoldStart)) + "%" : Hint;
            GUI.Box(new Rect(Screen.width - 300, Screen.height - 46, 288, 34), text, hintStyle);
            GUI.color = old;
        }
    }
}
