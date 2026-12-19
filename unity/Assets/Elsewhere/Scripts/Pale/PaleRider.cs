using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere.Pale
{
    /// <summary>Skis or a snowboard: how each one handles.</summary>
    public class PaleGear
    {
        public string Name; public float Turn, Grip, Drag, Ollie, Spin, Flip;
        public static readonly PaleGear Ski = new PaleGear { Name = "skis", Turn = 2.05f, Grip = 6.0f, Drag = 0.0019f, Ollie = 6.6f, Spin = 8.6f, Flip = 7.0f };
        public static readonly PaleGear Board = new PaleGear { Name = "snowboard", Turn = 1.8f, Grip = 4.6f, Drag = 0.0021f, Ollie = 7.0f, Spin = 9.6f, Flip = 6.4f };
    }

    public struct RiderInput { public float steer, tuck, brake, spin, flip; public bool jump, grab; }

    /// <summary>Something that happened this frame (for score, sound and the HUD).</summary>
    public class RiderEvent
    {
        public string type, why;
        public bool clean, dropping;
        public float airTime, spin, flip, grab, impact, time, max;
    }

    /// <summary>
    /// The rider on snow, inside ice tunnels, on frozen lips and in the air. Mechanics only; the look
    /// comes from the art pack. Ported from the web preview's rider.js (same numbers).
    /// </summary>
    public class PaleRider
    {
        public const float G = 12f, MaxSpeed = 46f;
        public enum Mode { Air, Ground, Rail, Crash }

        public Vector3 pos, vel, fwd = Vector3.forward, up = Vector3.up, n = Vector3.up;
        public bool board;
        public PaleGear Gear => board ? PaleGear.Board : PaleGear.Ski;
        public Mode mode = Mode.Air;
        public float airYaw, airPitch, airTime, grabTime, grace, lean, crashT, carve;
        public string crashWhy = "";
        public bool switchStance, dropping, spinArmed, flipArmed;
        public PaleLand.Rail? rail; float railT, railLen, railSpeed, railTime; Vector3 railDir; int railSign;
        public float tubeAngle, tubeMax; float? tubePrev; public bool inTube;
        public Vector3 safePos, safeFwd = Vector3.forward; float safeT;
        public readonly List<RiderEvent> events = new List<RiderEvent>();
        public string surface = "snow";

        // The last contact.
        public float sdf; public Vector3 cn = Vector3.up; public string kind = "snow"; public PaleLand.Feature tunnel; public PaleLand.TubeLocal local;

        public float Speed => vel.magnitude;

        void Ev(string type) => events.Add(new RiderEvent { type = type });

        public void SetGear(bool isBoard) { board = isBoard; }

        // ---- Contact with the nearest solid surface (sdf > 0 = clear of it) ---------------------

        public void Contact(Vector3 p)
        {
            tunnel = null; kind = "snow";
            float best = float.PositiveInfinity;
            Vector3 bestN = Vector3.up;
            foreach (var f in PaleLand.Near(p.x, p.z, PaleLand.Kind.Tunnel))
            {
                var L = PaleLand.TunnelLocal(f, p);
                if (L.s < -0.4 || L.s > f.tubeLen + 0.4 || L.d < 1e-4) continue;
                if (L.d < f.R + f.shell * 0.5)
                {
                    sdf = (float)(f.R - L.d); cn = -L.r / (float)L.d; kind = "tunnel"; tunnel = f; local = L;
                    return;
                }
                float s = (float)(L.d - (f.R + f.shell));
                if (s < best) { best = s; bestN = L.r / (float)L.d; kind = "ice"; }
            }
            float h = PaleLand.H(p.x, p.z);
            Vector3 nn = PaleLand.Normal(p.x, p.z);
            float st = (p.y - h) * nn.y;
            if (st < best) { best = st; bestN = nn; kind = "snow"; }
            sdf = best; cn = bestN;
        }

        // ---- Entry points ----------------------------------------------------------------------

        public void DropFrom(Vector3 p, Vector3 v, Vector3 forward)
        {
            pos = p; vel = v;
            forward.y = 0; fwd = forward.sqrMagnitude > 1e-4f ? forward.normalized : Vector3.forward;
            mode = Mode.Air; airYaw = airPitch = airTime = grabTime = 0; grace = 0.2f; dropping = true;
            var fr = PaleLand.ValleyFrame(p.x, p.z);
            float sx = (float)PaleLand.ValleyX(fr.k, 0, p.z);
            safePos = new Vector3(sx, PaleLand.H(sx, p.z), p.z); safeFwd = Vector3.forward;
            Ev("drop");
        }

        public void Respawn()
        {
            pos = safePos; pos.y = PaleLand.H(pos.x, pos.z) + 0.05f;
            n = PaleLand.Normal(pos.x, pos.z);
            fwd = Vector3.ProjectOnPlane(safeFwd, n).normalized;
            vel = fwd * 7f;
            mode = Mode.Ground; airYaw = airPitch = 0; up = Vector3.up;
            Ev("respawn");
        }

        public void Crash(string why)
        {
            if (mode == Mode.Crash) return;
            mode = Mode.Crash; crashT = 0; crashWhy = why; rail = null;
            events.Add(new RiderEvent { type = "crash", why = why });
        }

        public void Step(float dt, RiderInput inp)
        {
            int sub = Mathf.Clamp(Mathf.CeilToInt(dt / (1f / 240f)), 1, 6);
            float h = dt / sub;
            for (int i = 0; i < sub; i++) { StepOnce(h, inp); inp.jump = false; }
            SafePoint(dt);
        }

        void StepOnce(float dt, RiderInput inp)
        {
            if (mode == Mode.Crash)
            {
                crashT += dt;
                vel *= Mathf.Exp(-2.5f * dt);
                vel.y -= G * dt;
                pos += vel * dt;
                Contact(pos);
                if (sdf < 0) { pos += cn * -sdf; float vn = Vector3.Dot(vel, cn); if (vn < 0) vel -= cn * vn * 1.3f; }
                if (crashT > 1.7f) Respawn();
                return;
            }
            if (mode == Mode.Rail) { RailStep(dt, inp); return; }
            grace = Mathf.Max(0, grace - dt);
            if (mode == Mode.Ground) GroundStep(dt, inp); else AirStep(dt, inp);
            Pillars();
            TryRail();
            Tube();
            if (pos.y < PaleLand.BaseHeight(pos.x, pos.z) - 3 && PaleLand.CrevasseUnder(pos.x, pos.z, 1.5) != null) Crash("crevasse");
        }

        void GroundStep(float dt, RiderInput inp)
        {
            var gear = Gear;
            Contact(pos);
            Vector3 nn = cn;
            n = nn;
            bool tube = kind == "tunnel";
            surface = kind;

            // Glacial magic: in an ice tunnel gravity is gentler and steering pushes you round the wall,
            // so you can carve up the side, over the roof and down again (Will: "do 360s").
            vel.y -= G * (tube ? 0.45f : 1f) * dt;
            fwd = Vector3.ProjectOnPlane(fwd, nn);
            if (fwd.sqrMagnitude < 1e-6f) fwd = Vector3.ProjectOnPlane(vel, nn);
            fwd.Normalize();
            float spd = Speed;
            if (tube)
            {
                Vector3 ax = tunnel.dir; if (Vector3.Dot(vel, ax) < 0) ax = -ax;
                ax = Vector3.ProjectOnPlane(ax, nn).normalized;
                fwd = Vector3.Lerp(fwd, ax, Mathf.Min(1, dt * 6)).normalized;
                if (Mathf.Abs(inp.steer) > 0.05f && spd < 38f)
                {
                    Vector3 right = Vector3.Cross(nn, fwd).normalized;
                    vel += right * (inp.steer * 30f * dt);
                }
            }
            else
            {
                float turnRate = gear.Turn * (0.55f + 0.45f * Mathf.Min(1, spd / 14f)) * (1 + 0.6f * inp.brake);
                fwd = Quaternion.AngleAxis(inp.steer * turnRate * dt * Mathf.Rad2Deg, nn) * fwd;
            }

            float vnorm = Vector3.Dot(vel, nn);
            Vector3 vt = vel - nn * vnorm;
            float st = vt.magnitude;
            float a = st > 1e-4f ? Vector3.Dot(vt, fwd) / st : 1f;
            if (a < -0.35f && st > 2.5f && !tube) { fwd = -fwd; switchStance = !switchStance; a = -a; }
            // Carve: the edges turn the velocity toward the heading, keeping most of the speed.
            float grip = tube ? 0.15f : gear.Grip * (1 - 0.55f * inp.brake) * (kind == "snow" ? 1f : 0.8f);
            float k = 1 - Mathf.Exp(-grip * dt);
            if (st > 0.05f)
            {
                float lateral = Mathf.Sqrt(Mathf.Max(0, 1 - a * a));
                carve += ((lateral * Mathf.Min(1, st / 10f) + inp.brake * 0.8f) - carve) * Mathf.Min(1, dt * 8);
                vt = Vector3.Lerp(vt, fwd * st, k);
                vt *= 1 - lateral * 0.25f * k;
            }
            st = vt.magnitude;
            if (st > 0.01f)
            {
                float drag = gear.Drag * (1 - 0.55f * inp.tuck) * st * st;
                float fric = (kind == "snow" ? 0.04f : 0.015f) * G * Mathf.Abs(nn.y) + inp.brake * 9f;
                float dec = Mathf.Min(st, (drag + fric) * dt);
                vt *= (st - dec) / st;
            }
            if (inp.tuck > 0 && st < 9) vt += fwd * (3.2f * inp.tuck * dt);
            st = vt.magnitude;
            if (st > MaxSpeed) vt *= 1 - (st - MaxSpeed) * 0.02f * dt * 10;
            vel = vt + nn * vnorm;
            lean += ((-inp.steer * Mathf.Min(1, st / 12f)) - lean) * Mathf.Min(1, dt * 6);

            if (inp.jump)
            {
                vel += nn * gear.Ollie + fwd * 0.6f;
                TakeOff("ollie");
                pos += vel * dt;
                return;
            }
            pos += vel * dt;

            string before = surface;
            Contact(pos);
            float vn2 = Vector3.Dot(vel, cn);
            if (sdf < 0)
            {
                pos += cn * -sdf;
                if (vn2 < 0) vel -= cn * vn2;
            }
            else if ((sdf < 0.6f && vn2 < 0.9f) || (kind != before && sdf < 1.6f && vn2 < 4f) || (kind == "tunnel" && sdf < 1.2f && vn2 < 3.5f && Speed > 7f))
            {
                pos -= cn * sdf;
                if (vn2 > 0) vel -= cn * vn2;
            }
            else TakeOff(sdf >= 0.6f ? "lip" : "crest");
            up = Vector3.Lerp(up, cn, Mathf.Min(1, dt * 12)).normalized;
        }

        void TakeOff(string why)
        {
            mode = Mode.Air; airYaw = airPitch = airTime = grabTime = 0; grace = 0.12f;
            spinArmed = flipArmed = false;
            events.Add(new RiderEvent { type = "air", why = why });
        }

        void AirStep(float dt, RiderInput inp)
        {
            var gear = Gear;
            vel.y -= G * dt;
            float s = Speed;
            if (s > 0.1f) vel *= 1 - Mathf.Min(0.02f, 0.0009f * s * dt);
            // The robe billows on a saucer drop, capping the fall at about 24 m/s.
            if (dropping && vel.y < -24f) vel.y += (-24f - vel.y) * Mathf.Min(1, dt * 3);
            airTime += dt;
            // Spins and flips need a fresh press in the air, so a held carve or tuck doesn't flip you.
            if (inp.spin == 0) spinArmed = true;
            if (inp.flip == 0) flipArmed = true;
            float spin = spinArmed ? inp.spin : 0, flip = flipArmed ? inp.flip : 0;
            airYaw += spin * gear.Spin * dt;
            airPitch += flip * gear.Flip * dt;
            if (inp.grab) grabTime += dt;
            // Landing assist: with nothing held, ease toward the nearest clean landing (straight or switch).
            if (spin == 0 && airTime > 0.15f) { float t = Mathf.Round(airYaw / Mathf.PI) * Mathf.PI; airYaw += (t - airYaw) * Mathf.Min(1, dt * 3.5f); }
            if (flip == 0 && airTime > 0.15f) { float t = Mathf.Round(airPitch / (Mathf.PI * 2)) * Mathf.PI * 2; airPitch += (t - airPitch) * Mathf.Min(1, dt * 3); }
            Vector3 side = new Vector3(vel.z, 0, -vel.x).normalized;
            vel += side * (inp.steer * 1.2f * dt * (inp.spin != 0 ? 0 : 1));   // Unity's +x is right
            up = Vector3.Lerp(up, Vector3.up, Mathf.Min(1, dt * 1.5f)).normalized;
            lean *= Mathf.Exp(-3 * dt);
            pos += vel * dt;
            if (grace > 0) return;
            Contact(pos);
            if (sdf < 0) { pos += cn * -sdf; Land(); }
        }

        static float WrapTo(float a, float period)
        {
            a = ((a % period) + period) % period;
            return a > period / 2 ? a - period : a;
        }

        void Land()
        {
            float impact = -Vector3.Dot(vel, cn);
            float yawErr = Mathf.Abs(WrapTo(airYaw, Mathf.PI));
            float pitchErr = Mathf.Abs(WrapTo(airPitch, Mathf.PI * 2));
            bool wasDrop = dropping; dropping = false;
            fwd = Quaternion.AngleAxis(airYaw * Mathf.Rad2Deg, cn) * Vector3.ProjectOnPlane(fwd, cn).normalized;
            int halfTurns = Mathf.RoundToInt(Mathf.Abs(airYaw) / Mathf.PI);
            if (halfTurns % 2 == 1) { switchStance = !switchStance; fwd = -fwd; }
            float vn = Vector3.Dot(vel, cn);
            if (vn < 0) vel -= cn * vn;
            // A saucer drop lands in deep powder: always survivable, but it scrubs speed.
            bool tooHard = !wasDrop && impact > 30f;
            if (wasDrop) vel *= 0.55f;
            if ((!wasDrop && (pitchErr > 0.95f || yawErr > 1.0f)) || tooHard) { Crash(tooHard ? "impact" : "landing"); return; }
            bool clean = yawErr < 0.4f && pitchErr < 0.45f;
            if (!clean) vel *= 0.8f;
            mode = Mode.Ground; up = cn;
            events.Add(new RiderEvent { type = "land", clean = clean, airTime = airTime, spin = Mathf.Abs(airYaw), flip = airPitch, grab = grabTime, impact = impact, dropping = wasDrop });
        }

        void Pillars()
        {
            foreach (var s in PillarsNear(pos.x, pos.z))
            {
                if (pos.y > s.y + s.h || pos.y < s.y - 2) continue;
                float dx = pos.x - s.x, dz = pos.z - s.z, d = Mathf.Sqrt(dx * dx + dz * dz), r = s.r + 0.35f;
                if (d >= r || d < 1e-4f) continue;
                float nx = dx / d, nz = dz / d, vn = vel.x * nx + vel.z * nz;
                if (pos.y > s.y + s.h - 0.8f && vel.y <= 0)
                {
                    pos.y = s.y + s.h;
                    if (mode == Mode.Air) { vel.y = 0; mode = Mode.Ground; events.Add(new RiderEvent { type = "land", clean = true, airTime = airTime }); }
                    continue;
                }
                pos.x = s.x + nx * r; pos.z = s.z + nz * r;
                if (vn < -11f) { Crash("ice"); return; }
                if (vn < 0) { vel.x -= nx * vn * 1.4f; vel.z -= nz * vn * 1.4f; Ev("bump"); }
            }
        }

        public static IEnumerable<PaleLand.Pillar> PillarsNear(float x, float z)
        {
            foreach (var f in PaleLand.FeaturesNear(PaleLand.ValleyFrame(x, z).k, z))
            {
                if (f.type == PaleLand.Kind.Seracs) foreach (var s in f.shards) yield return s;
                else if (f.type == PaleLand.Kind.Frozen) yield return f.block;
            }
        }

        void TryRail()
        {
            if (mode == Mode.Rail || mode == Mode.Crash) return;
            foreach (var f in PaleLand.Near(pos.x, pos.z, PaleLand.Kind.Falls))
            {
                var r = f.rail;
                Vector3 d = r.b - r.a;
                float L2 = d.sqrMagnitude, L = Mathf.Sqrt(L2);
                float t = Vector3.Dot(pos - r.a, d) / L2;
                if (t < 0 || t > 1) continue;
                Vector3 p = r.a + d * t;
                float hd = new Vector2(pos.x - p.x, pos.z - p.z).magnitude, above = pos.y - p.y;
                if (hd > 1.0f || above < -0.35f || above > 1.3f) continue;
                float along = Vector3.Dot(vel, d) / L;
                if (Mathf.Abs(along) < 3) continue;
                if (mode == Mode.Ground && above < 0.1f) continue; // must ollie onto it
                mode = Mode.Rail; rail = r; railT = t; railLen = L;
                railSign = along >= 0 ? 1 : -1; railSpeed = Mathf.Abs(along); railTime = 0;
                railDir = d / L * railSign;
                Ev("rail-on");
                return;
            }
        }

        void RailStep(float dt, RiderInput inp)
        {
            railSpeed += -G * railDir.y * dt - 0.6f * dt;
            railTime += dt;
            railT += railSign * railSpeed * dt / railLen;
            var r = rail.Value;
            pos = Vector3.Lerp(r.a, r.b, railT) + Vector3.up * 0.06f;
            vel = railDir * railSpeed;
            fwd = new Vector3(railDir.x, 0, railDir.z).normalized;
            up = Vector3.Lerp(up, Vector3.up, Mathf.Min(1, dt * 8));
            lean = Mathf.Sin(railTime * 7) * 0.25f;
            bool off = railT < 0 || railT > 1 || railSpeed < 0.5f;
            if (inp.jump || off)
            {
                if (inp.jump) vel.y += Gear.Ollie * 0.9f;
                events.Add(new RiderEvent { type = "rail-off", time = railTime });
                rail = null;
                TakeOff("rail");
            }
        }

        // Count full loops round the inside of an ice tunnel.
        void Tube()
        {
            if (kind == "tunnel" && mode == Mode.Ground && tunnel != null)
            {
                Vector3 ax = tunnel.dir;
                Vector3 right = Vector3.Cross(Vector3.up, ax).normalized;
                Vector3 upT = Vector3.Cross(ax, right).normalized;
                float ang = Mathf.Atan2(Vector3.Dot(local.r, right), -Vector3.Dot(local.r, upT));
                if (tubePrev.HasValue)
                {
                    float da = ang - tubePrev.Value;
                    if (da > Mathf.PI) da -= Mathf.PI * 2;
                    if (da < -Mathf.PI) da += Mathf.PI * 2;
                    tubeAngle += da;
                    tubeMax = Mathf.Max(tubeMax, Mathf.Abs(tubeAngle));
                    if (Mathf.Abs(tubeAngle) >= Mathf.PI * 2) { Ev("tube-360"); tubeAngle = 0; }
                }
                tubePrev = ang;
                if (!inTube) { inTube = true; Ev("tube-in"); }
            }
            else if (inTube && kind != "tunnel" && !InsideAnyTube())
            {
                inTube = false;
                events.Add(new RiderEvent { type = "tube-out", max = tubeMax });
                tubeAngle = 0; tubePrev = null; tubeMax = 0;
            }
        }

        bool InsideAnyTube()
        {
            foreach (var f in PaleLand.Near(pos.x, pos.z, PaleLand.Kind.Tunnel))
            {
                var L = PaleLand.TunnelLocal(f, pos);
                if (L.s > -0.4 && L.s < f.tubeLen + 0.4 && L.d < f.R) return true;
            }
            return false;
        }

        void SafePoint(float dt)
        {
            safeT += dt;
            if (mode != Mode.Ground || kind != "snow" || safeT < 0.6f) return;
            var fr = PaleLand.ValleyFrame(pos.x, pos.z);
            if (System.Math.Abs(fr.l) > fr.floor + 30) return;
            if (PaleLand.CrevasseUnder(pos.x, pos.z) != null) return;
            safeT = 0; safePos = pos;
            Vector3 f = new Vector3(vel.x, 0, vel.z);
            if (f.sqrMagnitude < 0.01f) f = new Vector3(fwd.x, 0, fwd.z);
            safeFwd = f.normalized;
        }

        /// <summary>How to draw the rider: facing, surface up, spins and flips in the air, lean, tumble.</summary>
        public Quaternion Pose()
        {
            Vector3 u = mode == Mode.Ground ? n : up;
            Vector3 f = Vector3.ProjectOnPlane(fwd, u);
            if (f.sqrMagnitude < 1e-6f) f = Vector3.forward;
            var q = Quaternion.LookRotation(f.normalized, u);
            if (mode == Mode.Air) q *= Quaternion.Euler(0, airYaw * Mathf.Rad2Deg, 0) * Quaternion.Euler(-airPitch * Mathf.Rad2Deg, 0, 0);
            q *= Quaternion.Euler(0, 0, lean * 0.45f * Mathf.Rad2Deg);
            if (mode == Mode.Crash) q *= Quaternion.AngleAxis(crashT * 9f * Mathf.Rad2Deg, new Vector3(1, 0.3f, 0.2f).normalized);
            return q;
        }
    }
}
