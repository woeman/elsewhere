using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// The Wend: an endless sea the warlock goes "for a rove" on when he's bored in his quarters (Will,
    /// 19 Dec 2026). Walk the jetty, board the longship, press F for a portal: the Wend is the first
    /// sea it offers. Each visit rotates the mood and the name: a rove on the Wend, a drift on the
    /// Hush, a reave on the Brine ("let's just rotate between the three"). Y while at sea picks the
    /// next one in place.
    ///
    /// At sea: archipelagos and whirlpools without end (WendWorld), enormous creatures and albatrosses
    /// (WendCreatures), a drunk seafarer on deck (WendSeafarer, placeholder), an accordion shanty
    /// (WendShanty). 1, 2, 3 bend the sea into a ramp, a bowl or a rolling wave (WendSea). E hops off
    /// onto a surfboard (WendSurfboard) with pixies streaming behind (WendPixies), and back aboard.
    ///
    /// The look and words come from Resources/Wend (written from prototypes/wend/art.js and lines.js).
    /// </summary>
    [DefaultExecutionOrder(100)]   // after WarlockController, so this frame's buttons are read
    public class WendRove : MonoBehaviour
    {
        public static SeaRealm Realm { get; private set; }
        public static WendWorld World { get; private set; }
        public static WendArt.Sea Mood { get; private set; } = new WendArt.Sea();
        public static bool Here => Realm != null && SeaRealms.Current == Realm;
        static WendRove me;

        WendWater water;
        WendCreatures creatures; Living.LivingWorlds living;
        WendPixies pixies;
        WendSurfboard board;
        WendSeafarer seafarer;
        WendShanty shanty;
        Longship ship;
        int moodIx = -1;
        bool active;
        Color sunWas; float sunIntensityWas; bool sunSaved;

        // HUD.
        static string feedBig = "", feedSmall = "", say = "";
        static float feedTime, sayTime, eventGap, idleIn = 9f, isleAt;
        public static string ComboLine = "";
        static string banked = ""; static float bankedUntil;
        /// <summary>How drunk the seafarer is (0..1). He drinks to every big trick: sways more, steers worse, plays faster.</summary>
        public static float Drunk;
        static int bottlesRead;
        static int score, best;
        GUIStyle bigStyle, smallStyle, sayStyle, scoreStyle;

        // ------------------------------------------------------------------ the realm

        /// <summary>The Wend's entry in SeaRealms.All.</summary>
        public static SeaRealm MakeRealm()
        {
            Realm = new SeaRealm
            {
                Name = "The Wend", Blurb = "An endless sea that bends wherever it likes",
                Centre = new Vector3(0f, 0f, -30000f), Arrive = Vector3.zero, ArriveYaw = 0f,
                Endless = true, Range = 1e7f, Swell = 1.25f,
                PortalColour = new Color(0.25f, 0.95f, 0.88f),
                Build = (root, r) => { var go = new GameObject("Wend rove"); go.transform.SetParent(root, false); go.AddComponent<WendRove>(); }
            };
            Realm.Water = WendArt.C(WendArt.D.seas[0].waterDeep);
            SeaRealms.Entered -= OnEntered;
            SeaRealms.Entered += OnEntered;   // added before SeaSky's, so the mood is set before it is applied
            return Realm;
        }

        static void OnEntered(SeaRealm r)
        {
            if (me == null) return;
            if (r == Realm) me.Arrive(); else me.Leave();
        }

        void Awake()
        {
            me = this;
            best = PlayerPrefs.GetInt("wend.best", 0);
            water = WendWater.Make(transform);
            World = WendWorld.Make(transform, Realm);
            creatures = WendCreatures.Make(transform);
            pixies = WendPixies.Make(transform);
            board = WendSurfboard.Make(transform);
            shanty = WendShanty.Make(transform);
            living = Living.LivingWorlds.Make(transform, "wend", () => living.At);
            living.Ground = (p, x, z) => HavenIsle.SeaLevel + WendSea.Sample(x, z);
            living.GroundMoves = true;
            // The realm is raised (and this made) just before Entered fires for the first visit.
        }

        void Arrive()
        {
            active = true;
            ship = Longship.Main;
            board.Ship = ship;
            if (ship && !seafarer)
            {
                Vector3 at = ship.Seat ? ship.transform.InverseTransformPoint(ship.Seat.position) + new Vector3(1.3f, 0f, 6f) : new Vector3(1.3f, 1f, 2f);
                seafarer = WendSeafarer.Make(ship.transform, at);
            }
            if (seafarer) seafarer.gameObject.SetActive(true);
            int last = PlayerPrefs.GetInt("wend.sea", -1);
            SetMood(moodIx < 0 ? last + 1 : moodIx + 1);
            SetActive(true);
            shanty.Play(true);
            Bark(WendArt.Pick(WendArt.L.idle), 5.5f, true);
        }

        void Leave()
        {
            if (!active) return;
            active = false;
            if (board.Active) board.Hide();
            creatures.Clear();
            WendSea.Shapes.Clear();
            shanty.Play(false);
            if (seafarer) seafarer.gameObject.SetActive(false);
            if (sunSaved && Look.Sun) { Look.Sun.color = sunWas; Look.Sun.intensity = sunIntensityWas; sunSaved = false; }
            SetActive(false);
        }

        void SetActive(bool on)
        {
            water.gameObject.SetActive(on);
            World.gameObject.SetActive(on);
            creatures.gameObject.SetActive(on);
            pixies.gameObject.SetActive(on);
            living.gameObject.SetActive(on);
        }

        /// <summary>A rove on the Wend, a drift on the Hush, a reave on the Brine.</summary>
        void SetMood(int i)
        {
            var seas = WendArt.D.seas;
            moodIx = ((i % seas.Length) + seas.Length) % seas.Length;
            PlayerPrefs.SetInt("wend.sea", moodIx);
            var s = Mood = seas[moodIx];
            Realm.Name = Cap(s.name);
            Realm.Blurb = s.blurb;
            Realm.Fog = WendArt.C(s.fog); Realm.Sky = WendArt.C(s.skyMid); Realm.Ambient = WendArt.C(s.ambient) * s.ambientIntensity;
            Realm.FogDensity = s.fogDensity; Realm.Swell = s.swell; Realm.WindYaw = s.windYaw; Realm.Water = WendArt.C(s.waterDeep);
            WendSea.SetSwell(s.swell, s.windYaw);
            water.SetMood(s);
            World.Reseed(1 + moodIx * 1000 + Random.Range(0, 999));
            if (Look.Sun)
            {
                if (!sunSaved) { sunWas = Look.Sun.color; sunIntensityWas = Look.Sun.intensity; sunSaved = true; }
                Look.Sun.color = WendArt.C(s.sun); Look.Sun.intensity = s.sunIntensity * 0.8f;
            }
            // SeaSky applies Fog/Sky/Ambient on Entered; re-apply here for a change made at sea.
            RenderSettings.fogColor = Realm.Fog; RenderSettings.fogDensity = Realm.FogDensity; RenderSettings.ambientLight = Realm.Ambient;
            if (Camera.main) Camera.main.backgroundColor = Realm.Sky;
            Feed(s.verb + " on " + s.name, s.blurb);
        }

        static string Cap(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);

        // ------------------------------------------------------------------ each frame

        void Update()
        {
            if (!active) return;
            WendInput.Poll();
            WendSea.Tick(Time.time);
            var ctl = WarlockController.Current;
            bool surfing = board.Active;
            Vector3 focus = surfing ? board.transform.position : ship ? ship.transform.position : Realm.Centre;
            float heading = surfing ? board.transform.eulerAngles.y * Mathf.Deg2Rad : ship ? ship.Yaw * Mathf.Deg2Rad : 0f;
            float speed = surfing ? board.Speed : ship ? Mathf.Abs(ship.Speed) : 0f;
            World.Stream(focus);
            water.Follow(focus, HavenIsle.SeaLevel);
            creatures.Run(focus, heading, speed);
            living.At = focus;
            // An ember is keeping one of the giants company: go right up to it.
            if (creatures.Where is Vector3 giant && new Vector2(giant.x - focus.x, giant.z - focus.z).magnitude < 40f) Embers.Find("wend");
            Vector3 mast = ship ? ship.transform.position + ship.transform.up * 11.5f : focus + Vector3.up * 10f;
            pixies.Run(surfing ? board.transform.position : (Vector3?)null, mast, surfing ? board.ComboCount : 0, Camera.main);

            bool aboard = ctl && ship && ctl.Riding == (IRide)ship;
            if (aboard || surfing)
            {
                if (WendInput.Ramp) ShapeSea(WendSea.Kind.Ramp, focus, heading, speed, surfing);
                if (WendInput.Bowl) ShapeSea(WendSea.Kind.Bowl, focus, heading, speed, surfing);
                if (WendInput.Roller) ShapeSea(WendSea.Kind.Roller, focus, heading, speed, surfing);
                if (WendInput.NextSea) { if (surfing) { board.Hide(); ctl.Board(ship); } SetMood(moodIx + 1); creatures.Clear(); WendSea.Shapes.Clear(); }
                if (WendInput.Mute) { shanty.Play(!shanty.Playing); Feed(shanty.Playing ? "Accordion on" : "Accordion off", ""); }
            }
            // Hop off onto the surfboard.
            if (aboard && WarlockInput.Interact && !ship.Docked) ctl.Board(board);

            // Messages in bottles.
            foreach (var bt in World.Bottles)
                if (!bt.taken && new Vector2(bt.x - focus.x, bt.z - focus.z).magnitude < (surfing ? 4f : 9f))
                {
                    bt.taken = true; if (bt.t) bt.t.gameObject.SetActive(false);
                    bottlesRead++;
                    Feed("A message in a bottle", "\"" + WendArt.Pick(WendArt.L.bottles) + "\"");
                    MagicFx.Emit(new Vector3(bt.x, focus.y + 0.5f, bt.z), new MagicFx.Burst { count = 30, speed = 3f, speedJitter = 1.5f, size = 0.4f, life = 1.2f, gravity = -0.1f, a = WendArt.C(WendArt.D.bottle.glow), b = Color.white, glow = true });
                }
            Drunk = Mathf.Max(0f, Drunk - Time.deltaTime * 0.004f);
            shanty.Tempo = 132f + Drunk * 22f;

            // The seafarer talks.
            eventGap -= Time.deltaTime; idleIn -= Time.deltaTime;
            if (idleIn <= 0f) Bark(WendArt.Pick(WendArt.L.idle), 5.5f, true);
            if (Time.time > isleAt)
                foreach (var i in World.Isles)
                    if (new Vector2(i.x - focus.x, i.y - focus.z).magnitude < 230f) { Bark(WendArt.Pick(WendArt.L.isle)); isleAt = Time.time + 70f; break; }
        }

        float lastShape = -9f;
        void ShapeSea(WendSea.Kind kind, Vector3 at, float heading, float speed, bool surfing)
        {
            if (Time.time - lastShape < 0.45f) return;
            lastShape = Time.time;
            Sfx.Play("big-splash", at, 0.35f, 0.75f);
            float dx = Mathf.Sin(heading), dz = Mathf.Cos(heading);
            var L = WendArt.L;
            if (kind == WendSea.Kind.Ramp)
            {
                float d = WendSea.RampL + (surfing ? 12f + speed * 0.6f : 34f);
                WendSea.Make(kind, at.x + dx * d, at.z + dz * d, dx, dz); Bark(WendArt.Pick(L.ramp));
            }
            else if (kind == WendSea.Kind.Bowl)
            {
                float d = WendSea.BowlR + (surfing ? 14f : 40f);
                WendSea.Make(kind, at.x + dx * d, at.z + dz * d, dx, dz); Bark(WendArt.Pick(L.bowl));
            }
            else { WendSea.Make(kind, at.x - dx * 32f, at.z - dz * 32f, dx, dz); Bark(WendArt.Pick(L.roller)); }
            var m = WendArt.D.magic;
            Color c = WendArt.C(kind == WendSea.Kind.Ramp ? m.ramp : kind == WendSea.Kind.Bowl ? m.bowl : m.roller);
            MagicFx.Emit(at + Vector3.up * 1.5f, new MagicFx.Burst { count = 40, speed = 14f, speedJitter = 6f, size = 0.5f, life = 1.4f, gravity = 0.2f, dir = new Vector3(dx, 0.2f, dz), spread = 20f, a = c, b = Color.white, glow = true });
        }

        void LateUpdate()
        {
            if (!active) return;
            // The banked total shows for a moment, then goes (unless a new combo has replaced it).
            if (banked != "" && Time.time > bankedUntil) { if (ComboLine == banked) ComboLine = ""; banked = ""; }
            var ctl = WarlockController.Current;
            if (!ctl) return;
            // The longship's own prompt doesn't know the Wend's keys.
            if (board.Active)
            {
                if (board.InDrink) PlaceHud.Prompt = "In the drink!";
                else if (board.Airborne) PlaceHud.Prompt = "Tricks: Z X R U O G P N (pad B X RB LB LT R3), A/D spin. Land straight!";
                else PlaceHud.Prompt = (ship && Vector3.Distance(board.transform.position, ship.transform.position) < 22f ? "E: hop back aboard. " : "")
                    + "W surf, Shift boost, hold and let go of Space to ollie. 1 ramp, 2 bowl, 3 wave to ride.";
            }
            else if (ctl.Riding == (IRide)ship && PlaceHud.Prompt != null && PlaceHud.Prompt.StartsWith("W wind"))
                PlaceHud.Prompt = "W wind, Shift gale, A/D steer. E hop off and surf. 1 ramp, 2 bowl, 3 rolling wave. Y another sea, F portal, H home.";
        }

        // ------------------------------------------------------------------ talking and scoring

        public static void Bark(string text, float secs = 4.5f, bool force = false)
        {
            if (string.IsNullOrEmpty(text) || (!force && eventGap > 0f)) return;
            say = text.Replace("{sea}", Mood.name).Replace("{verb}", Mood.verb).Replace("{verbLower}", Mood.verb.ToLower());
            sayTime = Time.time + secs; eventGap = 6f; idleIn = 16f + Random.value * 12f;
        }

        public static void Feed(string big, string small) { feedBig = big; feedSmall = small; feedTime = Time.time; }

        public static void Score(int total, int tricks)
        {
            score += total;
            if (total > best) { best = total; PlayerPrefs.SetInt("wend.best", best); }
            ComboLine = "+" + total + (tricks > 1 ? "  (" + tricks + " tricks)" : "");
            banked = ComboLine; bankedUntil = Time.time + 1.8f;
            feedTime = Mathf.Max(feedTime, Time.time - 1f);
        }

        public static void Landed() { if (me && me.pixies) me.pixies.Cheer(); }

        /// <summary>A big trick: the seafarer raises his tankard (and drinks it).</summary>
        public static void Toast(string trickName)
        {
            Drunk = Mathf.Min(1f, Drunk + 0.14f);
            var L = WendArt.L;
            Bark(Random.value < 0.4f ? WendArt.Pick(L.toast) : WendArt.Pick(L.trickBig).Replace("{trick}", trickName));
        }
        /// <summary>The whale calls.</summary>
        public static void Moan(Vector3 at) => Sfx.Play("whale", at, 0.8f, 1f, 420f);

        void OnGUI()
        {
            if (!active) return;
            if (bigStyle == null)
            {
                bigStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 38, fontStyle = FontStyle.Bold, wordWrap = true };
                smallStyle = new GUIStyle(bigStyle) { fontSize = 18, fontStyle = FontStyle.Normal };
                sayStyle = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleLeft, fontSize = 18, wordWrap = true, padding = new RectOffset(14, 14, 8, 8) };
                scoreStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperRight, fontSize = 20, fontStyle = FontStyle.Bold };
            }
            float w = Screen.width, h = Screen.height;
            float age = Time.time - feedTime;
            if (age < 2.2f && !string.IsNullOrEmpty(feedBig))
            {
                var c = GUI.color; GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01((2.2f - age) / 0.5f));
                bigStyle.normal.textColor = WendArt.C("#ffffff");
                GUI.Label(new Rect(0, h * 0.16f, w, 50), feedBig, bigStyle);
                smallStyle.normal.textColor = WendArt.C("#3ff2e0");
                GUI.Label(new Rect(0, h * 0.16f + 48, w, 26), feedSmall, smallStyle);
                GUI.color = c;
            }
            if (!string.IsNullOrEmpty(ComboLine)) { smallStyle.normal.textColor = WendArt.C("#ff4fd8"); GUI.Label(new Rect(0, h * 0.16f + 76, w, 26), ComboLine, smallStyle); }
            scoreStyle.normal.textColor = WendArt.C("#ff4fd8");
            GUI.Label(new Rect(w - 320, 12, 300, 60), "Score " + score + (best > 0 ? "\nbest combo " + best : ""), scoreStyle);
            var D = WendArt.L.drunk;
            if (D.Length > 0)
            {
                smallStyle.normal.textColor = WendArt.C("#ffc860");
                var lab = new GUIStyle(smallStyle) { alignment = TextAnchor.UpperLeft, fontSize = 15 };
                GUI.Label(new Rect(16, 70, 420, 24), "Seafarer: " + D[Mathf.Min(D.Length - 1, (int)(Drunk * D.Length))] + (bottlesRead > 0 ? "   bottles read: " + bottlesRead : ""), lab);
            }
            if (Time.time < sayTime && !string.IsNullOrEmpty(say))
                GUI.Box(new Rect(w * 0.5f - 340, h - 150, 680, 60), WendArt.L.seafarerName + ":  " + say, sayStyle);
        }
    }
}
