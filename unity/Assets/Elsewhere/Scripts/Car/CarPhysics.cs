using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere.Car
{
    /// <summary>How each car drives (catalog.js). Looks live in CarTheme under the same id.
    /// power: peak drive force in kN; top: km/h; grip / dirtGrip: tyre grip on tarmac / gravel and grass;
    /// drive: share to the rear (0 front, 1 rear); slide: how readily the rear lets go; assist: counter-steer
    /// and yaw help; downforce: grip at speed; susp: softness (rally soft, long travel).</summary>
    public class CarSpec
    {
        public string id, bay, name, sound;
        public int year;
        public float mass, power, top, grip, dirtGrip, drive, slide, assist, downforce, susp;
    }

    public static class CarCatalog
    {
        public static readonly string[] Bays = { "rally", "super", "sedan", "vintage" };

        static CarSpec C(string id, string bay, string name, int year, float mass, float power, float top, float grip, float dirt, float drive, float slide, float assist, float down, float susp, string sound)
            => new CarSpec { id = id, bay = bay, name = name, year = year, mass = mass, power = power, top = top, grip = grip, dirtGrip = dirt, drive = drive, slide = slide, assist = assist, downforce = down, susp = susp, sound = sound };

        public static readonly CarSpec[] All =
        {
            // Rally: AWD, soft, loves gravel
            C("kestrel", "rally", "Kestrel WRX-7", 2004, 1300, 11.5f, 215, 1.0f, 1.0f, 0.55f, 0.55f, 0.7f, 0.25f, 1.0f, "flat4"),
            C("moss", "rally", "Moss Hatch R4", 1999, 1150, 9.5f, 200, 1.0f, 0.98f, 0.5f, 0.6f, 0.75f, 0.15f, 1.0f, "inline4"),
            C("taiga", "rally", "Taiga Group-S", 1986, 1100, 13.0f, 220, 0.95f, 0.95f, 0.65f, 0.75f, 0.55f, 0.2f, 0.95f, "turbo5"),
            // Hypercars: huge power, low, stiff, aero
            C("vesper", "super", "Vesper Tauro V12", 2025, 1550, 22.0f, 345, 1.15f, 0.55f, 0.6f, 0.5f, 0.75f, 1.0f, 0.35f, "v12"),
            C("rosso", "super", "Rosso Ardente GTB", 2023, 1500, 19.5f, 330, 1.1f, 0.55f, 1.0f, 0.7f, 0.7f, 0.8f, 0.4f, "v8hi"),
            C("corvo", "super", "Corvo 765 Longtail", 2024, 1350, 20.5f, 335, 1.15f, 0.5f, 1.0f, 0.65f, 0.7f, 1.0f, 0.35f, "v8hi"),
            // Sports saloons: planted, quick, all-weather
            C("halden", "sedan", "Halden GT Fastback", 2022, 1800, 13.5f, 270, 1.05f, 0.75f, 0.7f, 0.55f, 0.8f, 0.35f, 0.6f, "v6"),
            C("volta", "sedan", "Volta S Dual", 2024, 2000, 17.0f, 260, 1.05f, 0.8f, 0.55f, 0.35f, 0.9f, 0.3f, 0.6f, "electric"),
            C("ardent", "sedan", "Ardent M Saloon", 2021, 1700, 14.5f, 285, 1.08f, 0.72f, 0.85f, 0.7f, 0.7f, 0.4f, 0.55f, "inline6"),
            // Vintage: British GT and big muscle sharing the bay
            C("brackley", "vintage", "Brackley B-GT", 1967, 1000, 6.0f, 170, 0.85f, 0.8f, 1.0f, 0.6f, 0.6f, 0.0f, 0.8f, "inline4old"),
            C("thunder", "vintage", "Thunderhead 427", 1969, 1650, 13.0f, 240, 0.82f, 0.75f, 1.0f, 0.9f, 0.5f, 0.0f, 0.85f, "v8muscle"),
            C("comet", "vintage", "Comet Fastback 390", 1968, 1500, 11.0f, 225, 0.84f, 0.78f, 1.0f, 0.85f, 0.55f, 0.0f, 0.85f, "v8muscle"),
        };

        public static CarSpec ById(string id) { foreach (var c in All) if (c.id == id) return c; return All[0]; }
        public static List<CarSpec> InBay(string bay) { var l = new List<CarSpec>(); foreach (var c in All) if (c.bay == bay) l.Add(c); return l; }
    }

    /// <summary>The input the car reads each frame (steer +1 = right, as Will wants it everywhere).</summary>
    public struct CarControls
    {
        public float steer, throttle, brake;
        public bool handbrake, analog;
    }

    /// <summary>
    /// Arcade-loose handling, ported number for number from physics.js: a rigid body on four raycast spring
    /// wheels, a slip-angle tyre model that lets the rear step out and come back easily, and Forza-style
    /// assists (yaw stability, drift help, air levelling). No Unity physics: it reads the Braes' ground
    /// directly, like the web. The one change: steering signs, because Unity is left-handed. A positive
    /// steer angle points the front wheels toward +x, which in Unity is to the driver's right, so D and stick
    /// right turn right (the web negates it for three.js's right-handed frame).
    /// </summary>
    public class CarBody
    {
        const float G = 11.0f;
        const int SUB = 4;

        public class Wheel
        {
            public float x, z, rest; public bool front; public int side;
            public float comp, prevComp, spinAng, spinVel, slip, load;
            public bool contact;
            public Surface surface = Surface.Grass;
        }

        public readonly CarSpec spec;
        readonly CarWorld world;
        public readonly float m, length, width, wheelbase, travel, k, c, vmax, Fmax, cd;
        public readonly Vector3 half, Iinv, com;
        public readonly Wheel[] wheels;
        public Vector3 pos, vel, w;
        public Quaternion q = Quaternion.identity;
        public float steer, shiftT, rpm = 900, air, inWater, drift, speed, slip, upsideT, lastHit, landed, thr;
        public int gear = 1, grounded, hits;
        public bool reverse, burn;
        readonly List<int> cols = new List<int>();

        public CarBody(CarSpec spec, CarLook look, CarWorld world)
        {
            this.spec = spec; this.world = world;
            m = spec.mass;
            length = look.length; width = look.width; wheelbase = look.wheelbase;
            float L = length, W = width, Hh = 1.0f;
            half = new Vector3(W / 2, 0.45f, L / 2);
            Iinv = new Vector3(12 / (m * (Hh * Hh + L * L)) * 0.9f, 12 / (m * (W * W + L * L)) * 1.15f, 12 / (m * (W * W + Hh * Hh)) * 0.6f);
            com = new Vector3(0, 0.5f, 0.05f);
            travel = 0.18f + 0.14f * spec.susp;
            k = m * G / 4 / (0.42f * travel);
            c = 2 * Mathf.Sqrt(k * m / 4) * (0.55f + 0.2f * (1 - spec.susp));
            float track = look.Track;
            wheels = new Wheel[4];
            int n = 0;
            foreach (var az in new[] { -look.wheelbase / 2, look.wheelbase / 2 })
                foreach (var sx in new[] { -1, 1 })
                    wheels[n++] = new Wheel { x = sx * track, z = az, rest = look.wheelR, front = az > 0, side = sx };
            vmax = spec.top / 3.6f;
            Fmax = spec.power * 1000;
            cd = Fmax * 0.36f / (vmax * vmax);
        }

        public void Place(float x, float y, float z, float heading)
        {
            pos = new Vector3(x, y + 0.9f, z);
            vel = Vector3.zero; w = Vector3.zero;
            q = Quaternion.AngleAxis(heading * Mathf.Rad2Deg, Vector3.up);
            inWater = 0; upsideT = 0;
            foreach (var wh in wheels) { wh.comp = wh.prevComp = 0; wh.spinVel = 0; }
        }

        public Vector3 Forward => q * Vector3.forward;
        public Vector3 Up => q * Vector3.up;
        /// <summary>Heading in radians: 0 = +z, growing toward +x.</summary>
        public float Heading { get { var f = Forward; return Mathf.Atan2(f.x, f.z); } }

        void ApplyImpulse(Vector3 point, Vector3 J)
        {
            vel += J / m;
            AddAngular(Vector3.Cross(point - pos, J), 1);
        }

        void AddAngular(Vector3 T, float dt)
        {
            var l = Quaternion.Inverse(q) * T;
            l.x *= Iinv.x * dt; l.y *= Iinv.y * dt; l.z *= Iinv.z * dt;
            w += q * l;
        }

        public void Step(float dtFrame, CarControls input, bool frozen, float winter)
        {
            float dt = dtFrame / SUB;
            for (int s = 0; s < SUB; s++) Substep(dt, input, frozen, winter);
            foreach (var wh in wheels) wh.spinAng += wh.spinVel * dtFrame;
        }

        void Substep(float dt, CarControls inp, bool frozen, float winter)
        {
            var sp = spec;
            Vector3 up = q * Vector3.up;
            Vector3 fwB = q * Vector3.forward;
            float vF = Vector3.Dot(vel, fwB);
            speed = vel.magnitude;

            // steering: speed-sensitive lock, smoothed (+steer = right in Unity)
            float maxSteer = 0.62f / (1 + speed / 14) + 0.06f;
            float target = inp.steer * maxSteer;
            steer += (target - steer) * Mathf.Min(1, dt * (inp.analog ? 14 : 7));

            // gears (for sound and a little shift kick)
            float sNorm = Mathf.Abs(vF) / vmax;
            float[] gears = { 0, 0.16f, 0.3f, 0.45f, 0.6f, 0.78f, 1.02f };
            int g = 1; while (g < 6 && sNorm > gears[g] * 0.96f) g++;
            if (g != gear) { if (g > gear) shiftT = 0.12f; gear = g; }
            shiftT = Mathf.Max(0, shiftT - dt);
            float gl = gears[g - 1], gh = gears[g];
            float tr = Mathf.Min(1.08f, (sNorm - gl) / (gh - gl));
            float rpmTarget = 900 + Mathf.Max(0, tr) * 6400 * (0.7f + 0.3f * (g > 1 ? 1 : tr)) + (grounded < 2 || burn ? inp.throttle * 1400 : 0);
            rpm += (rpmTarget - rpm) * Mathf.Min(1, dt * 12);

            // reverse: hold brake when nearly stopped to back up
            if (inp.brake > 0.3f && vF < 0.8f && inp.throttle < 0.1f) reverse = true;
            if (inp.throttle > 0.1f && vF > -0.8f) reverse = false;
            float throttle = reverse ? inp.brake : inp.throttle;
            float brake = reverse ? inp.throttle : inp.brake;
            if (reverse && vF < -8) throttle = 0;

            float engineF = Fmax * (1 - 0.6f * Mathf.Min(1, sNorm)) * (shiftT > 0 ? 0.55f : 1) * (reverse ? -0.5f : 1);
            float downforce = sp.downforce * 0.9f * speed * speed;

            grounded = 0; slip = 0; burn = false;
            bool anyWater = false;
            Vector3 F = new Vector3(0, -G * m, 0);
            Vector3 T = Vector3.zero;

            for (int i = 0; i < 4; i++)
            {
                var wh = wheels[i];
                var local = new Vector3(wh.x, wh.rest + travel - com.y, wh.z - com.z);
                Vector3 A = q * local + pos;
                var gr = world.At(A.x, A.z, frozen);
                wh.surface = gr.surface;
                if (gr.water > gr.y && A.y < gr.water + 0.2) anyWater = true;
                float upY = Mathf.Max(0.35f, up.y);
                float dist = (float)((A.y - gr.y) / upY) - wh.rest;
                wh.prevComp = wh.comp;
                wh.comp = travel - dist;
                if (wh.comp <= 0) { wh.contact = false; wh.comp = 0; wh.spinVel *= 0.995f; continue; }
                if (wh.comp > travel * 1.6f) wh.comp = travel * 1.6f;
                wh.contact = true; grounded++;
                Vector3 n = world.NormalAt(A.x, A.z, frozen);
                float compVel = (wh.comp - wh.prevComp) / dt;
                float Fz = k * wh.comp + c * compVel + downforce / 4;
                if (wh.comp > travel) Fz += k * 6 * (wh.comp - travel);   // bump stop
                Fz = Mathf.Max(0, Fz);
                wh.load = Fz;
                Vector3 P = A + up * -(dist + wh.rest);
                Vector3 r = P - pos;
                Vector3 vP = Vector3.Cross(w, r) + vel;
                float st = wh.front ? steer : 0;
                Vector3 fw = q * new Vector3(Mathf.Sin(st), 0, Mathf.Cos(st));
                fw = (fw - n * Vector3.Dot(fw, n)).normalized;
                Vector3 sd = Vector3.Cross(n, fw).normalized;
                float vl = Vector3.Dot(vP, fw), vs = Vector3.Dot(vP, sd);

                // grip
                float mu = 1.25f * Grip(gr.surface);
                bool onDirt = gr.surface == Surface.Gravel || gr.surface == Surface.Grass || gr.surface == Surface.Verge;
                mu *= onDirt ? sp.dirtGrip : sp.grip;
                if (gr.surface == Surface.Tarmac) mu *= 1 - winter * 0.22f; else if (onDirt) mu *= 1 - winter * 0.12f;
                bool rear = !wh.front;
                bool hb = inp.handbrake && rear;
                if (hb) mu *= 0.5f;

                // longitudinal
                float driveShare = rear ? sp.drive : 1 - sp.drive;
                float Fx = throttle * engineF * driveShare / 2;
                if (brake > 0) Fx -= JsSign(vl) * Mathf.Min(1, Mathf.Abs(vl) * 2) * brake * Fz * 1.1f;
                if (hb) Fx -= JsSign(vl) * Mathf.Min(1, Mathf.Abs(vl)) * Fz * 0.8f;
                Fx -= vl * 12;   // rolling resistance

                // lateral: slip-angle curve with a soft fall-off past the peak (the slide)
                float alpha = Mathf.Atan2(vs, Mathf.Abs(vl) + 2.5f);
                const float peak = 0.14f;
                float a = Mathf.Abs(alpha) / peak;
                float drop = rear ? 0.18f + sp.slide * 0.22f : 0.12f;
                float shape = a < 1 ? Mathf.Sin(a * Mathf.PI / 2) : Mathf.Max(0.62f, 1 - (a - 1) * drop);
                float Fy = -JsSign(alpha) * shape * mu * Fz;
                // friction circle: wheelspin and lock eat lateral grip
                float maxF = mu * Fz;
                float want = Mathf.Sqrt(Fx * Fx + Fy * Fy);
                if (want > maxF)
                {
                    float kk = maxF / want;
                    float lk = rear && throttle > 0.5f ? Mathf.Min(1, kk * 1.25f) : kk;   // power oversteer
                    Fx *= lk; Fy *= kk;
                    if (rear && throttle > 0.6f && Mathf.Abs(vl) < 12) burn = true;
                }
                // low-speed hold so the car doesn't creep sideways on slopes
                if (Mathf.Abs(vl) < 1.5f && Mathf.Abs(vs) < 1.5f) Fy = Mathf.Clamp(-vs * m * 0.25f / dt * 0.02f, -maxF, maxF);

                Vector3 Fw = fw * Fx + sd * Fy + up * Fz;
                F += Fw;
                T += Vector3.Cross(r, Fw);

                wh.slip = Mathf.Max(Mathf.Abs(alpha) > peak * 1.4f ? Mathf.Min(1, (Mathf.Abs(alpha) - peak) * 2.5f) : 0, hb ? Mathf.Min(1, Mathf.Abs(vl) / 10) : 0, burn && rear ? 0.8f : 0);
                slip = Mathf.Max(slip, wh.slip * (Mathf.Abs(vl) + Mathf.Abs(vs) > 3 ? 1 : 0));
                wh.spinVel = hb ? 0 : vl / wh.rest + (burn && rear ? 25 : 0);
            }

            // aero drag
            F += vel * (-cd * speed);
            // water
            if (anyWater || pos.y < world.At(pos.x, pos.z, frozen).water + 0.2)
            {
                inWater += dt;
                F += vel * (-m * 2.2f);
                F.y += m * G * 0.7f;
            }

            // --- assists ---
            float wy = Vector3.Dot(w, up);
            float sideV = Vector3.Dot(vel, q * Vector3.right);
            float fwdV = Vector3.Dot(vel, fwB);
            drift = Mathf.Atan2(-sideV, Mathf.Abs(fwdV) + 0.01f) * (speed > 4 ? 1 : 0);
            if (grounded >= 2)
            {
                // yaw stability: pull yaw rate toward what the steering asks for
                float wantYaw = fwdV * Mathf.Tan(steer) / wheelbase;
                float err = wantYaw - wy;
                bool sliding = Mathf.Abs(drift) > 0.25f;
                float gain = sp.assist * (sliding ? 0.9f : 2.2f) * m * 1.2f;
                T += up * (err * gain);
                // drift help: past ~40 degrees, ease it back
                if (Mathf.Abs(drift) > 0.7f && speed > 8) T += up * (-wy * m * 3 * sp.assist * (Mathf.Abs(drift) - 0.7f));
                // roll and pitch damping (planted, arcade)
                Vector3 wr = w - up * wy;
                T += wr * (-m * 2.2f);
            }
            else
            {
                // in the air: gently level the car so landings work
                air += dt;
                T += Vector3.Cross(up, Vector3.up) * (m * 4.5f);
                T += w * (-m * 0.9f);
                // a little air steer (+steer yaws right)
                T += Vector3.up * (inp.steer * m * 0.8f);
            }
            if (grounded > 0 && air > 0) { landed = air; air = 0; }

            // integrate
            vel += F * (dt / m);
            AddAngular(T, dt);
            pos += vel * dt;
            var wq = new Quaternion(w.x * dt * 0.5f, w.y * dt * 0.5f, w.z * dt * 0.5f, 0) * q;
            q.x += wq.x; q.y += wq.y; q.z += wq.z; q.w += wq.w;
            q = Norm(q);

            BodyContacts(frozen);
            ObstacleContacts();

            if (up.y < 0.2f && speed < 3) upsideT += dt; else upsideT = 0;
        }

        static Quaternion Norm(Quaternion a)
        {
            float l = Mathf.Sqrt(a.x * a.x + a.y * a.y + a.z * a.z + a.w * a.w);
            if (l < 1e-6f) return Quaternion.identity;
            return new Quaternion(a.x / l, a.y / l, a.z / l, a.w / l);
        }

        /// <summary>Math.sign: 0 for 0 (Mathf.Sign gives 1).</summary>
        static float JsSign(float v) => v > 0 ? 1 : v < 0 ? -1 : 0;

        public static float Grip(Surface s)
        {
            switch (s)
            {
                case Surface.Tarmac: return 1.0f;
                case Surface.Verge: return 0.82f;
                case Surface.Grass: return 0.66f;
                case Surface.Gravel: return 0.8f;
                case Surface.Ice: return 0.3f;
            }
            return 0.7f;
        }

        void BodyContacts(bool frozen)
        {
            float hx = half.x * 0.85f, hz = half.z * 0.82f;
            foreach (var sx in new[] { -1, 1 })
                foreach (var sz in new[] { -1, 1 })
                    foreach (var yy in new[] { -0.08f, 0.75f })
                    {
                        Vector3 p = q * new Vector3(sx * hx, yy, sz * hz) + pos;
                        float gy = (float)world.At(p.x, p.z, frozen).y;
                        float pen = gy - p.y;
                        if (pen <= 0) continue;
                        Vector3 n = world.NormalAt(p.x, p.z, frozen);
                        pos += n * (pen * 0.6f);
                        Vector3 r = p - pos;
                        Vector3 vP = Vector3.Cross(w, r) + vel;
                        float vn = Vector3.Dot(vP, n);
                        if (vn < 0)
                        {
                            Vector3 J = n * (-vn * m * 0.25f * 1.2f);
                            Vector3 vt = vP - n * vn;
                            J += vt * (-m * 0.25f * 0.06f);
                            ApplyImpulse(p, J);
                        }
                    }
        }

        void ObstacleContacts()
        {
            Vector3 fw = Forward; fw.y = 0; fw = fw.normalized;
            float rad = half.x * 1.0f;
            float[] offs = { -half.z + rad, 0, half.z - rad };
            world.CollidersNear(pos.x, pos.z, cols);
            foreach (var o in offs)
            {
                float cx = pos.x + fw.x * o, cz = pos.z + fw.z * o;
                foreach (var id in cols)
                {
                    var cc = world.Colliders[id];
                    float dx = cx - cc.x, dz = cz - cc.z, d = Mathf.Sqrt(dx * dx + dz * dz), R = rad + cc.r;
                    if (d >= R || d < 1e-4f) continue;
                    var n = new Vector3(dx / d, 0, dz / d);
                    float pen = R - d;
                    pos += n * pen;
                    var P = new Vector3(cc.x + n.x * cc.r, pos.y, cc.z + n.z * cc.r);
                    Vector3 r = P - pos;
                    Vector3 vP = Vector3.Cross(w, r) + vel;
                    float vn = Vector3.Dot(vP, n);
                    if (vn < 0)
                    {
                        Vector3 J = n * (-vn * m * 1.25f * 0.6f);
                        Vector3 vt = vP - n * vn; vt.y = 0;
                        J += vt * (-m * 0.12f);
                        ApplyImpulse(P, J);
                        if (-vn > 3) { hits++; lastHit = -vn; }
                    }
                }
            }
        }
    }
}
