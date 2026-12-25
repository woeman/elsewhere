using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// Haven Isle's people and creatures: puts them on clear ground, lets the warlock talk to them (E / X),
    /// runs their favours, starts battles (BattleStage), and shows the journal (Tab / View button).
    /// Runs after WarlockController each frame, so it sees this frame's buttons and any prompt already showing.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class HavenLife : MonoBehaviour
    {
        class Folk { public HavenData.Person P; public Vector3 At; public HavenFigure Fig; public float Tall = 1.8f, BarkAt, BarkUntil; public string Bark = ""; }
        public class Beast { public HavenData.Creature C; public Vector3 At; public HavenFigure Fig; public float HiddenUntil, CallAt; }
        class Thing { public string Owner; public int Step, Spot; public Vector3 At; public Transform Look; }

        public static HavenLife Current;
        readonly List<Folk> folk = new List<Folk>();
        public readonly List<Beast> beasts = new List<Beast>();
        readonly List<Thing> things = new List<Thing>();
        BattleStage battle;
        float returnedAt = -999f, foughtAt = -999f, toastUntil, waited, seen;
        Vector3 waitFrom;
        string toast = "";
        bool journalOpen; int page;
        bool wasFirstPerson;

        // A conversation: lines to read, then a menu.
        Folk with; readonly Queue<(string who, string text)> lines = new Queue<(string, string)>();
        (string who, string text)? line; float typed; Action after;
        readonly List<(string label, Action go)> menu = new List<(string, Action)>();
        int choice; float listScroll;

        // ------------------------------------------------------------------ building

        public static void Make(Transform world)
        {
            WarlockInput.Modal = false;
            WarlockCamera.Stage = null;
            Physics.SyncTransforms();
            var root = Build.Group(world, "Haven life");
            var life = root.gameObject.AddComponent<HavenLife>();
            Dress(root);
            Physics.SyncTransforms();
            foreach (var p in HavenData.People) life.AddPerson(root, p);
            foreach (var c in HavenData.Creatures) life.AddBeast(root, c);
            foreach (var p in HavenData.People) life.PlaceThings(p);
            if (Embers.Has("horse")) FrayRook.Make(root);
            HavenTour.MaybeStart(root.gameObject);
            EmberTour.MaybeStart(root.gameObject);
        }

        void Awake() { Current = this; battle = gameObject.AddComponent<BattleStage>(); }
        void OnEnable() { if (seen > 0f) returnedAt = Time.time; }   // the island is switched off while he is in a realm
        void OnDestroy()
        {
            Journal.Write();
            if (Current == this) Current = null;
            WarlockInput.Modal = false;
            WarlockCamera.Stage = null;
        }

        /// <summary>What the islanders need round them that the island didn't have: Bram's hives, Moth's dry bed, an upturned boat for Torren.</summary>
        static void Dress(Transform root)
        {
            var straw = new MeshBuilder(); var wood = new MeshBuilder(); var hole = new MeshBuilder();
            foreach (var (x, z) in new[] { (28.2f, 4.4f), (30.4f, 3.4f), (32.6f, 4.6f), (29.2f, 1.6f), (31.8f, 1.2f) })
            {
                var g = Build.U(x, HavenIsle.Height(x, z), z);
                wood.Cylinder(g - Vector3.up * 0.1f, 0.42f, 0.5f, 10);
                straw.Lathe(g + Vector3.up * 0.4f, new[] { new Vector2(0f, 0f), new Vector2(0.38f, 0f), new Vector2(0.42f, 0.1f), new Vector2(0.39f, 0.2f), new Vector2(0.4f, 0.28f), new Vector2(0.33f, 0.4f),
                    new Vector2(0.31f, 0.48f), new Vector2(0.18f, 0.62f), new Vector2(0f, 0.68f) }, 14);
                hole.Sphere(g + new Vector3(0f, 0.5f, -0.38f), new Vector3(0.09f, 0.06f, 0.06f), 8, 5);
            }
            Build.Solid(root, "Hive stands", wood, "darkwood");
            Build.Solid(root, "Straw hives", straw, "wheat");
            Build.Soft(root, "Hive doors", hole, "pupil", "painted on the hives");

            float bx = 8.6f, bz = -39.4f, bg = HavenIsle.Height(bx, bz);
            var bed = new MeshBuilder(); bed.Sphere(Build.U(bx, bg, bz), new Vector3(1.6f, 0.28f, 0.8f), 12, 6);
            Build.Solid(root, "Dry herb bed", bed, "soil");
            var herb = new MeshBuilder();
            for (int i = 0; i < 9; i++) herb.Cone(Build.U(bx - 1.2f + i * 0.3f, bg + 0.2f, bz + (i % 3 - 1) * 0.3f), 0.1f, 0.35f + 0.05f * (i % 4), 6);
            Build.Soft(root, "Herbs", herb, "lavender", "plants you brush through");

            float tx = 6.6f, tz = 76f, tg = Mathf.Max(HavenIsle.Height(tx, tz), 0f);
            var boat = new MeshBuilder();
            boat.Sphere(Build.U(tx, tg + 0.25f, tz), new Vector3(0.75f, 0.55f, 1.9f), 12, 7);
            Build.Solid(root, "Torren's upturned boat", boat, "wood");
            var keel = new MeshBuilder(); keel.Beam(Build.U(tx, tg + 0.8f, tz - 1.5f), Build.U(tx, tg + 0.8f, tz + 1.5f), 0.08f, 0.12f);
            Build.Solid(root, "Keel", keel, "darkwood");
        }

        const int Solid = ~(1 << 2);

        /// <summary>The nearest clear standing place to (x, z): on top of whatever is solid there, with room for a body.</summary>
        static Vector3 Stand(float x, float z, bool cellar, bool afloat)
        {
            float ground = cellar ? HavenIsle.DungeonFloor : Mathf.Max(HavenIsle.Height(x, z), HavenIsle.SeaLevel - 0.35f);
            return StandOn(x, z, ground, cellar ? 2.2f : 3f, afloat);
        }

        /// <summary>The same, on a floor at a known height; reach is how far above it to look down from (under any ceiling).</summary>
        static Vector3 StandOn(float x, float z, float ground, float reach, bool afloat = false)
        {
            for (int ring = 0; ring < 9; ring++)
                for (int k = 0; k < (ring == 0 ? 1 : 8); k++)
                {
                    float a = k * Mathf.PI / 4f + ring * 0.4f, r = ring * 0.6f, px = x + Mathf.Cos(a) * r, pz = z + Mathf.Sin(a) * r;
                    var from = Build.U(px, ground + reach, pz);
                    if (!Physics.Raycast(from, Vector3.down, out var hit, 7f, Solid, QueryTriggerInteraction.Ignore)) continue;
                    var p = hit.point;
                    if (p.y > ground + 1.4f || hit.normal.y < 0.6f) continue;              // a wall top, a boulder, a cliff face
                    if (!afloat && p.y < HavenIsle.SeaLevel - 0.6f) continue;              // too deep to stand in
                    if (Physics.CheckCapsule(p + Vector3.up * 0.75f, p + Vector3.up * 1.5f, 0.4f, Solid, QueryTriggerInteraction.Ignore)) continue;
                    if (afloat) p.y = Mathf.Max(p.y, HavenIsle.SeaLevel - 0.05f);
                    return p;
                }
            Debug.LogWarning($"Elsewhere: no clear ground near ({x}, {z}); standing there anyway.");
            return Build.U(x, ground, z);
        }

        static Quaternion Facing(Vector3 from, Vector3 to) { var d = to - from; d.y = 0f; return d.sqrMagnitude > 0.01f ? Quaternion.LookRotation(d) : Quaternion.identity; }

        void AddPerson(Transform root, HavenData.Person p)
        {
            var f = new Folk { P = p, BarkAt = Time.time + UnityEngine.Random.Range(1f, 6f) };
            if (p.Art == null)
            {
                // Redmorn is already in his yard (Rooster.cs), four times life size.
                f.At = Build.U(Rooster.X, HavenIsle.Height(Rooster.X, Rooster.Z), Rooster.Z);
                f.Tall = 6.2f;
            }
            else
            {
                f.At = Stand(p.Spot.x, p.Spot.y, false, false);
                f.Fig = HavenFigure.Make(root, p.Id, p.Art);
                f.Tall = f.Fig.height;
                f.Fig.transform.SetPositionAndRotation(f.At, Facing(f.At, Build.U(p.Face.x, 0f, p.Face.y)));
                var col = f.Fig.gameObject.AddComponent<CapsuleCollider>();
                col.radius = 0.34f; col.height = f.Tall; col.center = Vector3.up * f.Tall * 0.5f;
                Build.PointLight(f.Fig.transform, "Lantern glow", f.At + Vector3.up * 1.2f + f.Fig.transform.forward * 0.5f, new Color(1f, 0.78f, 0.5f), 4.5f, 0.9f, true);
            }
            folk.Add(f);
        }

        void AddBeast(Transform root, HavenData.Creature c)
        {
            var b = new Beast { C = c, At = Stand(c.Spot.x, c.Spot.y, c.Area == "castle", c.Area == "sea") };
            b.Fig = HavenFigure.Make(root, c.Id, c.Art);
            b.Fig.transform.SetPositionAndRotation(b.At, Quaternion.Euler(0f, Mathf.Abs(c.Id.GetHashCode()) % 360, 0f));
            b.Fig.gameObject.AddComponent<Passable>().why = "a creature: it stands on narrow paths, so it lets you by";
            beasts.Add(b);
        }

        // ------------------------------------------------------------------ favours in the world

        HavenData.Step StepOf(HavenData.Person p)
        {
            if (!Journal.Asked(p.Id) || Journal.Done(p.Id)) return null;
            int i = Journal.StepOf(p.Id);
            return i < p.Favour.Steps.Count ? p.Favour.Steps[i] : null;
        }

        /// <summary>Puts out whatever this person's favour needs just now (and clears what it no longer does).</summary>
        void PlaceThings(HavenData.Person p)
        {
            for (int i = things.Count - 1; i >= 0; i--)
                if (things[i].Owner == p.Id) { if (things[i].Look) Destroy(things[i].Look.gameObject); things.RemoveAt(i); }
            var s = StepOf(p);
            // Already made friends with the creature he is asked to see off? Then that part is done.
            if (s != null && s.Do == "battle" && Journal.Befriended(s.Creature)) { Journal.NextStep(p.Id); s = StepOf(p); }
            if (s == null) return;
            int step = Journal.StepOf(p.Id);
            for (int k = 0; k < s.Spots.Length; k++)
            {
                if (Journal.Gathered(p.Id, step, k)) continue;
                var at = Stand(s.Spots[k].x, s.Spots[k].y, false, false);
                things.Add(new Thing { Owner = p.Id, Step = step, Spot = k, At = at, Look = ThingLook(s, at) });
            }
        }

        Transform ThingLook(HavenData.Step s, Vector3 at)
        {
            var root = Build.Group(transform, "Favour: " + s.Text);
            root.position = at;
            root.gameObject.AddComponent<Passable>().why = "something to pick up, or a marker";
            void Bit(MeshBuilder mb, string mat) { var g = Build.Soft(root, mat, mb, mat, "part of a favour"); if (g) g.layer = 2; }
            var m = new MeshBuilder();
            switch (s.What)
            {
                case "oar": m.Beam(new Vector3(-0.8f, 0.15f, 0f), new Vector3(0.5f, 0.45f, 0f), 0.06f, 0.06f); m.Sphere(new Vector3(0.8f, 0.52f, 0f), new Vector3(0.36f, 0.09f, 0.12f), 10, 6); Bit(m, "wood"); break;
                case "whistle": m.Sphere(new Vector3(0f, 0.2f, 0f), 0.08f, 10, 7); m.Beam(new Vector3(0f, 0.24f, 0f), new Vector3(0.18f, 0.24f, 0f), 0.06f, 0.05f); Bit(m, "gold"); break;
                case "stone": m.Rock(new Vector3(0f, 0.25f, 0f), new Vector3(0.42f, 0.34f, 0.38f), Mathf.RoundToInt(at.x * 7f + at.z)); Bit(m, "cliff"); break;
                case "oakum": m.Sphere(new Vector3(0f, 0.32f, 0f), new Vector3(0.45f, 0.33f, 0.36f), 12, 7); Bit(m, "rope"); break;
            }
            var ring = new MeshBuilder(); ring.Torus(new Vector3(0f, 0.06f, 0f), 0.75f, 0.025f, 24, 4); Bit(ring, "fairygold");
            var star = new MeshBuilder(); star.Sphere(Vector3.zero, new Vector3(0.09f, 0.16f, 0.09f), 6, 4);
            var pin = Build.Soft(root, "Marker", star, "fairygold", "a light to find it by");
            pin.layer = 2; pin.transform.localPosition = Vector3.up * 1.7f;
            pin.AddComponent<Spinner>().degreesPerSecond = 90f;
            return root;
        }

        void Advance(HavenData.Person p, string note)
        {
            Journal.NextStep(p.Id);
            Sfx.Cue("favour-step", 0.5f);
            PlaceThings(p);
            var s = StepOf(p);
            Toast(note + (s != null ? "  Next: " + s.Text + "." : "  Go back to " + p.Name + "."));
        }

        public void Toast(string t) { toast = t; toastUntil = Time.time + 6f; }

        // ------------------------------------------------------------------ the hearth (the main quest: Embers.cs)

        bool feasting, hinted;
        /// <summary>Where the guests stand in the hall, clear of the beer maid's round (island coordinates).</summary>
        static readonly (float x, float z)[] Places = { (-8.7f, -131.3f), (-1.6f, -131.3f), (0.4f, -131f), (2f, -129.5f), (1.8f, -127f), (1.8f, -125.2f), (-12.2f, -130f), (-12.2f, -125f), (-6.6f, -122f) };

        /// <summary>At the fire: lay what he's carrying, or just get warm. True if he is there.</summary>
        bool AtHearth(Vector3 p)
        {
            if (!Hearth.Current || Vector3.Distance(p, Hearth.Front) > 2.8f) return false;
            int n = Embers.Carrying;
            PlaceHud.Prompt = n > 1 ? "E / X: lay " + n + " embers in the hearth" : n == 1 ? "E / X: lay the ember in the hearth" : "E / X: warm your hands";
            if (!WarlockInput.Interact) return true;
            if (n > 0) LayEmbers();
            else { Journal.Nerve += 10f; Toast(Embers.Relit ? "The hearth is roaring. You feel braver already." : Embers.Next); }
            return true;
        }

        public void LayEmbers()
        {
            bool relit = Embers.Lay();
            if (Hearth.Current) Hearth.Current.Fed();
            if (relit) StartCoroutine(Feast());
            else Toast("The fire takes it back, and sits up a little.  " + Journal.LaidCount + " of " + Embers.All.Length + " laid.");
        }

        /// <summary>The ending: the hearth is relit and everyone comes up to the hall, until he next leaves the island.</summary>
        IEnumerator Feast()
        {
            int i = 0;
            foreach (var f in folk)
            {
                if (!f.Fig) continue;                                        // Redmorn will not leave his yard
                var (x, z) = Places[i++ % Places.Length];
                f.At = StandOn(x, z, HavenIsle.CastleFloor, 2.2f);
                f.Fig.transform.SetPositionAndRotation(f.At, Facing(f.At, Build.U(-5f, 0f, -127f)));
                f.BarkUntil = 0f; f.BarkAt = Time.time + 18f + i * 3f;
                Physics.SyncTransforms();                                    // so the next guest doesn't stand in this one
            }
            feasting = true;
            foreach (var l in Embers.Ending) { Toast(l); yield return new WaitForSeconds(5.5f); }
            Toast(Embers.Title + ": relit.  Your nerve goes up by 10. Everyone's here. Go and say hello.");
        }

        /// <summary>The quest's lines in a conversation: Vesper begins it, seven others each know where one ember fell.</summary>
        void HearthMenu(HavenData.Person p)
        {
            if (Embers.Relit) return;
            if (p.Id == Embers.Keeper)
            {
                if (!Embers.Begun)
                    menu.Add(("Why is the feasting hall so cold?", () =>
                    {
                        foreach (var l in Embers.Opening) Say(l);
                        after = () => { Embers.Begin(); Toast(Embers.Title + ": " + Embers.Next); Menu(); };
                    }));
                else menu.Add(("About the hearth", () => { Say(Journal.LaidCount == 0 ? "Still lit. Just. I have been telling it stories." : "It asked after you. It's warmer than it was."); lines.Enqueue(("", Embers.Next)); after = Menu; }));
                return;
            }
            var e = Embers.From(p.Id);
            if (e == null || !Embers.Begun) return;
            if (Embers.Has(e.World)) menu.Add(("I found the ember in " + e.Place, () => { Say(e.Thanks); after = Menu; }));
            else menu.Add(("Vesper says you saw an ember go", () =>
            {
                foreach (var l in e.Lead) Say(l);
                lines.Enqueue(("", e.Way + ". " + e.Deed + "."));
                after = () => { Journal.AddLead(e.World); Menu(); };
            }));
        }

        // ------------------------------------------------------------------ every frame

        void Update()
        {
            seen += Time.deltaTime;
            var w = WarlockController.Current;
            if (!w || RealmGate.InRealm) return;
            if (battle.On) return;
            Journal.Nerve += Time.deltaTime * 0.35f;
            if (journalOpen) { JournalKeys(); return; }
            if (with != null) { Converse(w); return; }

            var p = w.transform.position;
            if (seen > 2f && w.Riding == null && !w.Flying && p.y < 60f) NotePlace(p);
            foreach (var f in folk) Idle(f, p);
            foreach (var b in beasts)
            {
                float d = Vector3.Distance(p, b.At);
                bool show = d < 120f && Time.time > b.HiddenUntil;
                if (b.Fig.gameObject.activeSelf != show) b.Fig.gameObject.SetActive(show);
                if (!show) continue;
                if (d < 26f && Time.time > b.CallAt)      // you hear it before you see it
                {
                    if (b.CallAt > 0f) Sfx.Play("creature-" + b.C.Id, b.At + Vector3.up, 0.5f, 1f, 34f);
                    b.CallAt = Time.time + UnityEngine.Random.Range(b.CallAt > 0f ? 11f : 0.5f, b.CallAt > 0f ? 30f : 4f);
                }
                b.Fig.lookAt = d < 14f ? p + Vector3.up * 1.5f : (Vector3?)null;
                if (d < 9f && b.C.Id != "cove-maw" && b.C.Id != "drop-maw" && b.C.Id != "root-mouth")
                    b.Fig.transform.rotation = Quaternion.Slerp(b.Fig.transform.rotation, Facing(b.At, p), Time.deltaTime * 1.5f);
            }

            if (WarlockInput.OpenJournal && w.Riding == null) { journalOpen = true; listScroll = 0f; Hold(true); Sfx.Cue("page", 0.5f); return; }
            if (w.Riding != null || w.Flying || w.Gliding || PlaceHud.Prompt.Length > 0) { waited = 0f; return; }

            // Things first (they are small), then people, then creatures.
            foreach (var t in things)
            {
                if (Vector3.Distance(p, t.At) > 2.6f) continue;
                var owner = HavenData.FindPerson(t.Owner);
                var s = StepOf(owner);
                if (s == null) continue;
                if (s.Do == "wait") { WaitBy(owner, s, p); return; }
                PlaceHud.Prompt = "E / X: " + s.Take;
                if (WarlockInput.Interact) Take(owner, s, t);
                return;
            }
            waited = 0f;
            if (AtHearth(p)) return;
            if (!hinted && seen > 25f) { hinted = true; if (!Embers.Begun && Journal.EmberCount == 0) Toast(Embers.FirstHint); }
            Folk near = null; float best = 1e9f;
            foreach (var f in folk) { float d = Flat(p, f.At); if (d < (f.Tall > 3f ? 6.5f : 3.2f) && Mathf.Abs(p.y - f.At.y) < 3f && d < best) { best = d; near = f; } }
            if (near != null)
            {
                PlaceHud.Prompt = "E / X: talk to " + near.P.Name;
                if (WarlockInput.Interact) StartTalk(near, w);
                return;
            }
            foreach (var b in beasts)
            {
                if (Time.time < b.HiddenUntil || Vector3.Distance(p, b.At) > 4f) continue;
                bool pal = Journal.Befriended(b.C.Id);
                PlaceHud.Prompt = pal ? "E / X: say hello to the " + b.C.Name : "E / X: face the " + b.C.Name + "  (" + b.C.Temperament + ")";
                if (WarlockInput.Interact)
                {
                    if (pal) { Toast(b.C.Befriend); Journal.Nerve += 6f; Sfx.Play("creature-" + b.C.Id, b.At, 0.7f, 1.1f); b.Fig.flinch = 0.4f; }
                    else Fight(b, w);
                }
                return;
            }
        }

        static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        void NotePlace(Vector3 p)
        {
            float x = p.x, z = -p.z;
            foreach (var pl in HavenIsle.Places)
            {
                if ((pl.x - x) * (pl.x - x) + (pl.z - z) * (pl.z - z) > 64f || Journal.Been(pl.name)) continue;
                Journal.Visit(pl.name);
                Sfx.Cue("found", 0.5f);
                Toast("Found: " + pl.name + "  (" + Journal.PlaceCount + " of " + HavenIsle.Places.Length + ")");
                return;
            }
        }

        void Idle(Folk f, Vector3 p)
        {
            float d = Vector3.Distance(p, f.At);
            if (f.Fig)
            {
                bool show = d < 130f;
                if (f.Fig.gameObject.activeSelf != show) f.Fig.gameObject.SetActive(show);
                f.Fig.lookAt = d < 11f ? p + Vector3.up * 1.6f : (Vector3?)null;
                f.Fig.talking = Time.time < f.BarkUntil;
            }
            if (d < 13f && Time.time > f.BarkAt)
            {
                var pool = Journal.Met(f.P.Id) && UnityEngine.Random.value < 0.2f ? f.P.Reactions["ignored"] : f.P.Barks;
                f.Bark = pool[UnityEngine.Random.Range(0, pool.Length)];
                f.BarkUntil = Time.time + 2.5f + f.Bark.Length * 0.05f;
                f.BarkAt = f.BarkUntil + UnityEngine.Random.Range(9f, 18f);
            }
        }

        void WaitBy(HavenData.Person owner, HavenData.Step s, Vector3 p)
        {
            if (waited <= 0f || Flat(p, waitFrom) > 0.15f || WarlockInput.Fire || WarlockInput.Signature)
            {
                if (waited > 1f) Toast("They noticed. Start again.");
                waitFrom = p; waited = 0.001f;
            }
            waited += Time.deltaTime;
            PlaceHud.Prompt = "Stand still... " + Mathf.CeilToInt(Mathf.Max(0f, s.Secs - waited));
            if (waited < s.Secs) return;
            waited = 0f;
            Advance(owner, "The hive settles.");
        }

        void Take(HavenData.Person owner, HavenData.Step s, Thing t)
        {
            Journal.Gather(owner.Id, t.Step, t.Spot);
            Sfx.Play("pop", t.At, 0.7f);
            MagicFx.Emit(t.At + Vector3.up * 0.5f, new MagicFx.Burst { count = 18, speed = 2.5f, speedJitter = 1.5f, size = 0.12f, life = 0.8f, gravity = -0.2f, a = HavenUi.Gold, b = Color.white, glow = true, radius = 0.3f });
            if (t.Look) Destroy(t.Look.gameObject);
            things.Remove(t);
            int left = things.FindAll(o => o.Owner == owner.Id).Count;
            if (left > 0) Toast(left + " more to go.");
            else Advance(owner, "Done.");
        }

        void Fight(Beast b, WarlockController w, Action<BattleEnd> tell = null)
        {
            Hold(true);
            battle.Begin(b, w, end =>
            {
                Hold(false);
                foughtAt = Time.time;
                tell?.Invoke(end);
                if (end == BattleEnd.CreatureGivesIn) { Journal.Beat(b.C.Id); b.HiddenUntil = Time.time + 240f; }
                if (end == BattleEnd.Befriended) Journal.Befriend(b.C.Id);
                if (end == BattleEnd.WarlockGivesIn) w.Teleport(w.home);
                if (end != BattleEnd.CreatureGivesIn && end != BattleEnd.Befriended) return;
                foreach (var p in HavenData.People)
                {
                    var s = StepOf(p);
                    if (s != null && s.Do == "battle" && s.Creature == b.C.Id) Advance(p, "That settles that.");
                }
            });
        }

        // For HavenTour, the scripted check.
        public IEnumerator TourTalk(string id)
        {
            var f = folk.Find(o => o.P.Id == id);
            Beside(f.At, f.Tall > 3f ? 6f : 2.4f);
            yield return new WaitForSeconds(0.6f);
            Debug.Log($"Elsewhere tour: {f.P.Name} at {f.At}, warlock at {WarlockController.Current.transform.position}");
            StartTalk(f, WarlockController.Current);
        }
        public void TourStop() { if (with != null) Close(); }
        public void TourFight(Beast b, Action<BattleEnd> done)
        {
            b.HiddenUntil = 0f; b.Fig.gameObject.SetActive(true);
            Beside(b.At, 3.4f);
            Fight(b, WarlockController.Current, done);
        }
        static void Beside(Vector3 at, float gap)
        {
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6f;
                var from = at + new Vector3(Mathf.Cos(a) * gap, 1.8f, Mathf.Sin(a) * gap);
                if (!Physics.Raycast(from, Vector3.down, out var hit, 3.2f, Solid, QueryTriggerInteraction.Ignore)) continue;
                if (Physics.CheckCapsule(hit.point + Vector3.up * 0.7f, hit.point + Vector3.up * 1.5f, 0.4f, Solid, QueryTriggerInteraction.Ignore)) continue;
                WarlockController.Current.Teleport(hit.point + Vector3.up * 0.05f);
                return;
            }
            Debug.LogWarning("Elsewhere tour: nowhere to stand beside " + at);
            WarlockController.Current.Teleport(at + Vector3.up * 0.5f);
        }

        /// <summary>Takes the controls and the mouse for a panel, or gives them back.</summary>
        void Hold(bool on)
        {
            WarlockInput.Modal = on;
            var w = WarlockController.Current;
            if (on)
            {
                Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
                wasFirstPerson = w && w.cam && w.cam.view == View.FirstPerson;
                if (wasFirstPerson && !journalOpen) w.SetFirstPerson(false);
            }
            else
            {
                Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
                WarlockCamera.Stage = null;
                if (wasFirstPerson && w) w.SetFirstPerson(true);
            }
        }

        // ------------------------------------------------------------------ talking

        static string One(string[] a) => a[UnityEngine.Random.Range(0, a.Length)];

        void StartTalk(Folk f, WarlockController w)
        {
            with = f;
            f.BarkUntil = 0f;
            Hold(true);
            // Over the warlock's shoulder, on whichever side has a clear view.
            Vector3 p = w.transform.position, dir = f.At - p; dir.y = 0f; dir.Normalize();
            float k = f.Tall > 3f ? 2.6f : 1f;
            Vector3 look = f.At + Vector3.up * f.Tall * (k > 1f ? 0.55f : 0.8f), at = look;
            foreach (float side in new[] { 1f, -1f })
            {
                at = p + Vector3.Cross(Vector3.up, dir) * side * 0.95f * k - dir * 1.3f * k + Vector3.up * (1.75f + (k - 1f) * 0.7f);
                if (!Physics.Linecast(look, at, Solid, QueryTriggerInteraction.Ignore)) break;
            }
            WarlockCamera.Stage = (at, look);

            var r = f.P.Reactions;
            bool first = Journal.Meet(f.P.Id);
            string hello = feasting && Embers.Feast.TryGetValue(f.P.Id, out var toastLine) ? toastLine
                : Journal.Nerve < Journal.NerveMax * 0.4f ? One(r["low_health"])
                : Time.time - foughtAt < 90f ? One(r["after_battle"])
                : Mats.Current == Theme.GothicNight && !first && UnityEngine.Random.value < 0.5f ? One(r["night"]) : One(r["greet"]);
            lines.Enqueue((f.P.Name, hello));
            after = Menu;
        }

        void Say(string t) => lines.Enqueue((with.P.Name, t));

        void Menu()
        {
            menu.Clear(); choice = 0;
            var p = with.P;
            HearthMenu(p);
            // Someone else's favour can end here (Quill's message for Elowen).
            foreach (var other in HavenData.People)
            {
                var s = StepOf(other);
                if (s == null || s.Do != "talk" || s.To != p.Id) continue;
                menu.Add((s.Text, () =>
                {
                    lines.Enqueue(("You", s.Say[0]));
                    for (int i = 1; i < s.Say.Length; i++) Say(s.Say[i]);
                    after = () => { Advance(other, "Message delivered."); Menu(); };
                }));
            }
            if (!Journal.Asked(p.Id))
                menu.Add(("Can I help with anything?", () =>
                {
                    Say(p.Favour.Ask);
                    after = () => { Journal.Ask(p.Id); PlaceThings(p); Toast("Favour: " + p.Favour.Title + ". " + p.Favour.Steps[0].Text + "."); Menu(); };
                }));
            else if (!Journal.Done(p.Id))
            {
                var s = StepOf(p);
                if (s == null)
                    menu.Insert(0, ("It's done. (" + p.Favour.Title + ")", () =>
                    {
                        Say(One(p.Reactions["gift"]));
                        after = () =>
                        {
                            Journal.Finish(p.Id);
                            Sfx.Cue("favour-done", 0.7f);
                            Toast("Keepsake: " + p.Favour.Keepsake + ". " + p.Favour.About + " Your nerve goes up by 3.");
                            Menu();
                        };
                    }));
                else menu.Add(("What was it you needed?", () => { Say(p.Favour.Ask); lines.Enqueue(("", s.Text + ".")); after = Menu; }));
            }
            menu.Add(("Sit and listen a while", () => { Monologue(p); after = Menu; }));
            int next = p.Rumours.FindIndex(x => !Journal.Heard(p.Id, p.Rumours.IndexOf(x)));
            menu.Add((next >= 0 ? "Heard anything lately?" : "Heard anything lately?  (all 12 heard)", () =>
            {
                int i = next >= 0 ? next : UnityEngine.Random.Range(0, p.Rumours.Count);
                Say(p.Rumours[i].Text);
                Journal.Hear(p.Id, i);
                after = Menu;
            }));
            menu.Add(("Goodbye", Goodbye));
        }

        void Monologue(HavenData.Person p)
        {
            string key = Journal.Done(p.Id) && !Journal.Told(p.Id + ":after_favour") ? "after_favour"
                : Time.time - returnedAt < 300f ? "warlock_returns_from_portal"
                : Mats.Current == Theme.GothicNight ? "night" : "idle_day";
            foreach (var l in p.Monologues[key]) Say(l);
            Journal.Tell(p.Id + ":" + key);
            Journal.Nerve += 10f;   // a sit down does him good
        }

        void Goodbye() { menu.Clear(); Say(One(with.P.Reactions["farewell"])); after = Close; }

        void Close()
        {
            if (with != null && with.Fig) with.Fig.talking = false;
            with.BarkAt = Time.time + 12f;
            with = null; line = null; lines.Clear(); menu.Clear(); after = null;
            Hold(false);
        }

        bool Reading => line.HasValue || lines.Count > 0;

        void Converse(WarlockController w)
        {
            w.transform.rotation = Quaternion.Slerp(w.transform.rotation, Facing(w.transform.position, with.At), Time.deltaTime * 8f);
            if (with.Fig)
            {
                with.Fig.lookAt = w.transform.position + Vector3.up * 1.6f;
                with.Fig.transform.rotation = Quaternion.Slerp(with.Fig.transform.rotation, Facing(with.At, w.transform.position), Time.deltaTime * 4f);
            }
            if (!line.HasValue && lines.Count > 0) { line = lines.Dequeue(); typed = 0f; }
            if (line.HasValue)
            {
                var l = line.Value;
                typed += Time.deltaTime * 55f;
                if (with.Fig) with.Fig.talking = l.who == with.P.Name && typed < l.text.Length;
                if (WarlockInput.MenuBack && lines.Count > 0) { lines.Clear(); typed = 9999f; }   // skip a long talk
                else if (WarlockInput.MenuOk || clicked)
                {
                    if (typed < l.text.Length) typed = 9999f;
                    else NextLine();
                }
                clicked = false;
                return;
            }
            Choose(menu.Count);
            if (WarlockInput.MenuBack) { Goodbye(); return; }
            if (WarlockInput.MenuOk && menu.Count > 0) menu[choice].go();
        }
        bool clicked;

        void NextLine()
        {
            line = null;
            if (lines.Count > 0) return;
            var a = after; after = null;
            a?.Invoke();
        }

        void Choose(int n)
        {
            if (n == 0) return;
            choice = (choice + WarlockInput.MenuY + n) % n;
            if (WarlockInput.Pick > 0 && WarlockInput.Pick <= n) choice = WarlockInput.Pick - 1;
        }

        // ------------------------------------------------------------------ on screen

        static readonly string[] Pages = { "The hearth", "Islanders", "Favours", "Rumours", "Creatures", "Places" };

        void JournalKeys()
        {
            if (WarlockInput.MenuX != 0) { page = (page + WarlockInput.MenuX + Pages.Length) % Pages.Length; listScroll = 0f; Sfx.Cue("page", 0.5f); }
            if (WarlockInput.MenuY != 0) listScroll = Mathf.Max(0f, listScroll + WarlockInput.MenuY * 90f);
            if (WarlockInput.MenuBack || WarlockInput.OpenJournal) CloseJournal();
        }
        void CloseJournal() { journalOpen = false; Hold(false); }

        void OnGUI()
        {
            if (RealmGate.InRealm) return;
            HavenUi.Begin();
            if (!battle.On && !journalOpen && with == null) Barks();
            if (with != null) TalkPanel();
            if (journalOpen) JournalPanel();
            if (!battle.On && Time.time < toastUntil)
            {
                float h = HavenUi.Tall(toast, 17, 560f) + 22f;
                var r = new Rect(HavenUi.W * 0.5f - 300f, 20f, 600f, h);
                HavenUi.Panel(r);
                HavenUi.Text(new Rect(r.x + 20f, r.y, r.width - 40f, h), toast, 17, HavenUi.Paper, false, TextAnchor.MiddleCenter);
            }
            HavenUi.End();
        }

        /// <summary>What they mutter as he goes by, over their heads.</summary>
        void Barks()
        {
            var cam = Look.Cam;
            if (!cam) return;
            float k = HavenUi.H / Screen.height;
            foreach (var f in folk)
            {
                if (Time.time > f.BarkUntil || Vector3.Distance(cam.transform.position, f.At) > 24f) continue;
                var s = cam.WorldToScreenPoint(f.At + Vector3.up * (f.Tall + 0.35f));
                if (s.z < 0.5f) continue;
                float wide = 300f, tall = HavenUi.Tall(f.Bark, 15, wide - 24f) + 14f;
                var r = new Rect(s.x * k - wide * 0.5f, (Screen.height - s.y) * k - tall, wide, tall);
                HavenUi.Fill(r, new Color(HavenUi.Ink.r, HavenUi.Ink.g, HavenUi.Ink.b, 0.72f));
                HavenUi.Text(new Rect(r.x + 12f, r.y, r.width - 24f, r.height), f.Bark, 15, HavenUi.Paper, false, TextAnchor.MiddleCenter);
            }
        }

        void TalkPanel()
        {
            float wide = Mathf.Min(900f, HavenUi.W - 40f), x = HavenUi.W * 0.5f - wide * 0.5f;
            if (Reading || menu.Count == 0)
            {
                var r = new Rect(x, 530f, wide, 160f);
                HavenUi.Panel(r);
                if (!line.HasValue) return;
                var l = line.Value;
                HavenUi.Text(new Rect(x + 26f, 544f, wide - 52f, 28f), l.who, 20, HavenUi.Gold, true);
                if (l.who == with.P.Name) HavenUi.Text(new Rect(x + 26f, 547f, wide - 52f, 24f), with.P.Role, 14, HavenUi.Dim, false, TextAnchor.UpperRight);
                HavenUi.Text(new Rect(x + 26f, 578f, wide - 52f, 80f), l.text.Substring(0, Mathf.Clamp((int)typed, 0, l.text.Length)), 20, HavenUi.Paper);
                HavenUi.Text(new Rect(x + 26f, 662f, wide - 52f, 20f), lines.Count > 1 ? "E / A: next     Q / B: skip" : "E / A: next", 13, HavenUi.Dim, false, TextAnchor.UpperRight);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) clicked = true;
                return;
            }
            float h = 58f + menu.Count * 36f;
            var m = new Rect(x, 690f - h, wide, h);
            HavenUi.Panel(m);
            HavenUi.Text(new Rect(x + 26f, m.y + 12f, wide - 52f, 28f), with.P.Name + ",  " + with.P.Role.ToLowerInvariant(), 18, HavenUi.Gold, true);
            for (int i = 0; i < menu.Count; i++)
                if (HavenUi.Row(new Rect(x + 16f, m.y + 46f + i * 36f, wide - 32f, 34f), menu[i].label, i == choice)) { choice = i; menu[i].go(); return; }
        }

        void JournalPanel()
        {
            float wide = Mathf.Min(1000f, HavenUi.W - 40f), x = HavenUi.W * 0.5f - wide * 0.5f;
            var r = new Rect(x, 40f, wide, 640f);
            HavenUi.Panel(r);
            HavenUi.Text(new Rect(x + 28f, 56f, 400f, 36f), "The warlock's journal", 26, HavenUi.Gold, true);
            HavenUi.Bar(new Rect(x + wide - 268f, 62f, 240f, 24f), Journal.Nerve / Journal.NerveMax, HavenUi.Teal * 0.7f, "Nerve " + Mathf.RoundToInt(Journal.Nerve) + " / " + Journal.NerveMax);
            for (int i = 0; i < Pages.Length; i++)
                if (HavenUi.Row(new Rect(x + 24f + i * 150f, 104f, 144f, 32f), Pages[i], i == page)) { page = i; listScroll = 0f; }

            var rows = JournalRows();
            var view = new Rect(x + 28f, 152f, wide - 56f, 480f);
            GUI.BeginGroup(view);
            float y = -listScroll;
            foreach (var (head, text, bright) in rows)
            {
                float th = text.Length > 0 ? HavenUi.Tall(text, 16, view.width - 20f) : 0f;
                if (y > -140f && y < view.height)
                {
                    HavenUi.Text(new Rect(0f, y, view.width - 20f, 24f), head, 17, bright ? HavenUi.Paper : HavenUi.Dim, true);
                    if (th > 0f) HavenUi.Text(new Rect(0f, y + 23f, view.width - 20f, th + 4f), text, 16, HavenUi.Dim);
                }
                y += 36f + th;
            }
            GUI.EndGroup();
            float total = y + listScroll;
            if (Event.current.type == EventType.ScrollWheel) listScroll += Event.current.delta.y * 18f;
            listScroll = Mathf.Clamp(listScroll, 0f, Mathf.Max(0f, total - view.height));
            HavenUi.Text(new Rect(x + 28f, 644f, wide - 56f, 22f), "A and D: pages     W and S: scroll     Tab / View: close", 14, HavenUi.Dim, false, TextAnchor.MiddleCenter);
        }

        List<(string head, string text, bool bright)> JournalRows()
        {
            var rows = new List<(string, string, bool)>();
            string Name(string id) => HavenData.FindPerson(id)?.Name ?? (id == "warlock" ? "you" : "the " + id);
            switch (page)
            {
                case 0:
                    rows.Add((Embers.Title, Embers.Next, true));
                    foreach (var e in Embers.All)
                    {
                        bool got = Embers.Has(e.World), lead = Journal.HasLead(e.World);
                        rows.Add(got ? ("The ember from " + e.Place + (Journal.Laid(e.World) ? "" : ",  still in your pocket"), e.Gift + ". " + e.GiftAbout, true)
                            : lead ? ("An ember in " + e.Place, e.Deed + ". " + e.Way + ".", true)
                            : ("An ember, somewhere", Embers.Begun ? "Ask " + HavenData.FindPerson(e.Giver)?.Name + "." : "", false));
                    }
                    break;
                case 1:
                    foreach (var p in HavenData.People)
                    {
                        if (!Journal.Met(p.Id)) { rows.Add(("Someone you haven't met", "", false)); continue; }
                        int heard = 0; for (int i = 0; i < p.Rumours.Count; i++) if (Journal.Heard(p.Id, i)) heard++;
                        rows.Add((p.Name + ",  " + p.Role.ToLowerInvariant(), (Journal.Done(p.Id) ? "A friend. Gave you: " + p.Favour.Keepsake + ". " + p.Favour.About : Journal.Asked(p.Id) ? "Waiting on a favour." : "You've met.") + "  Rumours heard: " + heard + " of 12.", true));
                    }
                    break;
                case 2:
                    foreach (var p in HavenData.People)
                    {
                        if (!Journal.Asked(p.Id)) continue;
                        var s = StepOf(p);
                        rows.Add((p.Favour.Title + "  (" + p.Name + ")", Journal.Done(p.Id) ? "Done. " + p.Favour.Keepsake + "." : s != null ? s.Text + "." : "Go back to " + p.Name + ".", !Journal.Done(p.Id)));
                    }
                    if (rows.Count == 0) rows.Add(("Nobody has asked you for anything yet", "Talk to the islanders and offer to help.", false));
                    break;
                case 3:
                    foreach (var p in HavenData.People)
                        for (int i = 0; i < p.Rumours.Count; i++)
                        {
                            if (!Journal.Heard(p.Id, i)) continue;
                            var q = p.Rumours[i];
                            // Do someone a favour and they'll tell you how much of it was true.
                            string truth = !Journal.Done(p.Id) ? "" : q.Truth == "true" ? "  True, they admit." : q.Truth == "false" ? "  Made up, they admit." : "  Even they aren't sure.";
                            rows.Add((p.Name + ", about " + Name(q.About), q.Text + truth, true));
                        }
                    if (rows.Count == 0) rows.Add(("No rumours yet", "Ask an islander if they've heard anything lately.", false));
                    break;
                case 4:
                    foreach (var c in HavenData.Companions)
                        if (Journal.Befriended(c.Id)) rows.Add((c.Name + ",  friend", c.Description, true));
                    foreach (var g in Journal.Spotted.GroupBy(s => s.Split('|')[0]))
                        rows.Add(("Seen in " + (Embers.Of(g.Key)?.Place ?? g.Key), string.Join(", ", g.Select(s => s.Substring(s.IndexOf('|') + 1))) + ".", true));
                    foreach (var c in HavenData.Creatures)
                    {
                        bool pal = Journal.Befriended(c.Id), beat = Journal.Beaten(c.Id);
                        rows.Add(pal || beat ? (c.Name + ",  " + (pal ? "friend" : "seen off"), c.Description, true)
                            : ("Something in the " + (c.Area == "castle" ? "castle cellars" : c.Area == "sea" ? "shallows" : c.Area == "cliff" ? "cliffs" : "farmyard"), "", false));
                    }
                    break;
                default:
                    foreach (var pl in HavenIsle.Places) rows.Add(Journal.Been(pl.name) ? (pl.name, pl.about, true) : ("Somewhere you haven't been", "", false));
                    break;
            }
            return rows;
        }
    }
}
