using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// Shows a creature battle where the two of them stand: the camera swings side-on, the creature says what
    /// it is about to do, and each spell plays out in the world. The rules are all in BattleCore.
    /// </summary>
    public class BattleStage : MonoBehaviour
    {
        public bool On { get; private set; }
        static BattleStage last;
        /// <summary>True while any battle is on (the music listens).</summary>
        public static bool Fighting => last && last.On;
        BattleCore core;
        HavenLife.Beast foe;
        WarlockController me;
        HavenFigure chicken;
        string line = "";
        bool choosing, waiting, go;
        int choice;
        float shownFoe, shownNerve, shownTrust, toFoe, toNerve, toTrust;   // the bars, and what they are easing to
        Action<BattleEnd> done;

        struct Row { public Spell Spell; public string Name, About; }
        int cols = 2;
        readonly List<Row> rows = new List<Row>();
        /// <summary>The scripted play-test sets this to choose for itself.</summary>
        public static Func<BattleCore, Spell> Auto;

        public void Begin(HavenLife.Beast b, WarlockController w, Action<BattleEnd> whenDone)
        {
            last = this;
            Sfx.Cue("battle-start", 0.75f);
            On = true; foe = b; me = w; done = whenDone; choice = 0; line = "";
            int max = Journal.NerveMax;
            core = new BattleCore(b.C.Moves, b.C.Nerve, b.C.Power, b.C.Kind, Mathf.Clamp(Mathf.RoundToInt(Journal.Nerve), 10, max), max,
                HavenData.LastFriend != null, (uint)UnityEngine.Random.Range(1, int.MaxValue), Embers.Undertow, Embers.Starfall);
            shownFoe = toFoe = core.Foe; shownNerve = toNerve = core.Nerve; shownTrust = toTrust = 0f;

            bool tea = !w.Appearance || w.Appearance.Current.Name.Contains("Commuter");
            rows.Clear();
            rows.Add(new Row { Spell = Spell.Fireball, Name = "Fireball", About = "Reliable. It will take it personally." });
            rows.Add(new Row { Spell = Spell.Signature, Name = tea ? "Earl Grey Catastrophe" : "Motion Carried", About = "Twice as strong. Needs three turns to brew again." });
            rows.Add(new Row { Spell = Spell.Ward, Name = tea ? "Raise the newspaper" : "Point of order", About = "Stops most of what's coming. Stops a heavy blow cold." });
            rows.Add(new Row { Spell = Spell.Kindness, Name = "A kind word", About = "Wins trust. Best when it isn't trying to hurt you." });
            rows.Add(new Row { Spell = Spell.Chicken, Name = "Make it a chicken", About = "Once. Two turns of clucking." });
            rows.Add(new Row { Spell = Spell.CallFriend, Name = "Call a friend", About = HavenData.LastFriend != null ? "Once. The " + HavenData.LastFriend.Name + " comes to help." : "Befriend a creature first." });
            if (Embers.Undertow) rows.Add(new Row { Spell = Spell.Undertow, Name = "Undertow", About = "Once. A cold wave from the Wend. It forgets what it was about to do." });
            if (Embers.Starfall) rows.Add(new Row { Spell = Spell.Starfall, Name = "Starfall", About = "Once. Your strongest spell. Guarding won't save it." });
            cols = rows.Count > 8 ? 3 : 2;
            rows.Add(new Row { Spell = Spell.SlipAway, Name = "Slip away", About = "No shame in it." });
            StartCoroutine(Run());
        }

        void OnDisable()
        {
            if (!On) return;       // the scene is closing, or he was carried off mid-battle
            On = false;
            WarlockInput.Modal = false;
            WarlockCamera.Stage = null;
        }

        Vector3 FoeMiddle => foe.At + Vector3.up * foe.Fig.height * 0.55f;
        Vector3 Hand => me.Appearance && me.Appearance.Active ? me.Appearance.Active.SpellHead() : me.transform.position + Vector3.up * 1.4f + me.transform.forward * 0.6f;

        void Frame()
        {
            const int solid = ~(1 << 2);
            Vector3 a = me.transform.position, b = foe.At, dir = b - a; dir.y = 0f;
            float gap = dir.magnitude; dir = gap > 0.05f ? dir / gap : me.transform.forward;
            // Too close for a duel: he steps back if there is firm, clear ground behind him.
            if (gap < 3.4f)
            {
                Vector3 back = b - dir * 3.6f;
                if (Physics.Raycast(back + Vector3.up * 1.6f, Vector3.down, out var g, 2.4f, solid, QueryTriggerInteraction.Ignore)
                    && !Physics.CheckCapsule(g.point + Vector3.up * 0.7f, g.point + Vector3.up * 1.5f, 0.4f, solid, QueryTriggerInteraction.Ignore))
                { me.Teleport(g.point + Vector3.up * 0.05f); a = me.transform.position; }
            }
            foe.Fig.transform.rotation = Quaternion.LookRotation(-dir);
            Vector3 mid = Vector3.Lerp(a, b, 0.55f) + Vector3.up * 1.0f, side = Vector3.Cross(Vector3.up, dir), best = mid + Vector3.up * 5f - dir * 2f;
            float room = -1f;
            foreach (var way in new[] { side - dir * 0.75f, -side - dir * 0.75f, side, -side, -dir + Vector3.up * 0.3f })
            {
                var d = (way.normalized + Vector3.up * 0.28f).normalized;
                float r = Physics.SphereCast(mid, 0.25f, d, out var hit, 5.6f, solid, QueryTriggerInteraction.Ignore) ? hit.distance : 5.6f;
                if (r > room + 0.4f) { room = r; best = mid + d * Mathf.Max(1.5f, r - 0.2f); }
            }
            WarlockCamera.Stage = (best, mid);
        }

        IEnumerator Run()
        {
            Frame();
            yield return new WaitForSeconds(0.5f);
            Voice(0.8f);
            foreach (var l in foe.C.Start) yield return Read(l);
            while (core.End == BattleEnd.None)
            {
                line = "";
                go = false; choosing = true;
                if (!core.Can(rows[choice].Spell)) choice = 0;
                while (!go) { if (Auto != null) { choice = rows.FindIndex(r => r.Spell == Auto(core)); go = true; } yield return null; }
                choosing = go = false;
                var intended = core.Moves[core.Intent];
                core.Play(rows[choice].Spell);
                foreach (var e in core.Log.ToArray()) yield return Show(e, intended);
                toFoe = core.Foe; toNerve = core.Nerve; toTrust = core.Trust;
            }
            foe.Fig.lookAt = null;
            Drop(false);
            var c = foe.C;
            switch (core.End)
            {
                case BattleEnd.CreatureGivesIn:
                    Sfx.Cue("battle-won", 0.7f);
                    for (float t = 0f; t < 1f; t += Time.deltaTime * 1.5f) { foe.Fig.slump = t; yield return null; }
                    foreach (var l in c.CreatureLost) yield return Read(l);
                    MagicFx.Emit(FoeMiddle, Puff(new Color(0.8f, 0.78f, 0.85f, 0.8f), false));
                    foe.Fig.gameObject.SetActive(false);
                    foe.Fig.slump = 0f;
                    break;
                case BattleEnd.Befriended:
                    MagicFx.Emit(FoeMiddle, Puff(HavenUi.Gold, true));
                    Sfx.Cue("battle-friend", 0.75f);
                    yield return Read(c.Befriend);
                    yield return Read("The " + c.Name + " is a friend now. It will come if you call.");
                    break;
                case BattleEnd.WarlockGivesIn:
                    Sfx.Cue("battle-lost", 0.7f);
                    foreach (var l in c.CreatureWon) yield return Read(l);
                    yield return Read("You decide you were just leaving.");
                    break;
                default: yield return Read("You remember something important, somewhere else."); break;
            }
            Journal.Nerve = core.End == BattleEnd.WarlockGivesIn ? Journal.NerveMax * 0.35f : core.Nerve;
            Journal.Write();
            On = false;
            var tell = done; done = null;
            tell?.Invoke(core.End);
        }

        IEnumerator Read(string text)
        {
            line = text; go = false; waiting = true;
            float t = 0f;
            while (!go) { t += Time.deltaTime; if (Auto != null && t > 0.6f) go = true; yield return null; }
            waiting = false;
        }

        static MagicFx.Burst Puff(Color c, bool glow) => new MagicFx.Burst
        { count = 34, speed = 3f, speedJitter = 2f, size = glow ? 0.16f : 0.5f, life = 1f, gravity = glow ? -0.1f : -0.05f, drag = 1.5f, a = c, b = Color.white, glow = glow, radius = 0.4f };

        IEnumerator Bolt(string mat, float size, Vector3 from, Vector3 to, float arc, Color c)
        {
            var mb = new MeshBuilder(); mb.Sphere(Vector3.zero, size, 12, 8);
            var go = Build.Piece(null, "Battle bolt", mb, mat, from, Quaternion.identity, "a spell");
            go.layer = 2;
            var trail = MagicFx.Trail(go.transform, c, Color.white, 60f, size * 0.9f, 0.45f, 0f, true);
            float time = Mathf.Clamp(Vector3.Distance(from, to) / 11f, 0.25f, 0.8f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / time) { go.transform.position = Vector3.Lerp(from, to, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * arc; yield return null; }
            MagicFx.Detach(trail, 1f);
            Destroy(go);
            MagicFx.Emit(to, Puff(c, true));
            MagicFx.Flash(to, c, 9f, 5f, 0.5f);
        }

        IEnumerator Cast()
        {
            bool thrown = false;
            var look = me.Appearance ? me.Appearance.Active : null;
            if (look != null && look.TryCast(_ => thrown = true))
                for (float t = 0f; !thrown && t < 1.2f; t += Time.deltaTime) yield return null;
            else yield return new WaitForSeconds(0.25f);
        }

        IEnumerator Show(BattleCore.Event e, BattleCore.Move intended)
        {
            string it = "The " + foe.C.Name;
            float hold = 1.0f;
            var small = new Color(1f, 0.55f, 0.2f);
            if (e.Who == "warlock" || e.Who == "friend")
                switch (e.What)
                {
                    case "fireball":
                        line = "Fireball. " + it + " loses " + e.Amount + ".";
                        yield return Cast();
                        Sfx.Play("fire-cast", me.transform.position, 0.8f);
                        yield return Bolt("fireball", 0.16f, Hand, FoeMiddle, 0.3f, small);
                        Sfx.Play("fire-burst", foe.At, 0.8f); Hit(e.Amount, 0.25f); break;
                    case "signature":
                        line = rows[1].Name + "! " + it + " loses " + e.Amount + ".";
                        bool tea = rows[1].Name.StartsWith("Earl");
                        yield return Cast();
                        yield return Bolt(tea ? "koigold" : "nova", 0.3f, Hand, FoeMiddle, 1.2f, tea ? new Color(0.3f, 0.9f, 0.9f) : new Color(0.7f, 0.4f, 1f));
                        Sfx.Play(tea ? "splash" : "boom", foe.At, 0.9f);
                        Hit(e.Amount, 0.6f); break;
                    case "undertow":
                    {
                        line = "Undertow. A cold wave goes through. " + it + " loses " + e.Amount + ".";
                        yield return Cast();
                        Sfx.Play("splash", foe.At, 0.9f);
                        MagicFx.Ring(foe.At + Vector3.up * 0.2f, Quaternion.identity, "fairyteal", 0.4f, 3f, 0.9f);
                        MagicFx.Emit(foe.At + Vector3.up * 0.2f, new MagicFx.Burst { count = 70, speed = 6f, speedJitter = 2f, size = 0.3f, life = 1.1f, gravity = 0.8f, dir = Vector3.up, spread = 35f, a = new Color(0.3f, 0.9f, 0.9f), b = Color.white, glow = true, radius = 0.8f });
                        Hit(e.Amount, 0.4f); break;
                    }
                    case "starfall":
                        line = "Starfall. " + it + " loses " + e.Amount + ".";
                        yield return Cast();
                        for (int i = 0; i < 3; i++)
                        {
                            Sfx.Play("whoosh", foe.At, 0.6f, 1.2f + i * 0.15f);
                            yield return Bolt("fairygold", 0.14f + i * 0.05f, FoeMiddle + new Vector3(i - 1f, 7f, 1f - i), FoeMiddle, 0f, HavenUi.Gold);
                        }
                        Sfx.Play("boom", foe.At, 0.9f);
                        Hit(e.Amount, 0.7f); break;
                    case "ward":
                        line = rows[2].Name + ".";
                        MagicFx.Ring(me.transform.position + Vector3.up * 0.9f, Quaternion.identity, "fairyteal", 0.5f, 1.4f, 0.9f);
                        Sfx.Play("ward", me.transform.position, 0.6f); break;
                    case "kindness":
                        line = "You say something kind. Trust goes up by " + e.Amount + "."; toTrust = core.Trust;
                        MagicFx.Emit(FoeMiddle + Vector3.up * 0.4f, Puff(HavenUi.Gold, true)); Sfx.Cue("kindness", 0.6f); break;
                    case "chicken":
                        line = it + " is now a chicken.";
                        yield return Cast();
                        MagicFx.Emit(FoeMiddle, Puff(new Color(0.95f, 0.9f, 1f, 0.9f), false));
                        Sfx.Play("chicken", foe.At, 1f); Drop(true); break;
                    case "friend":
                    {
                        var pal = HavenData.LastFriend;
                        line = "The " + pal.Name + " barrels in. " + it + " loses " + e.Amount + ".";
                        var f = HavenFigure.Make(transform, pal.Id, pal.Art);
                        Vector3 from = me.transform.position - me.transform.forward * 2f, to = Vector3.Lerp(me.transform.position, foe.At, 0.75f);
                        f.transform.rotation = Quaternion.LookRotation(new Vector3(to.x - from.x, 0f, to.z - from.z));
                        for (float t = 0f; t < 1f; t += Time.deltaTime * 1.6f) { f.transform.position = Vector3.Lerp(from, to, t) + Vector3.up * Mathf.Abs(Mathf.Sin(t * 9f)) * 0.4f; yield return null; }
                        f.lunge = 1f;
                        Hit(e.Amount, 0.3f); Sfx.Play("creature-" + pal.Id, f.transform.position, 0.8f); Sfx.Play("hit", foe.At, 0.8f);
                        yield return new WaitForSeconds(0.7f);
                        MagicFx.Emit(f.transform.position + Vector3.up * 0.6f, Puff(HavenUi.Teal, true));
                        Destroy(f.gameObject);
                        break;
                    }
                    case "heal": line = "That cheers you up. Nerve goes up by " + e.Amount + "."; toNerve += e.Amount; Sfx.Cue("heal", 0.5f); break;
                    case "slip": line = ""; hold = 0.1f; break;
                }
            else
                switch (e.What)
                {
                    case "strike": case "heavy": case "drain":
                        line = intended.Name + ". You lose " + e.Amount + " nerve.";
                        foe.Fig.lunge = 1f;
                        Voice(e.What == "heavy" ? 1f : 0.7f);
                        yield return new WaitForSeconds(0.35f);
                        toNerve = Mathf.Max(0f, toNerve - e.Amount);
                        MagicFx.Emit(me.transform.position + Vector3.up * 1.1f, Puff(e.What == "drain" ? new Color(0.5f, 0.2f, 0.7f) : new Color(0.9f, 0.85f, 0.7f), true));
                        MagicFx.Shake(e.What == "heavy" ? 0.7f : 0.3f);
                        Sfx.Play(e.What == "heavy" ? "hit-heavy" : e.What == "drain" ? "drain" : "hit", me.transform.position, 0.8f); break;
                    case "heal": line = it + " gets " + e.Amount + " back."; toFoe += e.Amount; hold = 0.7f; break;
                    case "hinder": line = intended.Name + ". Your next spell will be half as strong."; foe.Fig.lunge = 0.6f; Sfx.Play("hinder", me.transform.position, 0.6f); break;
                    case "warded": line = intended.Name + ". It slides off you."; Sfx.Play("ward-hit", me.transform.position, 0.7f); break;
                    case "guard": line = intended.Name + ". It holds back."; break;
                    case "staggered": line = it + " hits the ward and staggers."; foe.Fig.flinch = 1f; Sfx.Play("ward-hit", foe.At, 0.9f, 0.8f); break;
                    case "swept": line = "The water carries off whatever it was about to do."; foe.Fig.flinch = 1f; break;
                    case "dazed": line = it + " is still dazed."; break;
                    case "cluck": line = "Cluck."; Sfx.Play("cluck", foe.At, 0.9f); if (core.ChickenTurns == 0) { hold = 1.2f; yield return new WaitForSeconds(0.5f); MagicFx.Emit(FoeMiddle, Puff(new Color(0.95f, 0.9f, 1f, 0.9f), false)); Drop(false); } break;
                }
            for (float t = 0f; t < hold; t += Time.deltaTime) { if (go) break; yield return null; }
            go = false;
        }

        void Hit(int amount, float shake) { toFoe = Mathf.Max(0f, toFoe - amount); toTrust = Mathf.Min(toTrust, core.Trust); foe.Fig.flinch = 1f; if (chicken) chicken.flinch = 1f; MagicFx.Shake(shake); }

        /// <summary>The creature's own call (a cluck, if it is a chicken just now).</summary>
        void Voice(float volume) => Sfx.Play(chicken ? "cluck" : "creature-" + foe.C.Id, foe.At + Vector3.up, volume);

        /// <summary>Turns it into a chicken, or back.</summary>
        void Drop(bool toChicken)
        {
            if (toChicken && !chicken)
            {
                chicken = HavenFigure.Make(foe.Fig.transform, "chicken", HavenData.FindCreature("guard-fledgling").Art);
                foe.Fig.Model.gameObject.SetActive(false);
            }
            else if (!toChicken && chicken) { Destroy(chicken.gameObject); chicken = null; foe.Fig.Model.gameObject.SetActive(true); }
        }

        void Update()
        {
            if (!On) return;
            var w = me;
            var d = foe.At - w.transform.position; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) w.transform.rotation = Quaternion.Slerp(w.transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 8f);
            foe.Fig.lookAt = w.transform.position + Vector3.up * 1.3f;
            shownFoe = Mathf.MoveTowards(shownFoe, toFoe, Time.deltaTime * 14f);
            shownNerve = Mathf.MoveTowards(shownNerve, toNerve, Time.deltaTime * 14f);
            shownTrust = Mathf.MoveTowards(shownTrust, toTrust, Time.deltaTime * 45f);
            if (choosing)
            {
                int n = rows.Count;
                int step = WarlockInput.MenuY * cols + WarlockInput.MenuX;
                if (step != 0) choice = Mathf.Clamp(choice + step, 0, n - 1);
                if (WarlockInput.Pick > 0 && WarlockInput.Pick <= n) choice = WarlockInput.Pick - 1;
                if (WarlockInput.MenuOk && core.Can(rows[choice].Spell)) go = true;
            }
            else if (WarlockInput.MenuOk) go = true;
        }

        static string Plain(string does) => does switch
        {
            "strike" => "It means to hurt you",
            "heavy" => "Slow and heavy: ward it",
            "drain" => "Hurts you and heals it",
            "hinder" => "Will weaken your next spell",
            "guard" => "Holding back: it shrugs off half of any harm",
            "cluck" => "It is a chicken",
            _ => "Dazed: be kind, or don't",
        };

        void OnGUI()
        {
            if (!On || core == null) return;
            HavenUi.Begin();
            float cx = HavenUi.W * 0.5f;
            var top = new Rect(cx - 330f, 18f, 660f, 104f);
            HavenUi.Panel(top);
            HavenUi.Text(new Rect(top.x + 22f, top.y + 12f, 420f, 28f), foe.C.Name, 22, HavenUi.Gold, true);
            HavenUi.Text(new Rect(top.x + 22f, top.y + 14f, top.width - 44f, 24f), foe.C.Temperament, 15, HavenUi.Dim, false, TextAnchor.UpperRight);
            HavenUi.Bar(new Rect(top.x + 22f, top.y + 44f, 300f, 22f), shownFoe / core.FoeMax, HavenUi.Red * 0.8f, "Nerve " + Mathf.RoundToInt(shownFoe) + " / " + core.FoeMax);
            HavenUi.Bar(new Rect(top.x + 338f, top.y + 44f, 300f, 22f), shownTrust / 100f, HavenUi.Gold * 0.75f, "Trust " + Mathf.RoundToInt(shownTrust) + " / 100");
            string about = !choosing ? "" : core.Intends == "cluck" || core.Intends == "dazed" ? Plain(core.Intends) + "." : "Next: " + core.Moves[core.Intent].Name + ". " + Plain(core.Intends) + ".";
            if (core.End == BattleEnd.None) HavenUi.Text(new Rect(top.x + 22f, top.y + 71f, top.width - 44f, 24f), about, 16, HavenUi.Paper);

            var r = new Rect(cx - 450f, 500f, 900f, 200f);
            if (r.x < 10f) { r.x = 10f; r.width = HavenUi.W - 20f; }
            HavenUi.Panel(r);
            HavenUi.Bar(new Rect(r.x + 22f, r.y + 14f, 260f, 22f), shownNerve / core.NerveMax, HavenUi.Teal * 0.7f, "Your nerve " + Mathf.RoundToInt(shownNerve) + " / " + core.NerveMax);
            if (core.Hindered) HavenUi.Text(new Rect(r.x + 296f, r.y + 14f, 300f, 22f), "Next spell at half strength", 15, HavenUi.Red);
            if (!choosing)
            {
                HavenUi.Text(new Rect(r.x + 30f, r.y + 56f, r.width - 60f, 100f), line, 22, HavenUi.Paper);
                if (waiting) HavenUi.Text(new Rect(r.x + 26f, r.y + 170f, r.width - 52f, 20f), "E / A: next", 13, HavenUi.Dim, false, TextAnchor.UpperRight);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) go = true;
            }
            else
            {
                float wide = (r.width - 40f) / cols;
                for (int i = 0; i < rows.Count; i++)
                {
                    bool can = core.Can(rows[i].Spell);
                    string label = (i + 1) + "  " + rows[i].Name + (rows[i].Spell == Spell.Signature && core.SignatureWait > 0 ? "  (" + core.SignatureWait + ")" : "");
                    if (HavenUi.Row(new Rect(r.x + 18f + (i % cols) * wide, r.y + 42f + (i / cols) * 31f, wide - 6f, 29f), label, i == choice, can)) { choice = i; go = true; }
                }
                HavenUi.Text(new Rect(r.x + 32f, r.y + 170f, r.width - 64f, 22f), rows[choice].About, 15, HavenUi.Dim);
            }
            HavenUi.End();
        }
    }
}
