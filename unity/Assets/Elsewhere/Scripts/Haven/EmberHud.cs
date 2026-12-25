using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Elsewhere
{
    /// <summary>
    /// The hearth quest wherever the warlock is. Lives for the whole run: when he arrives in a world that still has an
    /// ember in it, a small note says what to do there; when the ember is found, a panel says so and what it gives him.
    /// Drawn over each world's own screen; takes no buttons.
    /// </summary>
    public class EmberHud : MonoBehaviour
    {
        const float NoteFor = 25f, FoundFor = 11f;
        static EmberHud me;
        Embers.Ember here, found;
        float noteUntil, foundAt = -99f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (me) return;
            var go = new GameObject("Hearth quest");
            DontDestroyOnLoad(go);
            me = go.AddComponent<EmberHud>();
        }

        void OnEnable()
        {
            SceneManager.activeSceneChanged += Moved;
            SeaRealms.Entered += Sailed;
            Embers.Found += Got;
        }
        void OnDisable()
        {
            SceneManager.activeSceneChanged -= Moved;
            SeaRealms.Entered -= Sailed;
            Embers.Found -= Got;
        }

        static string WorldOf(string scene)
        {
            switch (scene)
            {
                case Pale.PaleTrip.SceneName: return "pale";
                case Skate.SkateTrip.SceneName: return "skate";
                case Car.CarTrip.SceneName: return "car";
                case Fray.FrayTrip.SceneName: return "horse";
                case Welkin.WelkinTrip.SceneName: return "dragon";
                case Veil.VeilTrip.SceneName: return "space";
                default: return "";
            }
        }

        void Moved(Scene from, Scene to) => Arrive(WorldOf(to.name));
        void Sailed(SeaRealm r) => Arrive(r != null && r == WendRove.Realm ? "wend" : "");   // the Wend is a sea of the island's own scene

        void Arrive(string world)
        {
            here = Embers.Of(world);
            noteUntil = Time.unscaledTime + NoteFor;
        }

        void Got(Embers.Ember e)
        {
            found = e;
            foundAt = Time.unscaledTime;
            if (WarlockController.Current) WarlockController.Current.TakeGifts();
            var cam = Camera.main;
            if (cam) Sfx.Play("charge", cam.transform.position, 0.6f, 1.3f);
            Debug.Log("Elsewhere: ember found in " + e.Place + ", gift: " + e.Gift);
        }

        void OnGUI()
        {
            float age = Time.unscaledTime - foundAt;
            bool showFound = found != null && age < FoundFor;
            bool showNote = !showFound && here != null && Time.unscaledTime < noteUntil && !Embers.Has(here.World) && !WanderMenu.OverlayOpen;
            if (!showFound && !showNote) return;
            GUI.depth = -50;
            HavenUi.Begin();
            if (showFound)
            {
                string next = !Embers.Begun ? "It's warm. Vesper Grange, at the castle, may know what it is."
                    : Journal.EmberCount == Embers.All.Length ? "That's all seven. Take them to the hearth in the feasting hall."
                    : Journal.EmberCount + " of " + Embers.All.Length + " found. Lay it in the hearth in the feasting hall.";
                string text = found.Gift + ". " + found.GiftAbout;
                const float wide = 640f;
                float tall = HavenUi.Tall(text, 18, wide - 60f), x = HavenUi.W * 0.5f - wide * 0.5f, y = 250f;
                HavenUi.Panel(new Rect(x, y, wide, tall + 108f));
                HavenUi.Text(new Rect(x + 30f, y + 14f, wide - 60f, 34f), "An ember of the hearth", 24, HavenUi.Gold, true, TextAnchor.UpperCenter);
                HavenUi.Text(new Rect(x + 30f, y + 52f, wide - 60f, tall + 4f), text, 18, HavenUi.Paper, false, TextAnchor.UpperCenter);
                HavenUi.Text(new Rect(x + 30f, y + 68f + tall, wide - 60f, 24f), next, 15, HavenUi.Dim, false, TextAnchor.UpperCenter);
            }
            else
            {
                const float wide = 330f;
                float tall = HavenUi.Tall(here.Deed, 16, wide - 36f);
                HavenUi.Panel(new Rect(16f, 250f, wide, tall + 50f));
                HavenUi.Text(new Rect(34f, 260f, wide - 36f, 24f), "There's an ember here", 16, HavenUi.Gold, true);
                HavenUi.Text(new Rect(34f, 284f, wide - 36f, tall + 4f), here.Deed, 16, HavenUi.Paper);
            }
            HavenUi.End();
        }
    }
}
