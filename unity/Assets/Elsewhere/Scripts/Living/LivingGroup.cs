using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Elsewhere.Living
{
    /// <summary>
    /// One flock, shoal, pack or herd in a world: finds it a home near the player (or has it travel with them),
    /// moves it with Swarm, and draws it in one call. It fades out by shrinking when left behind, then turns up again ahead.
    /// </summary>
    public class LivingGroup : IDisposable
    {
        [StructLayout(LayoutKind.Sequential)] struct Body { public Vector4 at; public Quaternion turn; public Vector4 move; }

        public readonly LivingData.Creature C;
        readonly LivingWorlds W;
        readonly LivingPlace place;
        readonly Swarm swarm;
        readonly Mesh mesh; readonly Material mat; readonly GraphicsBuffer buffer; readonly MaterialPropertyBlock props = new MaterialPropertyBlock();
        readonly Body[] bodies;
        readonly Vector3[] facing; readonly float[] lean, phase;
        readonly Dictionary<long, float> ground = new Dictionary<long, float>();
        bool placed; float fade, soundAt; double level; Vector3 last; object lastBall;
        uint seed;
        /// <summary>How far the nearest one is from the player, and where it is (only when any are out).</summary>
        public float Nearest { get; private set; } = float.MaxValue; public Vector3 NearestAt { get; private set; }
        public bool Out => placed && fade > .5f;

        public LivingGroup(LivingWorlds world, LivingData.Creature c, Shader shader)
        {
            W = world; C = c; place = world.Place.Copy();
            seed = (uint)UnityEngine.Random.Range(1, int.MaxValue);
            swarm = new Swarm(c.Rule, c.Count, seed, 0, 0, 0, c.Range, c.Low, c.High, (x, z) => 0);
            swarm.ground = Under;
            mesh = LivingMesh.Make(c.Name, c.Parts);
            mat = new Material(shader) { name = c.Name };
            bodies = new Body[c.Count]; facing = new Vector3[c.Count]; lean = new float[c.Count]; phase = new float[c.Count];
            for (int i = 0; i < c.Count; i++) phase[i] = (float)swarm.own[i] * 40f;
            buffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, c.Count, Marshal.SizeOf<Body>());
            props.SetBuffer("_Creatures", buffer);
            soundAt = Time.time + UnityEngine.Random.Range(4f, 12f);
        }

        public void Dispose() { buffer.Dispose(); UnityEngine.Object.Destroy(mesh); UnityEngine.Object.Destroy(mat); }

        /// <summary>The world's ground, remembered on a grid because some worlds work it out from noise each time.</summary>
        float Ground(float x, float z)
        {
            if (W.GroundMoves) return W.Ground(place, x, z);
            const float cell = 2f;
            float gx = Mathf.Floor(x / cell), gz = Mathf.Floor(z / cell), fx = x / cell - gx, fz = z / cell - gz;
            float At(float i, float k)
            {
                long key = ((long)i << 32) ^ (uint)(int)k;
                if (ground.TryGetValue(key, out var h)) return h;
                if (ground.Count > 30000) ground.Clear();
                return ground[key] = W.Ground(place, i * cell, k * cell);
            }
            return Mathf.Lerp(Mathf.Lerp(At(gx, gz), At(gx + 1f, gz), fx), Mathf.Lerp(At(gx, gz + 1f), At(gx + 1f, gz + 1f), fx), fz);
        }

        double Under(double x, double z)
        {
            double g = Ground((float)x, (float)z);
            return C.Sky ? Math.Max(level, g + 4 - C.Low) : g;   // a sky group keeps to its height, but never flies into a hill
        }

        public void Tick(float dt, Vector3 focus, Vector3 velocity)
        {
            // A leap to another planet: start again there.
            object ball = W.Ball?.Invoke();
            if (!Equals(ball, lastBall)) { lastBall = ball; placed = false; fade = 0f; }

            bool can = place.ToLocal(focus, out var me);
            if (!placed && place.Round) { place.CentreOn(focus); ground.Clear(); can = place.ToLocal(focus, out me); }
            bool wanted = W.Lives(C.Id, focus), stay = wanted && can;

            if (C.Escort) Escort(me, focus, ref stay);
            else if (placed && stay)
            {
                float dx = me.x - (float)swarm.home[0], dz = me.z - (float)swarm.home[2];
                if (dx * dx + dz * dz > C.Leave * C.Leave || (C.Sky && Mathf.Abs(me.y - (float)level) > C.Leave)) stay = false;
            }
            if (!placed && wanted && can) FindHome(me, velocity);
            fade = Mathf.MoveTowards(fade, placed && stay ? 1f : 0f, dt * 1.2f);
            if (placed && !stay && fade <= 0f) placed = false;
            if (!placed) { Nearest = float.MaxValue; return; }

            swarm.threats.Clear();
            swarm.hunting = false;
            float pace = velocity.magnitude;
            if (can)
            {
                // A pack comes for a look when the player dawdles and gives way when they charge.
                bool stalks = C.Rule.flat && !C.Escort && C.Rule.fear < 10;
                float ex = me.x - (float)swarm.home[0], ez = me.z - (float)swarm.home[2];
                if (stalks && pace < 5f && ex * ex + ez * ez < (C.Range + 30f) * (C.Range + 30f)) { swarm.hunting = true; swarm.quarryX = me.x; swarm.quarryZ = me.z; swarm.quarryRing = 13; }
                else swarm.threats.Add(new Swarm.Threat { x = me.x, y = me.y, z = me.z, reach = stalks ? 4 : C.Escort ? .6 : 1 });
            }
            swarm.Step(dt);
            Vector3 lead = C.Escort && can ? velocity : Vector3.zero;
            Pose(dt, focus, lead);
        }

        void Escort(Vector3 me, Vector3 focus, ref bool stay)
        {
            if (!placed) return;
            if (place.Round && (!stay || new Vector2(me.x, me.z).sqrMagnitude > Mathf.Pow(place.Radius() * .4f, 2f)))
            {
                Remap(focus);
                stay = place.ToLocal(focus, out me) && W.Lives(C.Id, focus);
            }
            if (!stay) return;
            Vector3 d = me - last; last = me;
            swarm.Carry(d.x, C.Sky ? d.y : 0f, d.z);
            if (C.Sky) level = me.y;
        }

        /// <summary>Move the map under the player without moving anyone in the world.</summary>
        void Remap(Vector3 focus)
        {
            var old = place.Copy();
            place.CentreOn(focus); ground.Clear();
            var turn = Quaternion.Inverse(place.Turn) * old.Turn;
            for (int i = 0; i < C.Count; i++)
            {
                place.ToLocal(old.ToWorld(At(swarm.pos, i)), out var p);
                var v = turn * At(swarm.vel, i);
                swarm.pos[i * 3] = p.x; swarm.pos[i * 3 + 1] = p.y; swarm.pos[i * 3 + 2] = p.z;
                swarm.vel[i * 3] = v.x; swarm.vel[i * 3 + 1] = v.y; swarm.vel[i * 3 + 2] = v.z;
            }
            place.ToLocal(old.ToWorld(new Vector3((float)swarm.home[0], 0f, (float)swarm.home[2])), out var h);
            swarm.home[0] = h.x; swarm.home[2] = h.z;
            place.ToLocal(focus, out last);
        }

        void FindHome(Vector3 me, Vector3 velocity)
        {
            float ahead = Mathf.Atan2(velocity.x, velocity.z), spread = velocity.magnitude > 2f && !place.Round ? 1.1f : Mathf.PI;
            for (int t = 0; t < 4; t++)
            {
                float a = ahead + UnityEngine.Random.Range(-spread, spread);
                float r = C.Escort ? C.Range * .5f : Mathf.Min(C.Leave * .8f, C.Range * .7f + C.Near * UnityEngine.Random.Range(.4f, 1.1f) + velocity.magnitude * 2f);   // further off at speed, so there is time to see them
                float x = me.x + Mathf.Sin(a) * r, z = me.z + Mathf.Cos(a) * r;
                if (!C.Escort && W.Suits != null && !W.Suits(C.Id, x, z)) continue;
                level = C.Sky ? me.y : 0;
                swarm.Settle(x, level, z, seed += 7919u);
                for (int i = 0; i < C.Count; i++) facing[i] = Vector3.zero;
                last = me; placed = true; fade = 0f;
                return;
            }
        }

        static Vector3 At(double[] a, int i) => new Vector3((float)a[i * 3], (float)a[i * 3 + 1], (float)a[i * 3 + 2]);

        void Pose(float dt, Vector3 focus, Vector3 lead)
        {
            float best = float.MaxValue, turnK = 1f - Mathf.Exp(-dt * 7f);
            var R = C.Rule;
            for (int i = 0; i < C.Count; i++)
            {
                Vector3 p = At(swarm.pos, i), v = At(swarm.vel, i), w = place.ToWorld(p), up = place.Up(w), go = place.Way(p, v) * (place.Round ? 10f : 1f) + lead;
                float own = (float)swarm.own[i], alarm = (float)swarm.alarm[i], speed = go.magnitude, swing = C.Swing, rate = C.Beat;
                if (R.flat && C.Gait != "leap")
                {
                    // Lie along the slope: look at where the ground is a stride ahead.
                    float s = Mathf.Max(.01f, new Vector2(v.x, v.z).magnitude);
                    float rise = Ground(p.x + v.x / s, p.z + v.z / s) - Ground(p.x, p.z);
                    go = Vector3.ProjectOnPlane(go, up).normalized + up * Mathf.Clamp(rise, -.9f, .9f);
                    rate *= Mathf.Clamp(speed / ((float)R.fast * .55f), .25f, 1.7f);
                    swing *= Mathf.Clamp01((speed - .15f) / 2.5f);
                }
                else if (C.Gait == "leap")
                {
                    float ph = Time.time * rate * Mathf.PI * .8f + own * 6.28f;
                    w += up * (Mathf.Sin(ph) * 1.5f - .75f) * C.Scale;
                    go = Vector3.ProjectOnPlane(go, up).normalized + up * Mathf.Cos(ph) * .75f;
                }
                else if (C.Gait == "fly")
                {
                    // Beat hard to climb or flee, glide when coming down.
                    float work = Mathf.Clamp01(.55f + v.y / (float)R.slow * 1.6f + alarm);
                    swing *= .25f + .75f * work; rate *= .75f + .35f * work + .3f * alarm;
                }
                phase[i] = Mathf.Repeat(phase[i] + dt * rate * Mathf.PI * 2f, Mathf.PI * 2000f);

                Vector3 want = go.sqrMagnitude > 1e-6f ? go.normalized : facing[i];
                if (facing[i] == Vector3.zero) facing[i] = want == Vector3.zero ? Vector3.ProjectOnPlane(Vector3.forward, up).normalized : want;
                Vector3 was = facing[i], now = Vector3.Slerp(was, want, turnK).normalized;
                facing[i] = now;
                float veer = dt > 0f ? Vector3.Dot(Vector3.Cross(was, now), up) / dt : 0f;
                lean[i] = Mathf.Lerp(lean[i], R.flat ? 0f : Mathf.Clamp(-veer * 32f, -55f, 55f), turnK);
                var turn = C.Gait == "drift"
                    ? Quaternion.FromToRotation(Vector3.up, (up * 2.5f + now).normalized)
                    : Quaternion.LookRotation(now, up) * Quaternion.Euler(0f, 0f, lean[i]);
                float size = C.Scale * fade * (.88f + .24f * own);
                bodies[i] = new Body { at = new Vector4(w.x, w.y, w.z, size), turn = turn, move = new Vector4(phase[i], swing, alarm, own) };
                float d = (w - focus).sqrMagnitude;
                if (d < best) { best = d; NearestAt = w; }
            }
            Nearest = Mathf.Sqrt(best);
            if (C.Sound != "" && Out && Nearest < C.Near * 1.5f && Time.time > soundAt)
            {
                soundAt = Time.time + UnityEngine.Random.Range(7f, 18f);
                Sfx.Play(C.Sound, NearestAt, .45f);
            }
        }

        public void Draw()
        {
            if (!placed || fade <= 0f) return;
            buffer.SetData(bodies);
            var rp = new RenderParams(mat)
            {
                worldBounds = new Bounds(NearestAt, Vector3.one * (C.Range * 6f + C.Near)), matProps = props, receiveShadows = true,
                shadowCastingMode = C.Shadows ? ShadowCastingMode.On : ShadowCastingMode.Off,
            };
            Graphics.RenderMeshPrimitives(rp, mesh, 0, C.Count);
        }
    }
}
