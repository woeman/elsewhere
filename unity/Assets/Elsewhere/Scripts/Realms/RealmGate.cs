using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Elsewhere
{
    /// <summary>What a realm tells the gateway once it is built: where the warlock arrives, where the way home is, and its air.</summary>
    public class RealmSite
    {
        /// <summary>Where the warlock appears (Unity coordinates) and which way he faces (yaw in degrees, 0 = +z).</summary>
        public Vector3 Arrive;
        public float ArriveYaw;
        /// <summary>The way home: walk within ReturnRadius of this point and you are back in the great hall.</summary>
        public Vector3 Return;
        public float ReturnRadius = 2.2f;
        /// <summary>Fog, sky, light. A Unity scene realm leaves HasAir false and brings its own lighting.</summary>
        public bool HasAir = true;
        public Color Fog = Color.grey, Sky = Color.grey, Ambient = Color.grey, SunColour = Color.white;
        public float FogDensity = 0.01f, SunIntensity = 1f;
        public Vector3 SunEuler = new Vector3(30f, 200f, 0f);
        /// <summary>A line for the HUD while there (for example "Vigils 2 / 6"); optional.</summary>
        public Func<string> Status;
    }

    /// <summary>
    /// One realm the castle's gateway can open. To add a realm, add one entry to RealmGate.All below.
    /// The gateway first looks for a Unity scene called Scene (one that is in the build's scene list):
    /// that is where Gemini's Antigravity builds go. If there is none it builds StandIn in code.
    /// If neither exists the realm shows in the picker as "not built yet".
    /// </summary>
    public class RealmEntry
    {
        public string Id, Title, Blurb, Scene;
        public Color Colour = new Color(0.4f, 0.9f, 1f);
        /// <summary>Builds a code stand-in under the given root and says where to arrive. Null if there is none yet.</summary>
        public Func<Transform, RealmSite> StandIn;
    }

    /// <summary>
    /// The realm gateway in the great hall: the obsidian arch on the west dais, which used to sleep.
    /// Stand by it and press E to choose a realm, then step through. Each realm loads as its own scene
    /// alongside the island (the island is hidden while you are away), and walking into the realm's
    /// way home unloads it and puts you back in front of the arch.
    /// </summary>
    public class RealmGate : MonoBehaviour
    {
        /// <summary>The realms, in the order the picker shows them (Will, 18 Dec 2026: the four Gemini realm ideas).</summary>
        public static readonly List<RealmEntry> All = new List<RealmEntry>
        {
            new RealmEntry
            {
                Id = "garden", Title = "The Garden of Sleeping Gods", Scene = "GardenOfSleepingGods",
                Blurb = "A rain-dark mushroom forest where stone gods sleep in the hillside",
                Colour = new Color(0.85f, 0.25f, 0.35f), StandIn = GardenOfSleepingGods.Build
            },
            new RealmEntry
            {
                Id = "express", Title = "The Funeral Express", Scene = "FuneralExpress",
                Blurb = "A gothic train that never stops, over viaducts through endless woods",
                Colour = new Color(0.85f, 0.65f, 0.35f)
            },
            new RealmEntry
            {
                Id = "shadows", Title = "The City of Stolen Shadows", Scene = "CityOfStolenShadows",
                Blurb = "A cliff city of verandas and bazaars where a sun-engine turns the light",
                Colour = new Color(0.65f, 0.40f, 0.95f)
            },
            new RealmEntry
            {
                Id = "ocean", Title = "The Ocean Above Heaven", Scene = "OceanAboveHeaven",
                Blurb = "An exposed seabed under an ocean that hangs in the sky, whales passing overhead",
                Colour = new Color(0.35f, 0.75f, 0.85f)
            },
            // Gemini's Antigravity realms, 19 Dec 2026 (Will said yes to adding both).
            new RealmEntry
            {
                Id = "drowned-cathedral", Title = "The Drowned Cathedral", Scene = "DrownedCathedral",
                Blurb = "A flooded gothic nave under violet light, submerged bronze bells, and a sealed crypt",
                Colour = new Color(0.62f, 0.34f, 0.96f)
            },
            new RealmEntry
            {
                Id = "clockwork-orchard", Title = "The Clockwork Orchard", Scene = "ClockworkOrchard",
                Blurb = "Ticking brass trees, pocket-watch fruit, a slow mechanical sunset, and a gardener automaton",
                Colour = new Color(0.95f, 0.64f, 0.28f)
            },
        };

        public static bool InRealm => current != null;
        public static string RealmId => current != null ? current.Id : "";
        public static string RealmTitle => current != null ? current.Title : "";
        public static string RealmStatus => site?.Status != null ? site.Status() : "";

        // The arch on the great hall's west dais (three coordinates), and where you stand when you come home.
        const float ArchX = -14.55f, ArchZ = -127f, StandX = -11.2f, StandZ = -127f;

        static Transform island;
        static RealmEntry current;
        static RealmSite site;
        static Scene realmScene, homeScene;
        static Material pane;
        static Light glow;

        bool picking;
        int choice;
        AsyncOperation loading;
        RealmEntry loadingEntry;
        float grace;
        Vector3 savedHome;
        CursorLockMode savedLock;
        string myPrompt = "";
        GUIStyle box;

        /// <summary>Builds the glowing pane in the arch and starts the gateway. The pane goes under the island; the gateway does not.</summary>
        public static void Make(Transform world)
        {
            island = world;
            float F = HavenIsle.CastleFloor;
            var k = new Kit(world, "Realm gateway");
            var mb = k.P("arcane", "the gateway: step through, don't walk into it");
            mb.Slab(ArchX - 0.01f, ArchX + 0.01f, -128.2f, -125.8f, F + 0.4f, F + 4.4f);
            mb.ExtrudeX(new[] { new Vector2(-128.2f, F + 4.4f), new Vector2(-127.0f, F + 5.7f), new Vector2(-125.8f, F + 4.4f) }, ArchX - 0.01f, ArchX + 0.01f);
            k.Finish();
            var r = k.Root.GetComponentInChildren<MeshRenderer>();
            if (r)
            {
                pane = new Material(r.sharedMaterial) { name = "Gateway pane" };
                r.sharedMaterial = pane;
                Tint(new Color(0.15f, 0.25f, 0.3f), 0.25f);
            }
            glow = Build.PointLight(k.Root, "Gateway glow", Build.U(ArchX + 1.2f, F + 2.4f, ArchZ), new Color(0.4f, 0.8f, 1f), 7f, 0.6f, true);
            new GameObject("Realm gate").AddComponent<RealmGate>();
        }

        static void Tint(Color c, float strength)
        {
            if (!pane) return;
            pane.SetColor("_BaseColor", c * 0.6f);
            pane.SetColor("_Color", c * 0.6f);
            pane.EnableKeyword("_EMISSION");
            pane.SetColor("_EmissionColor", c * (strength * 3f));
            if (glow) { glow.color = c; glow.intensity = 0.4f + strength * 1.6f; }
        }

        static bool Ready(RealmEntry e) => Application.CanStreamedLevelBeLoaded(e.Scene) || e.StandIn != null;

        void Update()
        {
            var w = WarlockController.Current;
            if (!w) return;
            float dt = Time.deltaTime;
            if (loading != null) { if (loading.isDone) Arrive(loadingEntry, true); return; }

            if (current != null)
            {
                grace -= dt;
                var d = w.transform.position - site.Return;
                d.y *= 0.5f;
                if (grace <= 0f && d.magnitude < site.ReturnRadius) GoHome(w);
                return;
            }

            var p = w.transform.position;
            float F = HavenIsle.CastleFloor;
            float dx = p.x - (ArchX + 1.5f), dz = -p.z - ArchZ;
            bool near = p.y > F - 0.6f && p.y < F + 3.5f && dx * dx + dz * dz < 2.8f * 2.8f;
            if (!near)
            {
                if (picking) ClosePicker();
                if (myPrompt.Length > 0 && PlaceHud.Prompt == myPrompt) PlaceHud.Prompt = "";
                myPrompt = "";
                Tint(new Color(0.15f, 0.25f, 0.3f), 0.25f);
                return;
            }

            if (!picking)
            {
                Say("E: wake the gateway and choose a realm");
                Tint(new Color(0.3f, 0.6f, 0.8f), 0.5f + 0.2f * Mathf.Sin(Time.time * 2f));
                if (WarlockInput.Interact) OpenPicker();
                return;
            }

            // Picking: number keys, W/S or the arrows to move, E to step through, Esc to close.
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null)
            {
                // Number keys 1 to 9 pick a realm directly (as many as there are); the arrows reach any of them.
                for (int n = 0; n < All.Count && n < 9; n++)
                    if (kb[UnityEngine.InputSystem.Key.Digit1 + n].wasPressedThisFrame) choice = n;
                if (kb.upArrowKey.wasPressedThisFrame) choice = (choice + All.Count - 1) % All.Count;
                if (kb.downArrowKey.wasPressedThisFrame) choice = (choice + 1) % All.Count;
                if (kb.escapeKey.wasPressedThisFrame) { ClosePicker(); return; }
            }
            // Controller: d-pad up and down to move, X (interact) to step through, walk away to close.
            var pad = UnityEngine.InputSystem.Gamepad.current;
            if (pad != null)
            {
                if (pad.dpad.up.wasPressedThisFrame) choice = (choice + All.Count - 1) % All.Count;
                if (pad.dpad.down.wasPressedThisFrame) choice = (choice + 1) % All.Count;
            }
            choice = Mathf.Clamp(choice, 0, All.Count - 1);
            var e = All[choice];
            Tint(e.Colour, 0.8f + 0.2f * Mathf.Sin(Time.time * 3f));
            Say(Ready(e) ? "E: step through to " + e.Title : e.Title + " is not built yet");
            if (WarlockInput.Interact && Ready(e)) Go(e);
        }

        void Say(string s) { myPrompt = s; PlaceHud.Prompt = s; }

        void OpenPicker()
        {
            picking = true;
            Sfx.Cue("portal-open", 0.4f);
            savedLock = Cursor.lockState;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void ClosePicker()
        {
            picking = false;
            Cursor.lockState = savedLock;
            Cursor.visible = savedLock != CursorLockMode.Locked;
        }

        void Go(RealmEntry e)
        {
            ClosePicker();
            homeScene = SceneManager.GetActiveScene();
            Say("Stepping through...");
            if (Application.CanStreamedLevelBeLoaded(e.Scene))
            {
                loadingEntry = e;
                loading = SceneManager.LoadSceneAsync(e.Scene, LoadSceneMode.Additive);
                return;
            }
            realmScene = SceneManager.CreateScene("Realm: " + e.Title);
            SceneManager.SetActiveScene(realmScene);
            var root = new GameObject(e.Title).transform;
            site = e.StandIn(root);
            Arrive(e, false);
        }

        void Arrive(RealmEntry e, bool fromScene)
        {
            loading = null;
            if (fromScene)
            {
                realmScene = SceneManager.GetSceneByName(e.Scene);
                SceneManager.SetActiveScene(realmScene);
                site = FromMarkers(realmScene);
            }
            var w = WarlockController.Current;
            current = e;
            Sfx.Cue("portal-through", 0.6f);
            island.gameObject.SetActive(false);
            savedHome = w.home;
            w.Teleport(site.Arrive);
            w.home = site.Arrive;
            if (w.cam) w.cam.yaw = site.ArriveYaw;
            if (site.HasAir) Air(site);
            else if (Look.Sun) Look.Sun.enabled = false;
            Look.Changed += Reapply;
            grace = 2f;
            Say("");
        }

        static void Reapply(Theme t) { if (site != null && site.HasAir) Air(site); }

        static void Air(RealmSite s)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = s.Fog;
            RenderSettings.fogDensity = s.FogDensity;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = s.Ambient;
            if (Look.Cam) { Look.Cam.clearFlags = CameraClearFlags.SolidColor; Look.Cam.backgroundColor = s.Sky; }
            if (Look.Sun)
            {
                Look.Sun.enabled = true;
                Look.Sun.color = s.SunColour;
                Look.Sun.intensity = s.SunIntensity;
                Look.Sun.transform.rotation = Quaternion.Euler(s.SunEuler);
            }
        }

        /// <summary>A Unity scene realm marks its arrival and its way home with two empty objects:
        /// RealmArrival (where you appear, facing its forward) and RealmReturn (the portal home).</summary>
        static RealmSite FromMarkers(Scene scene)
        {
            var s = new RealmSite { HasAir = false };
            Transform arrive = null, back = null;
            foreach (var go in scene.GetRootGameObjects())
            {
                arrive = arrive ? arrive : Find(go.transform, "RealmArrival");
                back = back ? back : Find(go.transform, "RealmReturn");
            }
            if (arrive) { s.Arrive = arrive.position; s.ArriveYaw = arrive.eulerAngles.y; }
            else Debug.LogWarning("Realm scene " + scene.name + " has no RealmArrival marker; arriving at the origin.");
            s.Return = back ? back.position : s.Arrive + new Vector3(0f, 0f, -8f);
            if (!back) Debug.LogWarning("Realm scene " + scene.name + " has no RealmReturn marker; the way home is 8 m behind the arrival.");
            return s;
        }

        static Transform Find(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++) { var f = Find(t.GetChild(i), name); if (f) return f; }
            return null;
        }

        void GoHome(WarlockController w)
        {
            Look.Changed -= Reapply;
            island.gameObject.SetActive(true);
            if (homeScene.IsValid()) SceneManager.SetActiveScene(homeScene);
            if (realmScene.IsValid()) SceneManager.UnloadSceneAsync(realmScene);
            current = null;
            site = null;
            Sfx.Cue("portal-through", 0.6f);
            if (Look.Sun) Look.Sun.enabled = true;
            Look.Set(Mats.Current);
            float F = HavenIsle.CastleFloor;
            var at = Build.U(StandX, F + 0.15f, StandZ);
            w.Teleport(at);
            w.home = savedHome;
            if (w.cam) w.cam.yaw = -90f; // facing the arch
            Say("");
        }

        void OnGUI()
        {
            if (!picking) return;
            if (box == null) box = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 16, wordWrap = true };
            float wdt = 520f, h = 64f, x = Screen.width * 0.5f - wdt * 0.5f, y = Screen.height * 0.5f - (All.Count * (h + 8f) + 40f) * 0.5f;
            GUI.Box(new Rect(x, y, wdt, 34f), "The gateway wakes. Where to?  (1-" + Mathf.Min(All.Count, 9) + " or arrows, E to step through, Esc to close; pad: d-pad, X)", box);
            y += 42f;
            for (int i = 0; i < All.Count; i++)
            {
                var e = All[i];
                string label = (i == choice ? "> " : "   ") + (i + 1) + ". " + e.Title + (Ready(e) ? "" : "  (not built yet)") + "\n      " + e.Blurb;
                if (GUI.Button(new Rect(x, y, wdt, h), label, box)) { choice = i; if (Ready(e)) Go(e); }
                y += h + 8f;
            }
        }
    }
}
