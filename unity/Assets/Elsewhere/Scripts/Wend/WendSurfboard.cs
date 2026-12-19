using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// Will: "hop off the ship and get on a surfboard ... prototype some tricks ... skateboarding style
    /// tricks ... a 360 flip or a hard flip, or a ghetto bird". The warlock rides this like any ride
    /// (IRide). W pushes him along with magic, Shift boosts, A/D carve, hold and let go of Space to
    /// ollie. Ramps, bowls and rolling waves (WendSea) throw him into the air, where tricks and spins
    /// score; land straight or fully switch, or bail. E near the longship hops back aboard. Same feel
    /// numbers as prototypes/wend/game.js.
    /// </summary>
    public class WendSurfboard : MonoBehaviour, IRide
    {
        // Feel.
        const float Thrust = 13f, Boost = 24f, Cap = 20f, BoostCap = 31f, SlopeG = 9f, AirG = 17f, Carve = 5.5f, Turn = 2.6f;
        const float PopMin = 5f, PopMax = 10.5f, CrouchFull = 0.55f, LandSlack = 0.62f, HopRange = 22f;

        class TrickDef { public string id; public float t, roll, pitch, yaw, body; public int pts; }
        static readonly TrickDef[] Tricks =
        {
            new TrickDef { id = "kickflip", t = 0.5f, roll = 1f, pts = 100 },
            new TrickDef { id = "heelflip", t = 0.5f, roll = -1f, pts = 100 },
            new TrickDef { id = "treflip", t = 0.68f, roll = 1f, yaw = 1f, pts = 260 },
            new TrickDef { id = "hardflip", t = 0.62f, pitch = -1f, yaw = 0.5f, pts = 230 },
            new TrickDef { id = "impossible", t = 0.58f, pitch = 1f, pts = 200 },
            new TrickDef { id = "ghettobird", t = 0.8f, pitch = -1f, yaw = 0.5f, body = 0.5f, pts = 380 },
            new TrickDef { id = "bigspin", t = 0.62f, yaw = 1f, body = 0.5f, pts = 220 },
            new TrickDef { id = "shuvit", t = 0.45f, yaw = 0.5f, pts = 80 },
        };

        Transform tilt, flip, rider, seat;
        public Longship Ship;
        float sea;   // sea level

        // State.
        Vector3 vel; float vy, yaw, spin, airT, crouch, bail, trickT, hop = -1f, tiltX, tiltZ;
        bool air, switchStance, jumpWas;
        TrickDef trick;
        readonly List<TrickDef> done = new List<TrickDef>();
        Vector3 hopFrom;
        WarlockController rideCtl;
        ParticleSystem spray;

        // Combo.
        float comboPts, comboTimer; readonly List<string> comboNames = new List<string>();
        public int ComboCount => comboNames.Count;
        public bool Airborne => air;
        public bool InDrink => bail > 0f;
        public float Speed => new Vector2(vel.x, vel.z).magnitude;
        public bool Active { get; private set; }

        public string Label => bail > 0f ? "in the drink" : air ? "airborne!" : "surfing" + (switchStance ? " (switch)" : "");
        public float FollowDistance => 9.5f;
        public float FollowHeight => 3.2f;
        public Transform Seat => seat;

        public static WendSurfboard Make(Transform parent)
        {
            var go = new GameObject("Wend surfboard");
            go.transform.SetParent(parent, false);
            go.layer = 2;
            var b = go.AddComponent<WendSurfboard>();
            b.Build();
            go.SetActive(false);
            return b;
        }

        void Build()
        {
            var A = WendArt.D.surfboard;
            tilt = new GameObject("Tilt").transform; tilt.SetParent(transform, false);
            flip = new GameObject("Flip").transform; flip.SetParent(tilt, false);
            var deck = new MeshBuilder(); deck.Sphere(Vector3.zero, new Vector3(0.34f, 0.07f, 1.1f), 12, 5);
            WendLook.Piece(flip, "Board", deck, WendLook.Lit(WendArt.C(A.deck), WendArt.C(A.glow) * 0.15f));
            var rail = new MeshBuilder(); rail.Beam(new Vector3(0, 0.07f, -0.9f), new Vector3(0, 0.07f, 0.9f), 0.06f, 0.02f);
            WendLook.Piece(flip, "Stripe", rail, WendLook.Glow(A.stripe, 1.8f));
            var fin = new MeshBuilder(); fin.Cone(new Vector3(0, -0.38f, -0.8f), 0.1f, 0.33f, 4);
            WendLook.Piece(flip, "Fin", fin, WendLook.Lit(A.rail));
            rider = new GameObject("Rider").transform; rider.SetParent(tilt, false); rider.localPosition = new Vector3(0, 0.1f, 0);
            // Surf stance: side-on to the board.
            seat = new GameObject("Seat").transform; seat.SetParent(rider, false); seat.localRotation = Quaternion.Euler(0f, 90f, 0f);
            var light = new GameObject("Board glow").AddComponent<Light>();
            light.transform.SetParent(transform, false); light.transform.localPosition = new Vector3(0, 0.6f, 0);
            light.type = LightType.Point; light.range = 7f; light.intensity = 1.4f; light.color = WendArt.C(A.glow);
        }

        // ------------------------------------------------------------------ IRide

        /// <summary>Hop off: dropped beside the ship, moving with her.</summary>
        public void Launch()
        {
            gameObject.SetActive(true);
            Active = true;
            sea = HavenIsle.SeaLevel;
            rideCtl = WarlockController.Current;
            if (Ship)
            {
                float sy = Ship.Yaw * Mathf.Deg2Rad;
                Vector3 f = new Vector3(Mathf.Sin(sy), 0, Mathf.Cos(sy)), r = new Vector3(f.z, 0, -f.x);
                transform.position = Ship.transform.position + r * 6f + Vector3.up * 1.6f;
                vel = f * (Ship.Speed + 3f) + r * 7f;
                yaw = sy;
            }
            vy = 5f; air = true; airT = 0f; spin = 0f; trick = null; done.Clear(); crouch = 0f; bail = 0f; hop = -1f; switchStance = false;
            if (!spray)
            {
                var foam = WendArt.C(WendRove.Mood.foam);
                spray = MagicFx.Trail(transform, foam, Color.white, 0f, 0.5f, 0.7f, 0.6f, false, 0.5f);
            }
            WendRove.Bark(WendArt.Pick(WendArt.L.boardOff), 4.5f, true);
            MagicFx.Emit(transform.position, new MagicFx.Burst { count = 30, speed = 4f, speedJitter = 2f, size = 0.4f, life = 1.3f, gravity = -0.1f, a = WendArt.C(WendArt.D.pixies.colours[0]), b = WendArt.C(WendArt.D.pixies.colours[1]), glow = true });
        }

        public void ReturnHome(WarlockController ctl)
        {
            Hide();
            if (Ship) { ctl.Board(Ship); Ship.ReturnHome(ctl); }
        }

        public void Hide() { Active = false; BankCombo(); gameObject.SetActive(false); }

        public void Drive(float camYaw, float camPitch, WarlockController ctl)
        {
            float dt = Time.deltaTime;
            rideCtl = ctl;
            // The seafarer keeps the ship near, roughly.
            if (Ship)
            {
                Vector3 tr = Speed > 2f ? new Vector3(vel.x, 0f, vel.z).normalized : new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw));
                Ship.SailTowards(transform.position, tr, dt, 1f + WendRove.Drunk * 3f);
            }
            if (hop >= 0f) { Hopping(dt, ctl); return; }
            if (bail > 0f) { Bailing(dt); return; }
            WendInput.Poll();
            Vector2 m = WarlockInput.Move;
            bool boost = WarlockInput.Run;
            Vector3 fwd = new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw));
            float pop = 0f, sp = 0f;
            bool released = jumpWas && !WarlockInput.JumpHeld;
            jumpWas = WarlockInput.JumpHeld;
            Vector3 p = transform.position;
            if (!air)
            {
                Vector2 g = WendSea.Slope(p.x, p.z);
                Vector3 acc = new Vector3(-SlopeG * g.x, 0f, -SlopeG * g.y);
                float vf = Vector3.Dot(vel, fwd);
                if (m.y > 0.1f && vf < (boost ? BoostCap : Cap)) acc += fwd * (boost ? Boost : Thrust) * m.y;
                Vector3 w = WendSea.WhirlFlow(p.x, p.z);
                acc += new Vector3(w.x, 0f, w.y) * 0.8f;
                if (w.z > 0.3f) WendRove.Bark(WendArt.Pick(WendArt.L.whirlpool));
                vel += acc * dt;
                // Carve: the rail bites; sideways slip turns into forward speed.
                float f2 = vel.x * fwd.x + vel.z * fwd.z, l = vel.x * fwd.z - vel.z * fwd.x;
                float keep = Mathf.Exp(-dt * Carve), lost = Mathf.Abs(l) * (1f - keep);
                l *= keep; f2 += (f2 >= 0f ? 1f : -1f) * lost * 0.55f;
                f2 *= Mathf.Exp(-dt * (0.16f + (m.y < -0.1f ? 1.4f : 0f)));
                vel = new Vector3(fwd.x * f2 + fwd.z * l, 0f, fwd.z * f2 - fwd.x * l);
                sp = Mathf.Abs(f2);
                yaw += m.x * Mathf.Lerp(Turn, Turn * 0.55f, Mathf.Clamp01(sp / 30f)) * dt;
                if (WarlockInput.JumpHeld) crouch = Mathf.Min(CrouchFull, crouch + dt);
                if (released) pop = Mathf.Lerp(PopMin, PopMax, crouch / CrouchFull);
                if (!WarlockInput.JumpHeld) crouch = Mathf.Max(0f, crouch - dt * 4f);
                // Hop back aboard.
                if (WarlockInput.Interact && Ship)
                {
                    if (Vector3.Distance(Flat(p), Flat(Ship.transform.position)) < HopRange) { hop = 0f; hopFrom = p; return; }
                    WendRove.Feed("Too far from the ship", "the seafarer is bringing her round");
                }
            }
            p += vel * dt;
            // Rocks and islands: bounce off; hit hard and you bail.
            var k = WendRove.World ? WendRove.World.Hit(p.x, p.z, 0.8f) : null;
            if (k.HasValue)
            {
                var r = k.Value;
                Vector3 d = new Vector3(p.x - r.x, 0f, p.z - r.y); float dist = Mathf.Max(0.01f, d.magnitude); d /= dist;
                p.x = r.x + d.x * (r.z + 0.9f); p.z = r.y + d.z * (r.z + 0.9f);
                float vn = Vector3.Dot(vel, d);
                if (vn < 0f) vel -= 1.6f * vn * d;
                if (Mathf.Abs(vn) > 9f) { transform.position = p; Bail("Rock!"); return; }
            }
            float h = sea + WendSea.Sample(p.x, p.z);
            if (!air)
            {
                // Ride the surface; leave it when it falls away faster than you do.
                float surfVy = Mathf.Clamp((h - p.y) / Mathf.Max(dt, 1e-3f), -25f, 30f);
                float predicted = p.y + vy * dt - AirG * dt * dt;
                if (pop > 0f) { vy = Mathf.Max(surfVy, 0f) + pop; air = true; airT = 0f; crouch = 0f; p.y = h; }
                else if (predicted > h + 0.22f && vy > 2f) { air = true; airT = 0f; vy -= AirG * dt; p.y = predicted; }
                else { p.y = h; vy = surfVy; }
                if (spray) { var em = spray.emission; em.rateOverTime = sp > 6f ? sp * 2.5f : 0f; }
            }
            else
            {
                if (spray) { var em = spray.emission; em.rateOverTime = 0f; }
                airT += dt;
                vy -= AirG * dt;
                p.y += vy * dt;
                spin += m.x * 6.5f * dt;
                if (trick == null && WendInput.Trick >= 0) { trick = Tricks[WendInput.Trick]; trickT = 0f; }
                if (trick != null)
                {
                    trickT += dt;
                    if (trickT >= trick.t) { done.Add(trick); trick = null; trickT = 0f; }
                }
                if (p.y <= h) { transform.position = p; Land(h); p = transform.position; if (bail > 0f) return; }
            }
            transform.position = p;
            if (comboNames.Count > 0 && !air) { comboTimer -= dt; if (comboTimer <= 0f) BankCombo(); }
            Vector2 sl = air ? Vector2.zero : WendSea.Slope(p.x, p.z);
            Place(dt, sl, m.x);
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        void Land(float h)
        {
            air = false; vy = 0f;
            var p = transform.position; p.y = h; transform.position = p;
            if (trick != null && trickT / trick.t < 0.82f) { Bail("Bailed"); return; }
            if (trick != null) { done.Add(trick); trick = null; }
            float turns = spin / Mathf.PI; int half = Mathf.RoundToInt(turns); float off = Mathf.Abs(turns - half) * Mathf.PI;
            if (off > LandSlack) { Bail("Bailed"); return; }
            int bodyHalf = 0; foreach (var t in done) if (t.body > 0f) bodyHalf++;
            if (((half + bodyHalf) % 2 + 2) % 2 == 1) switchStance = !switchStance;
            if (Speed > 2f) yaw = Mathf.Atan2(vel.x, vel.z);
            int deg = Mathf.Abs(half) * 180;
            if (airT < 0.35f && done.Count == 0 && deg < 180) { spin = 0f; return; }
            var names = new List<string>();
            if (deg >= 180) names.Add(deg == 180 ? (half > 0 ? "Frontside 180" : "Backside 180") : deg.ToString());
            float pts = deg * 0.6f + Mathf.Round(airT * 50f);
            foreach (var t in done) { names.Add(WendArt.L.Trick(t.id)); pts += t.pts; }
            if (names.Count == 0) names.Add(airT > 1.2f ? "Big air" : "Air");
            if (done.Count >= 2) pts *= 1.25f;
            comboPts += pts; comboNames.AddRange(names); comboTimer = 2.6f;
            var C = WendArt.L.combo;
            string lvl = C.Length > 0 ? C[Mathf.Min(C.Length - 1, comboNames.Count - 1)] : "";
            WendRove.Feed((switchStance ? "Switch " : "") + string.Join(" + ", names), lvl + "  +" + Mathf.RoundToInt(pts));
            WendRove.ComboLine = comboNames.Count > 1 ? "Combo x" + comboNames.Count + "  " + Mathf.RoundToInt(comboPts * comboNames.Count) : "";
            if (pts > 280f) WendRove.Toast(names[names.Count - 1]);
            WendRove.Landed();
            MagicFx.Emit(transform.position, new MagicFx.Burst { count = 40, speed = 6f, speedJitter = 3f, size = 0.5f, life = 1f, gravity = 0.6f, a = WendArt.C(WendRove.Mood.foam), b = Color.white });
            done.Clear(); spin = 0f;
        }

        void Bail(string why)
        {
            bail = 1.6f; air = false; trick = null; done.Clear(); spin = 0f;
            comboPts = 0f; comboNames.Clear(); comboTimer = 0f; WendRove.ComboLine = "";
            WendRove.Feed(why, "combo lost");
            WendRove.Bark(WendArt.Pick(WendArt.L.bail));
            MagicFx.Emit(transform.position, new MagicFx.Burst { count = 70, speed = 8f, speedJitter = 4f, size = 0.6f, life = 1.4f, gravity = 0.8f, a = WendArt.C(WendRove.Mood.foam), b = Color.white });
        }

        void Bailing(float dt)
        {
            bail -= dt;
            vel *= Mathf.Exp(-dt * 2f);
            Vector3 p = transform.position + vel * dt;
            p.y = sea + WendSea.Sample(p.x, p.z) - 0.9f;
            transform.position = p;
            flip.localRotation *= Quaternion.Euler(dt * 500f, 0f, dt * 340f);
            if (rider) rider.gameObject.SetActive(true);
            if (bail <= 0f) { flip.localRotation = Quaternion.identity; p.y += 0.9f; transform.position = p; air = false; vy = 0f; spin = 0f; }
            Place(dt, Vector2.zero, 0f);
        }

        void Hopping(float dt, WarlockController ctl)
        {
            hop += dt / 0.75f;
            Vector3 to = Ship.Seat ? Ship.Seat.position : Ship.transform.position;
            float k = Mathf.Clamp01(hop);
            Vector3 p = Vector3.Lerp(hopFrom, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 6f;
            transform.position = p;
            if (hop >= 1f)
            {
                hop = -1f;
                Hide();
                WendRove.Bark(WendArt.Pick(WendArt.L.boardOn), 4f, true);
                ctl.Board(Ship);
            }
        }

        public void BankCombo()
        {
            if (comboNames.Count == 0) return;
            int total = Mathf.RoundToInt(comboPts * comboNames.Count);
            WendRove.Score(total, comboNames.Count);
            comboPts = 0f; comboNames.Clear(); comboTimer = 0f;
        }

        void Place(float dt, Vector2 g, float steer)
        {
            float h = yaw + spin;
            transform.rotation = Quaternion.Euler(0f, h * Mathf.Rad2Deg, 0f);
            Vector3 f = new Vector3(Mathf.Sin(h), 0f, Mathf.Cos(h));
            float along = g.x * f.x + g.y * f.z, across = g.x * f.z - g.y * f.x;
            tiltX = Mathf.Lerp(tiltX, -Mathf.Atan(along) * Mathf.Rad2Deg, 1f - Mathf.Exp(-dt * 10f));
            tiltZ = Mathf.Lerp(tiltZ, (Mathf.Atan(across) + (air ? 0f : -steer * 0.35f)) * Mathf.Rad2Deg, 1f - Mathf.Exp(-dt * 8f));
            tilt.localRotation = Quaternion.Euler(tiltX, 0f, tiltZ);
            rider.localScale = new Vector3(1f, 1f - crouch / CrouchFull * 0.25f, 1f);
            if (trick != null && bail <= 0f)
            {
                float k = trickT / trick.t, e = k < 0.5f ? 2f * k * k : 1f - Mathf.Pow(-2f * k + 2f, 2f) / 2f;
                flip.localRotation = Quaternion.AngleAxis(trick.yaw * 360f * e, Vector3.up) * Quaternion.AngleAxis(trick.pitch * 360f * e, Vector3.right) * Quaternion.AngleAxis(trick.roll * 360f * e, Vector3.forward);
                flip.localPosition = new Vector3(0f, Mathf.Sin(k * Mathf.PI) * 0.5f, 0f);
                rider.localPosition = new Vector3(0f, 0.1f + Mathf.Sin(k * Mathf.PI) * 0.9f, 0f);
                rider.localRotation = Quaternion.Euler(0f, trick.body * 360f * e, 0f);
            }
            else if (bail <= 0f)
            {
                flip.localRotation = Quaternion.identity; flip.localPosition = Vector3.zero;
                rider.localPosition = new Vector3(0f, 0.1f, 0f); rider.localRotation = Quaternion.identity;
            }
        }

        void LateUpdate()
        {
            // While in the drink, the warlock bobs in the water beside the tumbling board.
            if (bail > 0f && rideCtl) rideCtl.transform.position = transform.position + Vector3.up * 0.2f;
        }
    }
}
