using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Elsewhere
{
    /// <summary>
    /// One world on the Wander menu: a card with a picture and an activity name ("a drop on the Pale").
    /// Choosing the card goes straight into the world. How a world signs up: docs/wander/HOW-TO-REGISTER.md.
    /// </summary>
    public class WanderWorld
    {
        /// <summary>Short id, lower case, no spaces: "wend", "pale", "skate", "skate-lab", "car", "horse", "dragon", "space".
        /// Use the same id as the world's web card in preview/wander/worlds.js.</summary>
        public string Id;
        /// <summary>The big words on the card: the activity, such as "a rove on the Wend".</summary>
        public string Activity;
        /// <summary>One small line under it: what you do there.</summary>
        public string Blurb;
        /// <summary>The Unity scene to load (it must be in the build's scene list). Worlds that live on
        /// Haven Isle itself (the longship, the launch pad) use "Island" and an Arrive hook instead.</summary>
        public string Scene;
        /// <summary>Card picture: a Texture2D under any Resources folder, such as "Wander/Cards/pale".
        /// Left empty or missing, the menu paints a placeholder from Tint.</summary>
        public string Card;
        /// <summary>Two colours for the placeholder card (sky, ground).</summary>
        public Color TintTop = new Color(0.2f, 0.2f, 0.35f), TintBottom = new Color(0.05f, 0.05f, 0.1f);
        /// <summary>Called once the scene has loaded and finished its first frame, for worlds that need to
        /// put the player straight into the activity (board the longship, sit in the spaceship).
        /// The scene's own Start methods have already run when this is called.</summary>
        public Action Arrive;
        /// <summary>False while the world is still being built: the card shows "being built" and does nothing.</summary>
        public bool Playable => !string.IsNullOrEmpty(Scene) && Application.CanStreamedLevelBeLoaded(Scene);
    }

    /// <summary>
    /// The Wander launcher: a register of worlds, the jump into one, and the jump back to the menu.
    /// Every world uses the same back key: M on the keyboard, or hold Start on a controller.
    /// </summary>
    public static class Wander
    {
        public const string MenuScene = "Title";
        public const string IslandScene = "Island";
        /// <summary>The order the cards appear in. A world registered with an id not in this list goes at the end.</summary>
        public static readonly string[] Order = { "wend", "pale", "skate", "skate-lab", "car", "horse", "dragon", "space" };

        static readonly List<WanderWorld> worlds = new List<WanderWorld>();
        public static IReadOnlyList<WanderWorld> Worlds => worlds;

        /// <summary>The world the player chose on the menu, while they are in it (null on the island or the menu).</summary>
        public static WanderWorld Current { get; private set; }
        /// <summary>True while a world is loading or running because it was picked on the Wander menu
        /// (rather than reached on foot from Haven Isle).</summary>
        public static bool CameFromMenu => Current != null;

        /// <summary>Add a world, or replace the one with the same id (so a real world replaces its placeholder).
        /// Call it from a [RuntimeInitializeOnLoadMethod] in the world's own code.</summary>
        public static void Register(WanderWorld w)
        {
            if (w == null || string.IsNullOrEmpty(w.Id)) return;
            int at = worlds.FindIndex(x => x.Id == w.Id);
            if (at >= 0) worlds[at] = w; else worlds.Add(w);
            worlds.Sort((a, b) => Rank(a.Id).CompareTo(Rank(b.Id)));
        }

        static int Rank(string id) { int i = Array.IndexOf(Order, id); return i < 0 ? 100 : i; }

        public static WanderWorld Find(string id) => worlds.Find(x => x.Id == id);

        /// <summary>Go straight into a world.</summary>
        public static bool Go(WanderWorld w)
        {
            if (w == null || !w.Playable) return false;
            Current = w;
            WanderReturn.Ensure();
            SceneManager.LoadScene(w.Scene, LoadSceneMode.Single);
            return true;
        }

        /// <summary>The whole experience: Haven Isle on foot, with every portal where it always was.</summary>
        public static void GoHavenIsle()
        {
            Current = null;
            WanderReturn.Ensure();
            SceneManager.LoadScene(IslandScene, LoadSceneMode.Single);
        }

        /// <summary>Back to the Wander menu from anywhere. Worlds can call this from their own pause menu too.</summary>
        public static void ReturnToMenu()
        {
            Current = null;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            WanderMenu.OpenCardsOnLoad = true;
            if (Application.CanStreamedLevelBeLoaded(MenuScene)) SceneManager.LoadScene(MenuScene, LoadSceneMode.Single);
            else WanderMenu.ShowOverlay();   // no title scene in this build: show the menu over whatever is here
        }

        /// <summary>Raised just before the jump back to the menu, so a world can save or stop its music.</summary>
        public static event Action Leaving;
        internal static void RaiseLeaving() { try { Leaving?.Invoke(); } catch (Exception e) { Debug.LogException(e); } }
        internal static void ArriveDone(WanderWorld w)
        {
            if (w?.Arrive == null) return;
            try { w.Arrive(); } catch (Exception e) { Debug.LogException(e); }
        }
    }
}
