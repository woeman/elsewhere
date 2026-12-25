using System;
using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere.SkateLab
{
    // Skate Lab's rules, ported line for line from ChatGPT's web preview (preview/skate-lab/src/core.js).
    // Same numbers, same fixed 1/120 s step, same park file, so the Unity park rides like the web one.
    // Nothing here draws or reads devices: SkateLabGame feeds a Cmd in and reads the Session out.
    // Coordinates match the web exactly: x right, z along the park, y up, heading = (sin yaw, 0, cos yaw).

    /// <summary>The park layout: Resources/SkateLab/park.json, a copy of preview/skate-lab/park.json.</summary>
    [Serializable] public class LabPark
    {
        public string format, unit, name;
        public LabBounds bounds = new LabBounds();
        public LabMark spawn = new LabMark();
        public LabLedge ledge;
        public LabRamp ramp;
        public LabRail[] rails = new LabRail[0];
        public LabLedge[] ledges = new LabLedge[0];
        public LabStairs stairs;
        public LabQuarter[] quarters = new LabQuarter[0];

        [NonSerialized] public List<LabLedge> allLedges;
        [NonSerialized] public List<LabTrack> tracks;

        public bool HasRamp => ramp != null && ramp.width > 0;
        public bool HasStairs => stairs != null && stairs.width > 0;

        public static LabPark Load()
        {
            var text = Resources.Load<TextAsset>("SkateLab/park");
            var p = text ? JsonUtility.FromJson<LabPark>(text.text) : null;
            if (p == null) p = new LabPark { name = "Empty lot", bounds = new LabBounds { minX = -8, maxX = 8, minZ = -8, maxZ = 31 } };
            p.Prepare();
            return p;
        }

        /// <summary>The web builds these lists every tick; the park never moves in Unity, so build them once.</summary>
        public void Prepare()
        {
            rails ??= new LabRail[0]; ledges ??= new LabLedge[0]; quarters ??= new LabQuarter[0];
            allLedges = new List<LabLedge>();
            if (ledge != null && ledge.width > 0) allLedges.Add(ledge);
            foreach (var l in ledges) if (l != null && l.width > 0) allLedges.Add(l);
            tracks = new List<LabTrack>();
            foreach (var l in allLedges) tracks.Add(new LabTrack { start = l.start, end = l.end, height = l.height, trackX = SkateLabCore.EdgeOf(l), rail = false });
            foreach (var r in rails) tracks.Add(new LabTrack { start = r.start, end = r.end, height = r.height, trackX = r.x, rail = true });
        }
    }

    [Serializable] public class LabBounds { public float minX, maxX, minZ, maxZ; }
    [Serializable] public class LabMark { public float x, z, yaw; public LabMark Copy() => new LabMark { x = x, z = z, yaw = yaw }; }
    [Serializable] public class LabLedge { public float x, width, start, end, height; public string edge; }
    [Serializable] public class LabRamp { public float x, width, start, end, height, runout; }
    [Serializable] public class LabRail { public float x, start, end, height; }
    [Serializable] public class LabStairs { public float x, width, approach, start, lip, end, height; public int steps; }
    [Serializable] public class LabQuarter { public float x, width, toe, dir, radius, angle; }
    public class LabTrack { public float start, end, height, trackX; public bool rail; }

    /// <summary>The feel numbers (core.js defaults).</summary>
    public class LabTuning
    {
        public float pushImpulse = 1.32f, maxSpeed = 8.4f, rollLoss = .46f, brake = 7.8f, turnRate = 2.12f, gravity = 15.8f,
            pop = 4.62f, popOut = 3.38f, catchWidth = .58f, catchAngle = .49f, grindLoss = .48f, deadzone = .19f,
            loadGate = .62f, flickGate = .48f, flickWindow = .24f, wheelbase = .57f, landAngle = .68f;
    }

    /// <summary>One fixed step's input. pop is a trick name ("Ollie", "Kickflip"...) or empty.</summary>
    public struct LabCmd { public float steer; public bool push, brake, reset, marker; public string pop; }

    public class LabQuarterAir { public LabQuarter q; public float h, duration, vy, x, yaw, speed, @out, drift; public string trick; }
    public class LabQueue { public string name; public float until; }

    /// <summary>The right-stick flick reader's memory (core.js gesture()).</summary>
    public class LabGesture { public int armed; public float lastY, transitionAt = -1; public string gesture = ""; }

    /// <summary>The whole riding state (core.js newSession()). mode: roll, air, grind, bail.</summary>
    public class LabSession
    {
        public float x, y, z, yaw, v, vy, time, pushAt, air, grind, best, score, bailAt, eventTime;
        public string mode = "roll", flip = "", line = "", fx = "";
        public int side, grindId, eventId;
        public bool noCatch;
        public LabMark mark;
        public LabQuarterAir quarterAir;
        public LabQueue queue;
        public readonly List<string> chain = new List<string>();
    }

    public static class SkateLabCore
    {
        public const float DT = 1f / 120f;
        public static float Clamp(float x, float a, float b) => Mathf.Max(a, Mathf.Min(b, x));
        public static float Wrap(float a) => Mathf.Atan2(Mathf.Sin(a), Mathf.Cos(a));

        /// <summary>yaw, roll in turns relative to the approach, duration (s), points. Positive yaw sends the nose
        /// toward the rider's toe side in regular stance (backside shove); positive roll is the web's kickflip way.</summary>
        public static readonly Dictionary<string, float[]> Tricks = new Dictionary<string, float[]>
        {
            ["Ollie"] = new[] { 0f, 0f, .22f, 50f }, ["Nollie"] = new[] { 0f, 0f, .22f, 50f },
            ["Kickflip"] = new[] { 0f, 1f, .32f, 100f }, ["Heelflip"] = new[] { 0f, -1f, .32f, 100f },
            ["Tre flip"] = new[] { 1f, 1f, .46f, 220f }, ["Laser flip"] = new[] { -1f, -1f, .49f, 240f },
            ["Hardflip"] = new[] { -.5f, 1f, .40f, 160f },
        };

        public struct BoardTurn { public float yaw, roll, pitch; public bool done; }

        public static BoardTurn BoardRotation(string name, float air, int stance = 1)
        {
            float yaw = 0, roll = 0, duration = 1;
            if (!string.IsNullOrEmpty(name) && Tricks.TryGetValue(name, out var t)) { yaw = t[0]; roll = t[1]; duration = t[2]; }
            float p = Clamp(air / duration, 0, 1), q = p * p * (3 - 2 * p);
            return new BoardTurn
            {
                yaw = yaw * q * Mathf.PI * 2 * stance, roll = roll * q * Mathf.PI * 2 * stance,
                pitch = name == "Hardflip" ? .95f * Mathf.Sin(Mathf.PI * p) : 0, done = p == 1,
            };
        }

        static bool Finishable(LabSession s) => string.IsNullOrEmpty(s.flip) || BoardRotation(s.flip, s.air).done;

        public static LabSession NewSession(LabPark park)
        {
            var m = park.spawn.Copy();
            return new LabSession { x = m.x, y = 0, z = m.z, yaw = m.yaw, mark = m };
        }

        /// <summary>The flick: hold the stick down (tail loaded), then flick it up to pop. Up-right / up-left for
        /// kickflip / heelflip; held up then flicked down is a nollie. y here is positive DOWN (the web's
        /// gamepad axis), so callers pass -stick.y.</summary>
        public static string SampleStick(LabGesture g, float x, float y, float now, LabTuning t)
        {
            if (Mathf.Sqrt(x * x + y * y) < t.deadzone) { x = 0; y = 0; }
            string take = "";
            if (Mathf.Abs(y) >= t.loadGate)
            {
                int sign = Math.Sign(y);
                if (g.armed == 0 || Math.Sign(g.lastY) == sign && Mathf.Abs(g.lastY) >= t.loadGate) { g.armed = sign; g.transitionAt = -1; }
                else if (g.armed == sign) g.transitionAt = -1;
            }
            if (g.armed != 0 && Math.Sign(y) == -g.armed && Mathf.Abs(y) >= t.flickGate && (g.transitionAt < 0 || now - g.transitionAt <= t.flickWindow))
            {
                take = g.armed == -1 ? "Nollie" : x > .37f ? "Kickflip" : x < -.37f ? "Heelflip" : "Ollie";
                g.armed = 0; g.transitionAt = -1;
            }
            else if (g.armed != 0 && (Math.Sign(y) != g.armed || Mathf.Abs(y) < t.loadGate))
            {
                if (g.transitionAt < 0) g.transitionAt = now;
                if (now - g.transitionAt > t.flickWindow) { g.armed = 0; g.transitionAt = -1; }
            }
            g.lastY = y; g.gesture = take;
            return take;
        }

        static void Event(LabSession s, string text) { s.fx = text; s.eventId++; s.eventTime = s.time; }

        static void Reset(LabSession s, LabPark park)
        {
            var k = s.mark.Copy(); float best = s.best; int id = s.eventId;
            var n = NewSession(park);
            CopyInto(n, s);
            s.x = k.x; s.y = Surface(park, k.x, k.z); s.z = k.z; s.yaw = k.yaw; s.mark = k; s.best = best; s.eventId = id;
            Event(s, "Back at the marker");
        }

        static void CopyInto(LabSession from, LabSession to)
        {
            to.x = from.x; to.y = from.y; to.z = from.z; to.yaw = from.yaw; to.v = from.v; to.vy = from.vy; to.mode = from.mode;
            to.side = from.side; to.mark = from.mark; to.time = from.time; to.pushAt = from.pushAt; to.air = from.air;
            to.quarterAir = from.quarterAir; to.flip = from.flip; to.grind = from.grind; to.grindId = from.grindId;
            to.noCatch = from.noCatch; to.chain.Clear(); to.line = from.line; to.best = from.best; to.score = from.score;
            to.bailAt = from.bailAt; to.queue = from.queue; to.fx = from.fx; to.eventId = from.eventId; to.eventTime = from.eventTime;
        }

        public static float EdgeOf(LabLedge l) => l.x + (l.edge == "right" ? .5f : -.5f) * l.width;
        public static float Edge(LabPark p) => EdgeOf(p.ledge);
        static bool Within(float x, float z, LabLedge l) => z >= l.start && z < l.end && Mathf.Abs(x - l.x) < l.width * .5f;
        public static float QuarterLength(LabQuarter q) => q.radius * Mathf.Sin(q.angle);

        public static void QuarterProfile(LabQuarter q, float d, out float h, out float slope)
        {
            float a = Clamp(d, 0, QuarterLength(q)), root = Mathf.Sqrt(q.radius * q.radius - a * a);
            h = q.radius - root; slope = a / root;
        }

        public struct QuarterHit { public LabQuarter q; public float d, h, slope; }

        public static bool QuarterAt(LabPark p, float x, float z, out QuarterHit hit)
        {
            foreach (var q in p.quarters)
            {
                float d = (z - q.toe) * q.dir;
                if (Mathf.Abs(x - q.x) <= q.width * .5f && d >= 0 && d <= QuarterLength(q) + 1e-6f)
                {
                    QuarterProfile(q, d, out float h, out float slope);
                    hit = new QuarterHit { q = q, d = d, h = h, slope = slope };
                    return true;
                }
            }
            hit = default;
            return false;
        }

        public static float Terrain(LabPark p, float x, float z)
        {
            float h = QuarterAt(p, x, z, out var qh) ? qh.h : 0;
            if (p.HasRamp)
            {
                var r = p.ramp;
                if (Mathf.Abs(x - r.x) < r.width * .5f)
                {
                    if (z >= r.start && z < r.end) h = (z - r.start) / (r.end - r.start) * r.height;
                    else if (r.runout > 0 && z >= r.end && z < r.runout) h = (r.runout - z) / (r.runout - r.end) * r.height;
                }
            }
            if (p.HasStairs)
            {
                var st = p.stairs;
                if (Mathf.Abs(x - st.x) < st.width * .5f)
                {
                    if (z >= st.approach && z < st.start) h = Mathf.Max(h, (z - st.approach) / (st.start - st.approach) * st.height);
                    else if (z >= st.start && z < st.lip) h = Mathf.Max(h, st.height);
                    else if (z >= st.lip && z < st.end)
                        h = Mathf.Max(h, (st.steps - 1 - Mathf.Floor((z - st.lip) / (st.end - st.lip) * st.steps)) * st.height / st.steps);
                }
            }
            return h;
        }

        public static float Surface(LabPark p, float x, float z)
        {
            float h = Terrain(p, x, z);
            foreach (var l in p.allLedges) if (Within(x, z, l)) h = Mathf.Max(h, l.height);
            return h;
        }

        public static float[] RailPosts(LabRail l) => new[] { l.start + .22f, (l.start + l.end) * .5f, l.end - .22f };

        static bool HitsRail(LabPark p, float x, float y, float z)
        {
            foreach (var l in p.rails)
            {
                if (Mathf.Abs(x - l.x) >= .13f) continue;
                if (y < l.height) foreach (var v in RailPosts(l)) if (Mathf.Abs(z - v) < .11f) return true;
                if (z >= l.start && z <= l.end && y > l.height - .075f && y < l.height - .015f) return true;
            }
            return false;
        }

        static void Bail(LabSession s)
        {
            s.quarterAir = null; s.mode = "bail"; s.bailAt = s.time; s.chain.Clear(); s.grind = 0; s.queue = null; s.v *= .3f; s.line = "";
            Event(s, "Bailed");
        }

        static void Takeoff(LabSession s, string trick, LabTuning t)
        {
            bool exit = s.mode == "grind";
            if (exit) { s.noCatch = true; s.chain.Add(s.grind > .15f ? "50–50 grind" : "Tap"); s.grind = 0; }
            if (!exit) s.chain.Clear();
            s.mode = "air"; s.air = 0; s.vy = exit ? t.popOut : t.pop; s.flip = trick;
            s.queue = null; s.chain.Add(trick); Event(s, trick);
        }

        public static float Points(string piece) =>
            piece.Contains("grind") ? 180 : Tricks.TryGetValue(piece, out var t) ? t[3] : 50;

        static void Bank(LabSession s)
        {
            if (s.chain.Count == 0) return;
            string label = string.Join("  ›  ", s.chain);
            float n = 0; foreach (var v in s.chain) n += Points(v);
            s.score = n;
            s.best = Mathf.Max(s.best, s.score); s.chain.Clear(); s.line = label; Event(s, "Clean landing");
        }

        /// <summary>One fixed step (core.js tick).</summary>
        public static void Tick(LabSession s, LabCmd cmd, LabPark park, LabTuning t, float dt = DT)
        {
            s.time += dt;
            var paths = park.tracks;
            if (cmd.reset) { Reset(s, park); return; }
            if (cmd.marker && s.mode == "roll") { s.mark = new LabMark { x = s.x, z = s.z, yaw = s.yaw }; Event(s, "Session marker set"); }
            if (!string.IsNullOrEmpty(cmd.pop)) s.queue = new LabQueue { name = cmd.pop, until = s.time + .115f };
            if (s.queue != null && s.queue.until < s.time) s.queue = null;
            if (s.mode == "bail")
            {
                s.x += Mathf.Sin(s.yaw) * s.v * dt; s.z += Mathf.Cos(s.yaw) * s.v * dt;
                s.v = Mathf.Max(0, s.v - 3.5f * dt);
                if (s.time - s.bailAt > 1.08f) Reset(s, park);
                return;
            }
            if (s.quarterAir != null)
            {
                var a = s.quarterAir; var q = a.q;
                s.air += dt;
                float u = Clamp(s.air / a.duration, 0, 1), v = 1 - u;
                // A guided aerial kickturn: keep the launch tangent, turn at the apex, come back down the transition.
                s.z = q.toe + q.dir * (QuarterLength(q) + a.@out * Mathf.Sin(2 * Mathf.PI * u) / (2 * Mathf.PI));
                s.x = Clamp(a.x + a.drift * u, q.x - q.width * .5f + .24f, q.x + q.width * .5f - .24f);
                s.y = a.h + a.vy * a.duration * u * v; s.vy = a.vy * (1 - 2 * u);
                s.yaw = Wrap(a.yaw + (q.dir == 1 ? 1 : -1) * Mathf.PI * (u * u * (3 - 2 * u)));
                if (u >= 1)
                {
                    s.quarterAir = null; s.mode = "roll"; s.z = q.toe + q.dir * (QuarterLength(q) - .003f);
                    s.y = Terrain(park, s.x, s.z); s.vy = 0; s.v = a.speed * .96f;
                    s.yaw = q.dir == 1 ? Mathf.PI : 0; s.flip = ""; s.noCatch = false; Bank(s);
                    if (s.chain.Count == 0 && string.IsNullOrEmpty(a.trick)) Event(s, "Re-entry");
                }
                return;
            }
            if (s.mode == "grind")
            {
                var l = paths[s.grindId];
                if (s.queue != null) Takeoff(s, s.queue.name, t);
                else
                {
                    s.grind += dt; s.v = Mathf.Max(1.3f, s.v - t.grindLoss * dt); s.z += Mathf.Sign(Mathf.Cos(s.yaw)) * s.v * dt;
                    if (s.z > l.end + .03f || s.z < l.start - .03f)
                    {
                        if (s.grind > .15f) s.chain.Add("50–50 grind");
                        s.mode = "air"; s.air = 0; s.vy = 0; s.flip = ""; s.grind = 0;
                    }
                    return;
                }
            }
            bool grounded = s.mode == "roll";
            bool onQuarter = false; QuarterHit approach = default;
            if (grounded) onQuarter = QuarterAt(park, s.x, s.z, out approach);
            if (grounded && (!onQuarter || approach.slope < .25f) && cmd.push && s.time >= s.pushAt)
            {
                s.v = Mathf.Min(t.maxSpeed, s.v + t.pushImpulse * (1 - s.v / (t.maxSpeed * 1.5f))); s.pushAt = s.time + .47f; Event(s, "Push");
            }
            float steer = Clamp(cmd.steer, -1, 1), roll = grounded ? (cmd.brake ? t.brake : t.rollLoss) : .05f;
            s.v = Mathf.Max(0, s.v - roll * dt);
            s.yaw = Wrap(s.yaw + (grounded ? t.turnRate : .78f) * steer * dt * (s.v < .15f ? .43f : 1.0f));
            float longitudinal = Mathf.Cos(s.yaw) * s.v, lateral = Mathf.Sin(s.yaw) * s.v;
            if (onQuarter)
            {
                var q = approach.q; float slope = approach.slope, norm = Mathf.Sqrt(1 + slope * slope);
                float axis = longitudinal - q.dir * t.gravity * .72f * slope / norm * dt;
                // Let gravity turn a coast round naturally rather than leaving the skater hanging mid-transition.
                if (axis * q.dir < 0 && longitudinal * q.dir >= 0 && slope > .04f) { s.yaw = q.dir == 1 ? Mathf.PI : 0; lateral = 0; }
                longitudinal = axis / norm;
                s.v = Mathf.Min(t.maxSpeed, Mathf.Sqrt(axis * axis + lateral * lateral));
            }
            if (grounded && s.queue != null && (!onQuarter || approach.slope < 1.7f)) Takeoff(s, s.queue.name, t);
            float oldY = s.y, px = s.x, pz = s.z;
            s.x += lateral * dt; s.z += longitudinal * dt;
            if (onQuarter && s.mode == "roll")
            {
                var q = approach.q; float len = QuarterLength(q);
                if ((s.z - q.toe) * q.dir > len && Mathf.Abs(s.x - q.x) < q.width * .5f && longitudinal * q.dir > 0)
                {
                    QuarterProfile(q, len, out float h, out float slope);
                    float tangential = longitudinal * q.dir * slope;
                    string name = s.queue?.name ?? "";
                    s.x = Clamp(s.x, q.x - q.width * .5f + .24f, q.x + q.width * .5f - .24f);
                    s.y = h; s.z = q.toe + q.dir * len;
                    // At crawling speed, tuck straight back into the transition.
                    if (tangential < 1.45f && name == "")
                    {
                        s.z -= q.dir * .003f; s.y = Terrain(park, s.x, s.z); s.yaw = q.dir == 1 ? Mathf.PI : 0; s.v = .9f;
                        return;
                    }
                    float vy = Mathf.Max(name != "" ? 3.9f : 2.35f, tangential + (name != "" ? 1.1f : .52f)), duration = 2 * vy / (t.gravity * .90f);
                    s.mode = "air"; s.air = 0; s.vy = vy; s.flip = name; s.queue = null; s.chain.Clear(); if (name != "") s.chain.Add(name);
                    s.quarterAir = new LabQuarterAir
                    {
                        q = q, h = h, duration = duration, vy = vy, x = s.x, yaw = q.dir == 1 ? 0 : Mathf.PI, speed = s.v,
                        @out = longitudinal * q.dir * duration, drift = lateral * duration * .52f, trick = name,
                    };
                    Event(s, name != "" ? name : "Lip air");
                    return;
                }
            }
            if (s.mode == "air")
            {
                s.air += dt; s.y += s.vy * dt; s.vy -= t.gravity * dt;
                float forward = Mathf.Abs(Wrap(s.yaw)) < Mathf.PI * .5f ? 0 : Mathf.PI;
                float heading = Mathf.Abs(Wrap(s.yaw - forward));
                bool eligible = !s.noCatch && s.vy < 0 && s.v > 1.08f && heading < t.catchAngle && Finishable(s);
                if (eligible)
                {
                    for (int i = 0; i < paths.Count; i++)
                    {
                        var l = paths[i];
                        float width = l.rail ? Mathf.Min(.25f, t.catchWidth) : t.catchWidth;
                        if (oldY >= l.height && s.y <= l.height && s.z >= l.start && s.z <= l.end && Mathf.Abs(s.x - l.trackX) < width)
                        {
                            s.grindId = i; s.mode = "grind"; s.x = l.trackX; s.y = l.height; s.yaw = forward; s.vy = 0; s.flip = ""; s.grind = 0;
                            Event(s, "50–50 grind");
                            return;
                        }
                    }
                }
                LabLedge onLedge = null;
                foreach (var l in park.allLedges) if (Within(s.x, s.z, l)) { onLedge = l; break; }
                float hh = Surface(park, s.x, s.z);
                bool onQ = QuarterAt(park, s.x, s.z, out _);
                if (s.y <= hh && (s.vy < 0 || oldY > Surface(park, px, pz) - .04f && onQ))
                {
                    if (oldY < hh - .09f && !onQ) { s.x = px; s.z = pz; s.y = Surface(park, px, pz); Bail(s); return; }
                    s.y = hh; s.vy = 0;
                    if (!Finishable(s) || (onLedge != null && heading > t.landAngle)) Bail(s);
                    else { s.mode = "roll"; s.flip = ""; s.noCatch = false; Bank(s); }
                }
            }
            else
            {
                float h = Surface(park, s.x, s.z);
                float support = Surface(park, px, pz);
                if (h > support + .075f && !QuarterAt(park, s.x, s.z, out _)) { s.x = px; s.z = pz; Bail(s); return; }
                if (support - h > .07f)
                {
                    // Drop off the bank or the upper stair lip rather than snapping down.
                    s.y = support; s.mode = "air"; s.vy = 0; s.air = 0; s.flip = ""; s.noCatch = true;
                }
                else s.y = h;
            }
            if (HitsRail(park, s.x, s.y, s.z)) { s.x = px; s.z = pz; Bail(s); return; }
            var b = park.bounds;
            if (s.x < b.minX || s.x > b.maxX || s.z < b.minZ || s.z > b.maxZ)
            {
                s.x = Clamp(s.x, b.minX, b.maxX); s.z = Clamp(s.z, b.minZ, b.maxZ); Bail(s);
            }
        }
    }
}
