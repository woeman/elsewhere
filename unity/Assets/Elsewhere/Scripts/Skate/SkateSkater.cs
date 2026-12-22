using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere.Skate
{
    /// <summary>One frame's controls, already read from the keyboard or pad (see SkateInput).</summary>
    public class SkateControls
    {
        public float steer, push, brake, crouch, spinAxis, grabL, grabR, camYaw, camPitch, zoom;
        public bool warp;
        public string grindHold;   // right stick region held while grinding: "U", "D", "L", "R"...
        public readonly List<SkateInputEvent> events = new List<SkateInputEvent>();
    }

    /// <summary>A button press or flick: pop, flickPop, flickAir, trickKey, spin, respawn, stance...</summary>
    public class SkateInputEvent
    {
        public string type, load = "tail", shape, dir, trick;
        public float strength = 1f; public int spin, planet;
    }

    /// <summary>Something that happened to the skater (sound, effects and the HUD read these).</summary>
    public class SkateEvent
    {
        public string type, name, why, kind;
        public float pts, total, mult, impact, strength;
        public bool nollie;
        public List<string> list;
        public Vector3 p, n, dir;
    }

    public class TrickDef { public string name; public float dur, roll, yaw, pitch, pts; }

    /// <summary>
    /// The board on a round planet: pushing, carving, stance, pops, flips, spins, grabs, grinds, bails and
    /// combos. Pure mechanics (never touches meshes or colours). Ported from the web preview's skate.js
    /// with the same numbers. The maths is the web's number for number, so Unity draws the world mirrored;
    /// that's why the three things a button turns (steering, spins, free spin in the air) use the opposite
    /// sign from the web here: A / stick left still turns left, D / stick right turns right.
    /// </summary>
    public class SkateSkater
    {
        public static class Tune
        {
            public const float PushAccel = 9, PushMax = 13.5f, MaxSpeed = 44;
            public const float SteerSlow = 2.3f, SteerFast = 1.15f, Grip = 7;
            public const float PopSpeed = 7.6f, NolliePop = 7.2f;
            public const float SpinStep = Mathf.PI, SpinRate = 10, FreeSpin = 5.2f;
            public const float LandAngle = 42 * Mathf.Deg2Rad, SlamSpeed = 30, ComboBank = 1.0f;
            public const float GrindReach = 0.8f, GrindMinSpeed = 2.0f, GyreMinRise = 4.0f;
        }

        // Flip tricks: roll / yaw / pitch in turns; pts = base score.
        public static readonly Dictionary<string, TrickDef> Tricks = new Dictionary<string, TrickDef>
        {
            ["ollie"] = new TrickDef { name = "Ollie", dur = 0.32f, pts = 60 },
            ["kickflip"] = new TrickDef { name = "Kickflip", dur = 0.42f, roll = -1, pts = 120 },
            ["heelflip"] = new TrickDef { name = "Heelflip", dur = 0.42f, roll = 1, pts = 120 },
            ["shoveBS"] = new TrickDef { name = "BS Pop Shove-it", dur = 0.36f, yaw = 0.5f, pts = 90 },
            ["shoveFS"] = new TrickDef { name = "FS Pop Shove-it", dur = 0.36f, yaw = -0.5f, pts = 90 },
            ["varialKick"] = new TrickDef { name = "Varial Kickflip", dur = 0.5f, roll = -1, yaw = 0.5f, pts = 200 },
            ["varialHeel"] = new TrickDef { name = "Varial Heelflip", dur = 0.5f, roll = 1, yaw = -0.5f, pts = 200 },
            ["treflip"] = new TrickDef { name = "360 Flip", dur = 0.56f, roll = -1, yaw = 1, pts = 320 },
            ["hardflip"] = new TrickDef { name = "Hardflip", dur = 0.5f, roll = -1, yaw = -0.5f, pitch = 0.5f, pts = 280 },
        };

        /// <summary>A flick shape to a trick, honouring stance (goofy mirrors left and right).</summary>
        public static string TrickFromShape(string shape, int stance)
        {
            string L = stance < 0 ? "R" : "L";
            if (shape == "straight") return "ollie";
            if (shape == "flick" + L) return "kickflip";
            if (shape == "flickL" || shape == "flickR") return "heelflip";
            if (shape == "circle" + L) return "treflip";
            if (shape == "circleL" || shape == "circleR") return "hardflip";
            if (shape == "shove" + L) return "shoveBS";
            if (shape == "shoveL" || shape == "shoveR") return "shoveFS";
            return "ollie";
        }

        public static string TrickFromAirFlick(string dir, int stance)
        {
            if (stance < 0) dir = dir.Replace('L', 'x').Replace('R', 'L').Replace('x', 'R');
            switch (dir)
            {
                case "UL": return "kickflip";
                case "UR": return "heelflip";
                case "L": return "shoveBS";
                case "R": return "shoveFS";
                case "DL": return "varialKick";
                case "DR": return "varialHeel";
            }
            return null;
        }

        public enum Mode { Ground, Air, Grind, Bail, Gyre }

        public class Flip { public string id; public TrickDef def; public float t, dur, mult = 1; public bool dbl, late, nollie, fakie; }
        public class Grind { public Rail rl; public int i; public float t, s, time; public string name; }
        public class Launch { public string kind; public float rise, speed; public bool gyre, nollie, check; }
        class AirPiece { public string name; public float pts; public bool late; }

        public Planet planet;
        public Vector3 p, v, f = Vector3.forward, n = Vector3.up;
        public Mode mode = Mode.Ground;
        public int stance = 1;
        public bool fakie;
        public float crouch, lean, airT, groundT;
        public Launch launch;
        public float spin, spinTarget, spinPending, spinPendingT;
        public Flip flip; (string id, bool nollie)? flipQueue;
        public int flipCount;
        public float grab, grabT; public string grabName = "";
        public Grind grind; public float grindCooldown;
        public float bailT;
        public bool gyreDone;
        public readonly List<string> combo = new List<string>();
        public float comboPts, comboMult, score, bestCombo;
        public readonly List<SkateEvent> events = new List<SkateEvent>();
        public Ground info;
        readonly List<AirPiece> airPieces = new List<AirPiece>();
        bool airOllie, airOllieNollie;

        public SkateSkater(Planet planet) { this.planet = planet; Respawn(); }

        static Vector3 Rot(Vector3 vec, Vector3 axis, float ang) => Quaternion.AngleAxis(ang * Mathf.Rad2Deg, axis) * vec;
        static Vector3 Flat(Vector3 a, Vector3 nrm) => a - nrm * Vector3.Dot(a, nrm);
        void Ev(SkateEvent e) => events.Add(e);

        public void Respawn(Planet to = null)
        {
            if (to != null) planet = to;
            var P = planet;
            Vector3 d = P.spawnDir;
            p = d * (SkateWorld.HeightAt(P, d) + 0.02f);
            f = P.spawnFwd;
            v = f * 5;
            n = SkateWorld.NormalAt(P, d);
            mode = Mode.Ground; airT = 0; flip = null; flipQueue = null; spin = 0; spinTarget = 0;
            grind = null; bailT = 0; gyreDone = false; fakie = false; grab = 0;
            combo.Clear(); comboPts = 0; comboMult = 0;
            Ev(new SkateEvent { type = "respawn" });
        }

        // ---- Combos --------------------------------------------------------------------------------
        void AddPiece(string name, float pts)
        {
            combo.Add(name);
            comboPts += pts;
            comboMult = combo.Count;
            groundT = 0;
            Ev(new SkateEvent { type = "piece", name = name, pts = pts });
        }

        public void BankCombo()
        {
            if (combo.Count == 0) return;
            float total = Mathf.Round(comboPts * comboMult);
            score += total;
            bestCombo = Mathf.Max(bestCombo, total);
            Ev(new SkateEvent { type = "bank", total = total, list = new List<string>(combo), mult = comboMult });
            combo.Clear(); comboPts = 0; comboMult = 0;
        }

        void Bail(string why)
        {
            mode = Mode.Bail; bailT = 1.25f; flip = null; flipQueue = null; grab = 0; grind = null;
            v *= 0.35f;
            if (combo.Count > 0) Ev(new SkateEvent { type = "lost", list = new List<string>(combo) });
            combo.Clear(); comboPts = 0; comboMult = 0;
            Ev(new SkateEvent { type = "bail", why = why });
        }

        // Frontside = chest turns to face forward first. In Unity's (mirrored) numbers a left turn is
        // negative, and that's frontside for a regular rider.
        string SpinName(float turns)
        {
            int deg = Mathf.RoundToInt(Mathf.Abs(turns) / Mathf.PI) * 180;
            if (deg == 0) return "";
            bool fs = (int)Mathf.Sign(turns) == -stance;
            return (fs ? "FS " : "BS ") + deg;
        }

        void StartFlip(string id, bool late, bool nollie)
        {
            if (!Tricks.TryGetValue(id, out var def)) return;
            if (flip != null)
            {
                // The same trick again early doubles it.
                if (flip.id == id && flip.t / flip.dur < 0.55f && !flip.dbl && id != "ollie")
                {
                    flip.dbl = true; flip.dur *= 1.55f; flip.mult = 2;
                    return;
                }
                if (flipQueue == null) flipQueue = (id, nollie);
                return;
            }
            flip = new Flip { id = id, def = def, dur = def.dur, late = late, nollie = nollie, fakie = fakie };
        }

        void FinishFlip()
        {
            var F = flip;
            if (F == null) return;
            if (F.id != "ollie")
            {
                string name = (F.dbl ? "Double " : "") + F.def.name;
                if (F.nollie) name = "Nollie " + name;
                else if (F.fakie) name = "Fakie " + name;
                float pts = F.def.pts * (F.dbl ? 2.3f : 1) * (F.nollie ? 1.25f : 1) * (F.fakie ? 1.1f : 1) + (F.late ? 60 : 0);
                airPieces.Add(new AirPiece { name = name, pts = pts, late = F.late });
            }
            flipCount++;
            flip = null;
            if (flipQueue.HasValue) { var q = flipQueue.Value; flipQueue = null; StartFlip(q.id, true, q.nollie); }
        }

        /// <summary>The board's turn away from the rider's feet while a flip runs (radians) and how high it lifts.</summary>
        public void FlipPose(out float roll, out float yaw, out float pitch, out float lift)
        {
            roll = yaw = pitch = lift = 0;
            var F = flip;
            if (F == null) return;
            float k = Mathf.Min(1, F.t / F.dur);
            float e = k < 0.5f ? 2 * k * k : 1 - Mathf.Pow(-2 * k + 2, 2) / 2;
            if (F.id == "ollie") { pitch = Mathf.Sin(k * Mathf.PI) * 0.35f * (F.nollie ? -1 : 1); lift = Mathf.Sin(k * Mathf.PI) * 0.12f; return; }
            float m = F.dbl ? 2 : 1;
            roll = F.def.roll * Mathf.PI * 2 * e * m * stance;
            yaw = F.def.yaw * Mathf.PI * 2 * e * stance;
            pitch = F.def.pitch * Mathf.PI * 2 * e;
            lift = Mathf.Sin(k * Mathf.PI) * 0.22f;
        }

        // ---- Takeoff -------------------------------------------------------------------------------
        public void Takeoff(string kind)
        {
            Vector3 d = p.normalized;
            mode = Mode.Air; airT = 0;
            launch = new Launch { kind = kind, rise = Vector3.Dot(v, d), speed = v.magnitude, gyre = info.gyre };
            airPieces.Clear(); airOllie = false;
            spin = 0;
            spinTarget = spinPending; spinPending = 0;
            Ev(new SkateEvent { type = "takeoff", kind = kind });
        }

        void Pop(string load, float strength, string trickId)
        {
            if (mode != Mode.Ground && mode != Mode.Grind) return;
            Vector3 d = p.normalized;
            Vector3 nn = mode == Mode.Grind ? d : n;
            bool nollie = load == "nose";
            v += nn * ((nollie ? Tune.NolliePop : Tune.PopSpeed) * strength);
            if (mode == Mode.Grind) EndGrind();
            Takeoff("pop");
            launch.nollie = nollie;
            StartFlip(trickId ?? "ollie", false, nollie);
            if (trickId == null || trickId == "ollie") { airOllie = true; airOllieNollie = nollie; }
            Ev(new SkateEvent { type = "pop", strength = strength, nollie = nollie });
        }

        // ---- Grinds --------------------------------------------------------------------------------
        bool TryGrind(string hold)
        {
            if (grindCooldown > 0) return false;
            var P = planet;
            Vector3 d = p.normalized;
            if (Vector3.Dot(v, d) > 2.5f) return false;
            Rail bestRl = null; int bestI = 0; float bestT = 0, bestDist = float.MaxValue; Vector3 bestC = Vector3.zero, bestDir = Vector3.zero;
            float R2 = (Tune.GrindReach + 1.6f) * (Tune.GrindReach + 1.6f);
            foreach (var rl in P.rails)
            {
                if (Vector3.Distance(rl.center, p) > rl.rad + 2) continue;
                int cnt = rl.pts.Length, segs = rl.closed ? cnt : cnt - 1;
                for (int i = 0; i < segs; i++)
                {
                    Vector3 a = rl.pts[i];
                    if ((a - p).sqrMagnitude > R2) continue;
                    Vector3 b = rl.pts[(i + 1) % cnt], ab = b - a;
                    float L2 = ab.sqrMagnitude;
                    float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / L2);
                    Vector3 c = a + ab * t;
                    float dist = Vector3.Distance(c, p);
                    if (dist < Tune.GrindReach && dist < bestDist)
                    {
                        if (Vector3.Dot(p - c, d) < -0.35f) continue;
                        bestRl = rl; bestI = i; bestT = t; bestDist = dist; bestC = c; bestDir = ab.normalized;
                    }
                }
            }
            if (bestRl == null) return false;
            float s = Vector3.Dot(v, bestDir);
            if (Mathf.Abs(s) < Tune.GrindMinSpeed) return false;
            float fa = Mathf.Abs(Vector3.Dot(f, bestDir));
            string name;
            if (hold == "D") name = "5-0 Grind";
            else if (hold == "U") name = "Nosegrind";
            else if (fa > 0.8f) name = "50-50 Grind";
            else if (fa < 0.45f) name = (hold == "R" || hold == "L") ? "Lipslide" : "Boardslide";
            else name = "Crooked Grind";
            if (bestRl.coping) name = name.Replace("Grind", "on the coping").Replace("Boardslide", "Coping Slide");
            // A flip still spinning when you lock on is a bail.
            if (flip != null && flip.id != "ollie" && flip.t / flip.dur < 0.75f) { Bail("Flip not caught"); return true; }
            if (flip != null) FinishFlip();
            CommitAir();
            mode = Mode.Grind;
            grind = new Grind { rl = bestRl, i = bestI, t = bestT, s = s, name = name };
            p = bestC;
            airT = 0;
            Ev(new SkateEvent { type = "grindStart", name = name });
            return true;
        }

        void EndGrind()
        {
            var G = grind;
            if (G == null) return;
            if (G.time > 0.12f) AddPiece(G.name, 60 + G.time * 140);
            grind = null;
            grindCooldown = 0.3f;
            Ev(new SkateEvent { type = "grindEnd" });
        }

        void StepGrind(float dt)
        {
            var G = grind; var rl = G.rl; int cnt = rl.pts.Length;
            var P = planet;
            int segs = rl.closed ? cnt : cnt - 1;
            Vector3 a = rl.pts[G.i], b = rl.pts[(G.i + 1) % cnt];
            Vector3 dir = b - a; float L = dir.magnitude; dir /= L;
            Vector3 d = p.normalized;
            G.s += -P.gravity * Vector3.Dot(d, dir) * dt;
            G.s *= Mathf.Exp(-0.18f * dt);
            G.time += dt;
            G.t += G.s * dt / L;
            while (G.t > 1)
            {
                G.t -= 1; G.i++;
                if (G.i >= segs) { if (rl.closed) G.i = 0; else { G.i = segs - 1; G.t = 1; ExitGrind(dir, d); return; } }
            }
            while (G.t < 0)
            {
                G.t += 1; G.i--;
                if (G.i < 0) { if (rl.closed) G.i = segs - 1; else { G.i = 0; G.t = 0; ExitGrind(dir, d); return; } }
            }
            Vector3 a2 = rl.pts[G.i], b2 = rl.pts[(G.i + 1) % cnt];
            p = Vector3.Lerp(a2, b2, G.t);
            Vector3 dir2 = (b2 - a2).normalized;
            v = dir2 * G.s;
            Vector3 d2 = p.normalized;
            f = Flat(f, d2).normalized;
            n = d2;
            if (Mathf.Abs(G.s) < 1.0f) { ExitGrind(dir2, d2); return; }
            if (Random.value < 0.6f) Ev(new SkateEvent { type = "spark", p = p, dir = dir2 * Mathf.Sign(G.s) });
        }

        void ExitGrind(Vector3 dir, Vector3 d)
        {
            float s = grind != null ? grind.s : 0;
            EndGrind();
            v = dir * s + d * 2.2f;
            Takeoff("rail");
        }

        // ---- Air into combo pieces -----------------------------------------------------------------
        public void CommitAir()
        {
            string sn = SpinName(spin);
            int halfTurns = Mathf.RoundToInt(Mathf.Abs(spin) / Mathf.PI);
            if (airPieces.Count > 0)
            {
                for (int i = 0; i < airPieces.Count; i++)
                {
                    var pc = airPieces[i];
                    string name = pc.name; float pts = pc.pts;
                    if (i == 0 && sn.Length > 0) { name = sn + " " + name; pts += halfTurns * 130; }
                    if (pc.late) name += " (late)";
                    AddPiece(name, pts);
                }
            }
            else if (sn.Length > 0) AddPiece(sn + (airOllie && airOllieNollie ? " Nollie" : " Ollie"), halfTurns * 130);
            else if (airOllie && airT > 0.5f) AddPiece(airOllieNollie ? "Nollie" : "Ollie", 40);
            if (grabT > 0.15f) AddPiece(grabName + " Grab", 60 + grabT * 160);
            if (airT > 1.7f) AddPiece("Big Air " + airT.ToString("0.0") + "s", Mathf.Round((airT - 1) * 120));
            if (gyreDone) { AddPiece("Gyre Leap → " + planet.name, 2000); gyreDone = false; }
            airPieces.Clear(); airOllie = false;
            grabT = 0;
        }

        // ---- Landing -------------------------------------------------------------------------------
        void Land()
        {
            var P = planet;
            Vector3 d = p.normalized;
            Vector3 N = SkateWorld.NormalAt(P, d);
            float vn = Vector3.Dot(v, N);
            Vector3 vt = v - N * vn;
            float sp = vt.magnitude;
            p = d * SkateWorld.HeightAt(P, d);
            n = N;
            bool micro = airT < 0.2f && flip == null && airPieces.Count == 0 && Mathf.Abs(spin) < 0.5f && !gyreDone;
            f = Flat(f, N).normalized;
            if (!micro)
            {
                if (flip != null && flip.id != "ollie" && flip.t / flip.dur < 0.78f) { mode = Mode.Ground; Bail("Board still flipping"); return; }
                if (flip != null) FinishFlip();
                if (-vn > Tune.SlamSpeed) { mode = Mode.Ground; Bail("Slammed"); return; }
                if (sp > 1.5f)
                {
                    Vector3 td = vt / sp;
                    float ang = Vector3.Angle(f, td) * Mathf.Deg2Rad;
                    if (ang < Tune.LandAngle) { f = Vector3.Lerp(f, td, 0.85f).normalized; fakie = false; }
                    else if (ang > Mathf.PI - Tune.LandAngle) { f = Vector3.Lerp(f, -td, 0.85f).normalized; fakie = true; }
                    else { mode = Mode.Ground; Bail("Landed sideways"); return; }
                }
                CommitAir();
                Ev(new SkateEvent { type = "land", impact = -vn, p = p, n = N });
            }
            else if (flip != null) flip = null;
            float keep = Mathf.Max(0.72f, 1 - Mathf.Max(0, -vn - 4) * 0.012f);
            v = vt * keep;
            mode = Mode.Ground;
            grab = 0;
            spin = 0; spinTarget = 0;
            groundT = 0;
        }

        /// <summary>Spins, flips and grabs while airborne (also during a Gyre leap).</summary>
        public void AirExtras(float dt, SkateControls input, Vector3 upDir)
        {
            float stepDelta = spinTarget - spin;
            float maxStep = Tune.SpinRate * dt;
            float dSpin = Mathf.Clamp(stepDelta, -maxStep, maxStep);
            float free = input.spinAxis * Tune.FreeSpin * dt;   // stick right turns you right (web: × -1, see class note)
            spinTarget += free;
            dSpin += free;
            spin += dSpin;
            if (dSpin != 0) f = Rot(f, upDir, dSpin);
            f = Flat(f, upDir).normalized;
            crouch += ((grab > 0 ? 0.85f : 0.35f) - crouch) * Mathf.Min(1, dt * 10);
            if (flip != null) { flip.t += dt; if (flip.t >= flip.dur) FinishFlip(); }
            float g = Mathf.Max(input.grabL, input.grabR);
            if (g > 0.5f && flip == null)
            {
                if (grab == 0) grabName = (input.grabL > 0.5f && input.grabR > 0.5f) ? "Mute" : (input.grabL > 0.5f ? "Melon" : "Indy");
                grab = 1; grabT += dt;
            }
            else grab = 0;
        }

        // ---- One fixed step ------------------------------------------------------------------------
        public void Step(float dt, SkateControls input)
        {
            var P = planet;
            grindCooldown = Mathf.Max(0, grindCooldown - dt);
            if (spinPendingT > 0) { spinPendingT -= dt; if (spinPendingT <= 0) spinPending = 0; }
            Vector3 d = p.normalized;

            if (mode == Mode.Gyre) return;   // SkateGame flies the leap (it needs the orbit clock)

            if (mode == Mode.Bail)
            {
                bailT -= dt;
                n = SkateWorld.NormalAt(P, d);
                v -= n * Vector3.Dot(v, n);
                v *= Mathf.Exp(-2.2f * dt);
                p += v * dt;
                Vector3 d2 = p.normalized;
                p = d2 * SkateWorld.HeightAt(P, d2);
                if (bailT <= 0)
                {
                    mode = Mode.Ground;
                    if (v.sqrMagnitude > 0.5f) f = v.normalized;
                    f = Flat(f, n).normalized;
                    fakie = false;
                    Ev(new SkateEvent { type = "recover" });
                }
                return;
            }

            if (mode == Mode.Grind) { StepGrind(dt); return; }

            if (mode == Mode.Ground)
            {
                groundT += dt;
                if (groundT > Tune.ComboBank) BankCombo();
                n = SkateWorld.NormalAt(P, d, v.sqrMagnitude > 0.25f ? v : f);
                // Keep speed while the surface curves under us.
                float sp0 = v.magnitude;
                float vn = Vector3.Dot(v, n);
                v -= n * vn;
                if (Mathf.Abs(vn) < sp0 * 0.6f && v.sqrMagnitude > 1e-6f) v = v.normalized * sp0;
                // Gravity along the slope (Gyre ramps carry you up: no slowing down).
                if (!info.gyre) v += Flat(d * -P.gravity, n) * dt;
                f = Flat(f, n).normalized;
                float sp = v.magnitude;
                float steerRate = Tune.SteerSlow + (Tune.SteerFast - Tune.SteerSlow) * Mathf.Min(1, sp / 22);
                f = Rot(f, n, input.steer * steerRate * dt);   // D / stick right turns right (web: -steer, see class note)
                // Carve assist: on a side slope the trucks turn the board downhill a little, so walls,
                // bowls and the snake run guide you round.
                if (sp > 1)
                {
                    Vector3 gT = Flat(d * -P.gravity, n);
                    Vector3 side = Vector3.Cross(n, f);
                    float lat = Vector3.Dot(gT, side);
                    float sgn = Mathf.Sign(Vector3.Dot(v, f)); if (sgn == 0) sgn = 1;
                    f = Rot(f, n, Mathf.Clamp(lat / Mathf.Max(sp, 4) * 0.85f, -1.2f, 1.2f) * dt * sgn);
                }
                lean += (input.steer - lean) * Mathf.Min(1, dt * 8);
                // Grip: the velocity follows the board (either way round).
                if (sp > 0.3f)
                {
                    float sgn = Mathf.Sign(Vector3.Dot(v, f)); if (sgn == 0) sgn = 1;
                    Vector3 fd = f * sgn;
                    Vector3 vh = v / sp;
                    float k = 1 - Mathf.Exp(-Tune.Grip * dt);
                    float align = Mathf.Abs(Vector3.Dot(vh, fd));
                    vh = Vector3.Lerp(vh, fd, k).normalized;
                    v = vh * (sp * (1 - 0.1f * k * (1 - align)));
                    fakie = sgn < 0;
                }
                // Push, brake, friction.
                Vector3 tdir = f * (fakie ? -1 : 1);
                float along = Vector3.Dot(v, tdir);
                if (input.push > 0 && along < Tune.PushMax && crouch < 0.3f) v += tdir * (Tune.PushAccel * dt);
                if (input.brake > 0) v *= Mathf.Exp(-2.6f * dt * input.brake);
                v *= Mathf.Exp(-(0.025f + 0.0008f * sp) * dt);
                if (v.magnitude > Tune.MaxSpeed) v = v.normalized * Tune.MaxSpeed;
                crouch += (input.crouch - crouch) * Mathf.Min(1, dt * 14);
                // Move, and stick to the surface (or leave it).
                p += v * dt;
                float r = p.magnitude;
                Vector3 dd = p / r;
                float H = SkateWorld.HeightAt(P, dd, out info);
                float gap = r - H;
                if (gap > 0.004f + P.gravity * dt * dt * 1.2f && Vector3.Dot(v, dd) > 0.4f)
                {
                    // The ground fell away: launch. Off vert, keep a little drift back into the transition.
                    if (Vector3.Dot(n, dd) < 0.55f)
                    {
                        Vector3 nh = Flat(n, dd).normalized;
                        Vector3 vh = Flat(v, dd);
                        float c = Vector3.Dot(vh, nh);
                        if (c < 0.7f) v += nh * (0.7f - c);
                    }
                    Takeoff("ramp");
                }
                else p = dd * H;
                return;
            }

            if (mode == Mode.Air)
            {
                airT += dt;
                v += d * (-P.gravity * dt);
                p += v * dt;
                AirExtras(dt, input, p.normalized);
                if (TryGrind(input.grindHold)) return;
                Vector3 d2 = p.normalized;
                float H = SkateWorld.HeightAt(P, d2);
                if (p.magnitude <= H) Land();
                else if (p.magnitude > P.radius + 450 || airT > 14) Respawn();
            }
        }

        // ---- Buttons and flicks --------------------------------------------------------------------
        public void Handle(SkateInputEvent ev)
        {
            if (mode == Mode.Bail) return;
            bool grounded = mode == Mode.Ground || mode == Mode.Grind;
            switch (ev.type)
            {
                case "pop":
                    if (grounded) Pop(ev.load, ev.strength, null);
                    break;
                case "flickPop":
                {
                    string id = TrickFromShape(ev.shape, stance);
                    if (grounded) Pop(ev.load, ev.strength, id == "ollie" ? null : id);
                    else if (id != "ollie") StartFlip(id, true, false);
                    break;
                }
                case "flickAir":
                {
                    string id = TrickFromAirFlick(ev.dir, stance);
                    if (id != null && !grounded) StartFlip(id, true, false);
                    break;
                }
                case "trickKey":
                {
                    string id = ev.trick == "shove" ? "shoveBS" : ev.trick;
                    if (grounded) Pop(ev.load, 0.95f, id);
                    else StartFlip(id, airT > 0.25f, false);
                    break;
                }
                case "spin":
                    // ev.spin: +1 = a 180 to the right, -1 = to the left (as seen on screen).
                    if (mode == Mode.Air || mode == Mode.Gyre) spinTarget += ev.spin * Tune.SpinStep;
                    else { spinPending += ev.spin * Tune.SpinStep; spinPendingT = 0.7f; }
                    break;
                case "respawn": Respawn(); break;
                case "stance": stance = -stance; break;
            }
        }
    }
}
