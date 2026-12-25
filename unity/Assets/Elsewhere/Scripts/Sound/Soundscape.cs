using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Elsewhere
{
    /// <summary>
    /// Music and background sound for the title screen, Haven Isle, its seas, the creature battles and the
    /// castle's realms. Four times a second it asks "where is the warlock?" and fades to that place's piece
    /// (Resources/Music) and beds of wind, sea, birds and fire (Resources/Ambience). To change a piece, replace
    /// the file: names are in PickMusic. The worlds with their own scenes (Pale, Fray, Braes, Welkin, Skate,
    /// Veil) and the Wend (its accordion) play their own music; this keeps quiet there.
    /// F3 turns the music down, off and back on, in every world that plays music from files.
    /// All the sound is made by tools/sound.
    /// </summary>
    public class Soundscape : MonoBehaviour
    {
        static Soundscape me;
        static readonly float[] Levels = { 1f, 0.45f, 0f };
        static readonly string[] LevelNames = { "Music on", "Music low", "Music off" };
        static int level;
        /// <summary>1, 0.45 or 0: how loud Will wants music (F3). Worlds with their own players multiply by this.</summary>
        public static float MusicLevel => Levels[level];

        const float MusicVolume = 0.62f;
        class Bed { public AudioSource src; public float want; public bool missing; }
        readonly Dictionary<string, Bed> beds = new Dictionary<string, Bed>();
        readonly Dictionary<string, float> left = new Dictionary<string, float>();   // where each piece was when we walked out of it

        AudioSource now, before;          // the piece playing and the one fading away
        string cue = "", nowCue = "", beforeCue = "";
        ResourceRequest loading; string loadingCue = "";
        float look, nextCall = 6f, nextCrow = 20f, nextDrip = 3f, toastUntil, outdoors;
        GUIStyle style;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            if (me) return;
            level = Mathf.Clamp(PlayerPrefs.GetInt("sound.music", 0), 0, Levels.Length - 1);
            var go = new GameObject("Soundscape");
            DontDestroyOnLoad(go);
            me = go.AddComponent<Soundscape>();
        }

        void Awake() { now = Source("Music A"); before = Source("Music B"); }

        AudioSource Source(string name)
        {
            var s = ChildAudio.Make(this, name);
            s.playOnAwake = false; s.loop = true; s.spatialBlend = 0f; s.volume = 0f; s.priority = 0;
            return s;
        }

        // ------------------------------------------------------------------ what should be playing

        static bool InHall(float x, float z, float y) => x > -15.3f && x < 3.3f && z > -133.3f && z < -120.6f && y > HavenIsle.CastleFloor - 1f && y < 28f;
        static bool InDungeon(float x, float z, float y) => x > HavenIsle.CastleX0 && x < HavenIsle.CastleX1 && z > HavenIsle.CastleZ0 && z < HavenIsle.CastleZ1 && y < 16.5f;
        string scene = "";                // the active scene's name, read when we look round (reading it makes garbage)
        bool OnIsland => scene == Wander.IslandScene;

        static string IslandMusic() => Mats.Current == Theme.SunnyFarm ? "haven-day" : Mats.Current == Theme.GothicNight ? "haven-night" : "haven-dream";

        string PickMusic(WarlockController w)
        {
            if (scene == Wander.MenuScene) return "title";
            if (RealmGate.InRealm)
                switch (RealmGate.RealmId)
                {
                    case "garden": return "garden";
                    case "express": return "express";
                    case "drowned-cathedral": return "cathedral";
                    case "clockwork-orchard": return "clockwork";
                    default: return "drift";      // a realm that hasn't been given its own piece yet
                }
            if (!OnIsland || !w) return "";
            if (BattleStage.Fighting) return "battle";
            var sea = SeaRealms.Current;
            if (sea != null && sea != SeaRealms.Home)
            {
                if (sea.Endless) return "";       // the Wend: the seafarer's accordion
                return sea.Storm ? "deep" : sea.Name == "The Drowned Cove" ? "cove" : sea.Name == "The Lumen Sea" ? "lumen" : "sail";
            }
            var p = w.transform.position; float x = p.x, z = -p.z;
            if (p.y > 600f) return "drift";
            if (InDungeon(x, z, p.y)) return "dungeon";
            if (InHall(x, z, p.y)) return "feast";
            if (Longship.Main && ReferenceEquals(w.Riding, Longship.Main)) return "sail";
            return IslandMusic();
        }

        void PickBeds(WarlockController w)
        {
            foreach (var b in beds.Values) b.want = 0f;
            outdoors = 0f;
            if (!OnIsland || !w || RealmGate.InRealm) return;      // the realms have their own hum
            var p = w.transform.position; float x = p.x, z = -p.z;
            var sea = SeaRealms.Current;
            bool afloat = Longship.Main && ReferenceEquals(w.Riding, Longship.Main);
            if (sea != null && sea != SeaRealms.Home)
            {
                if (sea.Storm) { Want("storm", 1f); Want("ship", 0.5f); }
                else { Want("ship", afloat ? 0.8f : 0.3f); Want("sea", 0.5f + 0.25f * Mathf.Clamp01(sea.Swell)); Want("wind", 0.35f); }
                return;
            }
            if (p.y > 600f) return;                                // no air, no sound
            if (InDungeon(x, z, p.y)) { Want("cave", 1f); return; }
            if (InHall(x, z, p.y)) { Want("fire", 1f); Want("wind", 0.12f); return; }
            outdoors = 1f - Mathf.Clamp01((p.y - 60f) / 80f);
            bool night = Mats.Current != Theme.SunnyFarm;
            float shore = HavenIsle.CoastRadius(Mathf.Atan2(z, x)) - Mathf.Sqrt(x * x + z * z);      // metres to the water; less than 0 is out at sea
            float near = Mathf.Clamp01(1f - shore / 26f) * Mathf.Clamp01(1f - (p.y - 4f) / 40f);
            float high = Mathf.Clamp01((p.y - 13f) / 18f), fast = w.Flying || w.Gliding ? Mathf.Clamp01(w.Speed / 35f) : 0f;
            Want("shore", afloat ? near * 0.4f : near);
            if (afloat) { Want("ship", 0.9f); Want("sea", 0.5f); }
            Want("wind", Mathf.Clamp01(0.35f + high * 0.4f + fast * 0.6f));
            Want("howl", Mathf.Max(high * (night ? 0.8f : 0.35f), fast * 0.7f));
            Want(night ? "night" : "day", (1f - high * 0.7f) * outdoors * (1f - Mathf.Clamp01(-shore / 30f)));
        }

        void Want(string name, float v)
        {
            if (!beds.TryGetValue(name, out var b)) beds[name] = b = new Bed();
            b.want = Mathf.Max(b.want, v);
        }

        // ------------------------------------------------------------------ every frame

        void Update()
        {
            float dt = Mathf.Min(0.1f, Time.unscaledDeltaTime);
            var w = WarlockController.Current;
#if ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.f3Key.wasPressedThisFrame)
            {
                level = (level + 1) % Levels.Length;
                PlayerPrefs.SetInt("sound.music", level);
                toastUntil = Time.unscaledTime + 2f;
            }
#endif
            look -= dt;
            if (look <= 0f) { look = 0.25f; scene = SceneManager.GetActiveScene().name; cue = PickMusic(w); PickBeds(w); }
            Music(dt);
            Beds(dt);
            if (OnIsland && w && !RealmGate.InRealm && !WarlockInput.Modal && Time.timeScale > 0f) Calls(w, Time.deltaTime);
        }

        void Music(float dt)
        {
            if (cue != nowCue && loading == null)
            {
                if (cue != "" && cue == beforeCue && before.clip)
                {
                    // Straight back through the door: the old piece hasn't finished fading, so just turn it up again.
                    (now, before) = (before, now); (nowCue, beforeCue) = (beforeCue, nowCue);
                }
                else if (cue == "") Swap("", null);
                else { loadingCue = cue; loading = Resources.LoadAsync<AudioClip>("Music/" + cue); }
            }
            if (loading != null && loading.isDone)
            {
                var clip = loading.asset as AudioClip;
                loading = null;
                if (loadingCue == cue)
                {
                    if (!clip) Debug.LogWarning("Elsewhere: no music file Resources/Music/" + cue);
                    Swap(cue, clip);
                }
            }
            // A battle cuts in; everywhere else drifts from one piece to the next.
            float speed = nowCue == "battle" ? 1.6f : 0.4f;
            float duck = WarlockInput.Modal && !BattleStage.Fighting && OnIsland ? 0.5f : 1f;     // someone is talking
            float want = MusicVolume * MusicLevel * duck;
            now.volume = Mathf.MoveTowards(now.volume, now.clip ? want : 0f, dt * speed * MusicVolume);
            before.volume = Mathf.MoveTowards(before.volume, 0f, dt * speed * MusicVolume);
            if (before.clip && before.volume <= 0f) Drop(before, beforeCue);
        }

        void Swap(string name, AudioClip clip)
        {
            if (before.clip) Drop(before, beforeCue);
            (now, before) = (before, now);
            beforeCue = nowCue; nowCue = name;
            now.clip = clip; now.volume = 0f;
            if (!clip) return;
            // Back to a place we left: carry on where its music was, so doors don't restart the tune.
            if (name != "battle" && left.TryGetValue(name, out float at) && at < clip.length - 1f) now.time = at;
            else now.time = 0f;
            now.Play();
        }

        void Drop(AudioSource s, string name)
        {
            left[name] = s.time;
            var clip = s.clip;
            s.Stop(); s.clip = null;
            if (clip && clip != now.clip) Resources.UnloadAsset(clip);
        }

        void Beds(float dt)
        {
            foreach (var kv in beds)
            {
                var b = kv.Value;
                if (b.want > 0f && !b.src && !b.missing)
                {
                    var clip = Resources.Load<AudioClip>("Ambience/" + kv.Key);
                    if (!clip) { b.missing = true; Debug.LogWarning("Elsewhere: no sound file Resources/Ambience/" + kv.Key); continue; }
                    b.src = Source("Bed: " + kv.Key); b.src.clip = clip; b.src.priority = 20;
                    b.src.time = Random.value * clip.length * 0.9f;
                }
                if (!b.src) continue;
                b.src.volume = Mathf.MoveTowards(b.src.volume, b.want, dt * 0.6f);
                if (b.src.volume > 0f && !b.src.isPlaying) b.src.Play();
                else if (b.src.volume <= 0f && b.src.isPlaying) b.src.Pause();
            }
        }

        /// <summary>The odd bird, owl, crow, gull or drip, somewhere near but never on top of you.</summary>
        void Calls(WarlockController w, float dt)
        {
            var p = w.transform.position; float x = p.x, z = -p.z;
            Vector3 Around(float r, float up) { float a = Random.value * Mathf.PI * 2f; return p + new Vector3(Mathf.Cos(a) * r, up, Mathf.Sin(a) * r); }
            var sea = SeaRealms.Current;
            if (sea != null && sea != SeaRealms.Home)
            {
                nextCall -= dt;
                if (nextCall > 0f) return;
                nextCall = Random.Range(18f, 45f);
                if (sea.Storm) return;
                if (sea.Endless) Sfx.Play("gull", Around(40f, 20f), 0.35f, 0.8f, 160f);
                else if (sea.Name == "The Drowned Cove") Sfx.Play(Random.value < 0.4f ? "whale" : "creak", Around(70f, 0f), 0.4f, 0.9f, 300f);
                return;
            }
            if (InDungeon(x, z, p.y))
            {
                nextDrip -= dt;
                if (nextDrip <= 0f) { nextDrip = Random.Range(2.5f, 9f); Sfx.Play(Random.value < 0.85f ? "drip" : "creak", Around(9f, 1.5f), 0.45f); }
                return;
            }
            if (outdoors <= 0.05f || InHall(x, z, p.y)) return;
            bool night = Mats.Current != Theme.SunnyFarm;
            nextCall -= dt; nextCrow -= dt;
            if (nextCall <= 0f)
            {
                nextCall = Random.Range(7f, 20f) * (night ? 2f : 1f);
                float shore = HavenIsle.CoastRadius(Mathf.Atan2(z, x)) - Mathf.Sqrt(x * x + z * z);
                if (shore < 30f) Sfx.Play("gull", Around(35f, 18f), 0.4f * outdoors, 1f, 160f);
                else if (night) Sfx.Play("owl", Around(38f, 9f), 0.45f * outdoors, 1f, 140f);
                else Sfx.Play("songbird", Around(22f, 6f), 0.4f * outdoors);
            }
            if (nextCrow <= 0f)
            {
                nextCrow = Random.Range(12f, 32f);
                if (z < -85f) Sfx.Play("crow", Around(30f, 16f), 0.4f * outdoors, 0.95f, 160f);       // they circle the castle
            }
        }

        void OnGUI()
        {
            if (Time.unscaledTime > toastUntil) return;
            if (style == null) style = new GUIStyle(GUI.skin.box) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
            GUI.Box(new Rect(Screen.width * 0.5f - 90f, 20f, 180f, 36f), LevelNames[level], style);
        }
    }
}
