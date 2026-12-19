using System;
using System.Collections.Generic;
using static Elsewhere.Fray.FrayRng;

namespace Elsewhere.Fray
{
    public enum Kind { Foot = 0, Archer = 1, Pike = 2, Rider = 3, Horsebow = 4 }
    public enum St : byte { Free = 0, Alive = 1, Dead = 2, Fly = 3 }

    public class Regiment
    {
        public int id, side, kind, n0, alive, cols;
        public RegSpec spec;
        public List<int> members;
        public float ax, az, face, cx, cz, tx = float.NaN, tz = float.NaN;
        public string mode;
        public float morale, deaths, heartenT, volleyT, thinkT, circleA, chargeT, wheelT, wallT, engageR = 5, tDist;
        public float circleR, circleCx, circleCz, fleeX, fleeZ;
        public Regiment target;
        public bool onWall, siege, heavy, fire, inner, gone;
        public int innerCount;
        internal float sx, sz; internal int sn;
    }

    public struct BattleEvent { public string type; public int side; public Regiment reg; public int n; public float x, z; public bool fire; }

    /// <summary>
    /// The battle (preview/fray-ride/army.js): two hosts of regiments, thousands of soldiers in
    /// structure-of-arrays, a spatial grid, morale, formations, charges, circling horse archers,
    /// ladders and wall fighting, arrow volleys, reserves and routs, and the warlock's hand in it
    /// (spells, trampling, hearten). Draws nothing itself: FrayCrowd reads the arrays.
    /// </summary>
    public class FrayArmy
    {
        public static readonly string[] KindNames = { "foot", "archer", "pike", "rider", "horsebow" };
        static int KindOf(string role) => Array.IndexOf(KindNames, role);
        const byte Z_GROUND = 0, Z_OUTER = 1, Z_WALL = 2, Z_CLIMB = 3;
        static readonly float[] HP = { 3, 2, 3, 5, 4 };
        static readonly float[] REACH = { 1.35f, 1.2f, 3.0f, 2.2f, 1.6f };
        static readonly float[,] SPACING = { { 1.15f, 1.3f }, { 1.4f, 1.5f }, { 1.0f, 1.15f }, { 2.4f, 3.4f }, { 3.4f, 3.8f } };
        static readonly float[] MARCH = { 1.7f, 1.8f, 1.5f, 4.5f, 7.5f };
        static readonly float[] RUN = { 3.4f, 3.2f, 2.6f, 11.5f, 9.5f };
        const float G = 9.8f;

        public readonly FrayField f;
        public readonly int max;
        public readonly float[] px, pz, py, oy, vx, vz, vy, face, hp, t, phase, atk, deadT, cool, stun, speed, fall, fallDir, flyRot;
        public readonly sbyte[] side, kind; public readonly short[] reg; public readonly St[] state;
        public readonly byte[] zone, torch; public readonly int[] tgt; public readonly short[] slot; public readonly sbyte[] ladder;
        // arrows
        public const int AMAX = 2600;
        public readonly float[] ax = new float[AMAX], ay = new float[AMAX], az = new float[AMAX], avx = new float[AMAX], avy = new float[AMAX], avz = new float[AMAX], aLife = new float[AMAX], aDelay = new float[AMAX];
        public readonly byte[] aState = new byte[AMAX], aFire = new byte[AMAX], aAtPlayer = new byte[AMAX]; public readonly sbyte[] aSide = new sbyte[AMAX];
        int aNext;
        // grid
        readonly float cell = 4; readonly int gw; readonly float half;
        readonly int[] head, next;
        readonly Func<double> rand;
        int frame; float time;
        public struct Player { public float x, z, speed, vx, vz; public bool active; }
        public Player player;
        public readonly float[] eye = new float[2];
        public List<Regiment> regs = new List<Regiment>();
        List<RegSpec>[] reserveQ;
        readonly float[] lastReinforce = new float[2];
        int[] initialActive = new int[2];
        public int over = -1; float overT;
        class Ladder { public float x; public int n; }
        List<Ladder> ladders = new List<Ladder>();
        public readonly Func<float, float, float> groundY;
        public Action<BattleEvent> onEvent;
        float[] sg; int sgN;

        public FrayArmy(FrayField field, int max, Func<float, float, float> groundY, Action<BattleEvent> onEvent)
        {
            f = field; this.max = max; this.groundY = groundY; this.onEvent = onEvent;
            float[] F() => new float[max];
            px = F(); pz = F(); py = F(); oy = F(); vx = F(); vz = F(); vy = F(); face = F(); hp = F(); t = F(); phase = F(); atk = F(); deadT = F(); cool = F(); stun = F(); speed = F(); fall = F(); fallDir = F(); flyRot = F();
            side = new sbyte[max]; kind = new sbyte[max]; reg = new short[max]; state = new St[max];
            zone = new byte[max]; torch = new byte[max]; tgt = new int[max]; slot = new short[max]; ladder = new sbyte[max];
            for (int i = 0; i < max; i++) { tgt[i] = -1; ladder[i] = -1; }
            gw = (int)Math.Ceiling(field.size / cell); half = field.size / 2;
            head = new int[gw * gw]; next = new int[max];
            rand = FrayRng.Make(field.id.Length * 1013 + 7);
            BuildSpeedGrid();
            Setup();
        }

        float Rnd() => (float)rand();
        static float Hypot(float a, float b) => MathF.Sqrt(a * a + b * b);
        void Event(string type, int s = 0, Regiment r = null, int n = 0, float x = 0, float z = 0, bool fire = false)
            => onEvent?.Invoke(new BattleEvent { type = type, side = s, reg = r, n = n, x = x, z = z, fire = fire });

        // Ground speed factor (mud, water) sampled once on a coarse grid.
        void BuildSpeedGrid()
        {
            int n = 128; sgN = n; sg = new float[n * n];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float x = (i + 0.5f) / n * f.size - half, z = (j + 0.5f) / n * f.size - half;
                    float h = f.height(x, z); var g = f.ground(x, z, h, 0);
                    float s = 1 - g.mud * 0.45f;
                    if (f.hasWater && h < f.water) s *= MathF.Max(0.35f, 1 - (f.water - h) * 0.5f);
                    sg[j * n + i] = s;
                }
        }
        float SpeedAt(float x, float z)
        {
            int n = sgN, i = Math.Min(n - 1, Math.Max(0, (int)((x + half) / f.size * n))), j = Math.Min(n - 1, Math.Max(0, (int)((z + half) / f.size * n)));
            return sg[j * n + i];
        }

        public void Setup()
        {
            Array.Clear(state, 0, max); Array.Clear(aState, 0, AMAX);
            for (int i = 0; i < max; i++) tgt[i] = -1;
            regs = new List<Regiment>(); reserveQ = new[] { new List<RegSpec>(), new List<RegSpec>() };
            lastReinforce[0] = lastReinforce[1] = 0; over = -1; overT = 0;
            ladders = new List<Ladder>();
            if (f.wall != null) foreach (var x in f.wall.ladders) ladders.Add(new Ladder { x = x });
            for (int s = 0; s < f.hosts.Length; s++)
            {
                foreach (var spec in f.hosts[s].regiments) SpawnRegiment(s, spec, true);
                reserveQ[s] = new List<RegSpec>(f.hosts[s].reserves);
            }
            for (int s = 0; s < 2; s++) { int a = 0; foreach (var r in regs) if (r.side == s) a += r.n0; initialActive[s] = a; }
        }

        List<int> FreeSlots(int n)
        {
            var o = new List<int>();
            for (int i = 0; i < max && o.Count < n; i++) if (state[i] == St.Free) o.Add(i);
            if (o.Count < n)
            {
                var dead = new List<int>();
                for (int i = 0; i < max; i++) if (state[i] == St.Dead) dead.Add(i);
                dead.Sort((a, b) => deadT[b].CompareTo(deadT[a]));
                foreach (var i in dead) { if (o.Count >= n) break; state[i] = St.Free; o.Add(i); }
            }
            return o;
        }

        Regiment SpawnRegiment(int s, RegSpec spec, bool initial)
        {
            int k = KindOf(spec.role);
            var idx = FreeSlots(spec.n);
            if (idx.Count == 0) return null;
            var r = new Regiment
            {
                id = regs.Count, side = s, kind = k, spec = spec, members = idx, n0 = idx.Count, alive = idx.Count,
                cols = spec.cols, ax = spec.x, az = spec.z, face = spec.face, cx = spec.x, cz = spec.z,
                mode = spec.hold ? "hold" : "advance", morale = 1, volleyT = 2 + Rnd() * 4,
                thinkT = Rnd() * 0.4f, circleA = MathF.Atan2(spec.x, spec.z),
                onWall = spec.onWall, siege = f.hosts[s].siege, heavy = spec.heavy, fire = spec.fire, inner = spec.inner,
            };
            regs.Add(r);
            float sx = SPACING[k, 0], sz = SPACING[k, 1];
            float cos = MathF.Cos(r.face), sin = MathF.Sin(r.face);
            for (int n = 0; n < idx.Count; n++)
            {
                int i = idx[n];
                int col = n % r.cols, row = n / r.cols;
                float lx = (col - (r.cols - 1) / 2f) * sx + (Rnd() - 0.5f) * 0.4f, lz = -row * sz + (Rnd() - 0.5f) * 0.4f;
                px[i] = r.ax + cos * lx + sin * lz; pz[i] = r.az - sin * lx + cos * lz;
                if (!initial) { px[i] -= sin * 6; pz[i] -= cos * 6; }
                vx[i] = vz[i] = vy[i] = oy[i] = 0;
                face[i] = r.face; hp[i] = HP[k] + (r.heavy ? 1 : 0); state[i] = St.Alive; side[i] = (sbyte)s; kind[i] = (sbyte)k; reg[i] = (short)r.id;
                phase[i] = Rnd() * 6.28f; atk[i] = 0; cool[i] = Rnd(); stun[i] = 0; deadT[i] = 0; tgt[i] = -1; slot[i] = (short)n; ladder[i] = -1;
                zone[i] = r.onWall ? Z_WALL : (f.wall != null ? (pz[i] > f.wall.z ? Z_OUTER : Z_GROUND) : Z_GROUND);
                torch[i] = (byte)(spec.torches > 0 && Rnd() < spec.torches ? 1 : 0);
                fall[i] = 0; flyRot[i] = 0;
            }
            return r;
        }

        // ---------------------------------------------------------------- grid
        void RebuildGrid()
        {
            for (int k = 0; k < head.Length; k++) head[k] = -1;
            for (int i = 0; i < max; i++)
            {
                if (state[i] != St.Alive) continue;
                int gx = Math.Min(gw - 1, Math.Max(0, (int)((px[i] + half) / cell))), gz = Math.Min(gw - 1, Math.Max(0, (int)((pz[i] + half) / cell)));
                int k = gz * gw + gx; next[i] = head[k]; head[k] = i;
            }
        }

        /// <summary>Calls fn(j, d2) for living soldiers within r of (x, z); stops when fn returns true.</summary>
        public void Near(float x, float z, float r, Func<int, float, bool> fn)
        {
            int x0 = Math.Max(0, (int)((x - r + half) / cell)), x1 = Math.Min(gw - 1, (int)((x + r + half) / cell));
            int z0 = Math.Max(0, (int)((z - r + half) / cell)), z1 = Math.Min(gw - 1, (int)((z + r + half) / cell));
            float r2 = r * r;
            for (int gz = z0; gz <= z1; gz++)
                for (int gx = x0; gx <= x1; gx++)
                    for (int j = head[gz * gw + gx]; j != -1; j = next[j])
                    {
                        float dx = px[j] - x, dz = pz[j] - z, d2 = dx * dx + dz * dz;
                        if (d2 < r2 && fn(j, d2)) return;
                    }
        }

        bool CanFight(int i, int j)
        {
            byte a = zone[i], b = zone[j];
            if (a == b) return a != Z_CLIMB;
            if (a == Z_WALL && b == Z_CLIMB) return oy[j] > f.wall.height - 4;
            return false;
        }

        // ---------------------------------------------------------------- regiments
        void Think(Regiment r, float dt)
        {
            if (r.alive <= 0) { r.gone = true; return; }
            r.morale = Math.Min(1, r.morale + dt * 0.012f - r.deaths * (1.3f / r.n0));
            r.deaths = 0;
            if (r.heartenT > 0) r.morale = Math.Max(r.morale, 0.95f);
            bool broken = r.onWall ? r.morale < 0.05f : r.morale < 0.22f && r.alive < r.n0 * 0.55f;
            if (r.mode != "rout" && broken)
            {
                r.mode = "rout";
                var host = f.hosts[r.side];
                float dx0 = host.rearX - r.cx, dz0 = host.rearZ - r.cz, d0 = Hypot(dx0, dz0); if (d0 == 0) d0 = 1;
                r.fleeX = dx0 / d0; r.fleeZ = dz0 / d0;
                if (MathF.Abs(dx0) + MathF.Abs(dz0) < 20) { r.fleeX = MathF.Sin(r.cx + 1); r.fleeZ = MathF.Cos(r.cx + 1); }
                Event("rout", r.side, r);
                return;
            }
            if (r.mode == "rout") return;
            Regiment best = null; float bd = 1e9f;
            foreach (var o in regs)
            {
                if (o.side == r.side || o.gone || o.mode == "rout") continue;
                float d = Hypot(o.cx - r.cx, o.cz - r.cz);
                if (r.inner && !AnyInnerEnemy(r.side)) continue;
                if (r.siege && o.inner) d += 400;
                if (d < bd) { bd = d; best = o; }
            }
            r.target = best; r.tDist = bd;
            if (best == null) { r.mode = r.spec.hold ? "hold" : "idle"; return; }
            float dx = best.cx - r.cx, dz = best.cz - r.cz, dd = Hypot(dx, dz); if (dd == 0) dd = 1;
            float ux = dx / dd, uz = dz / dd;
            int k = r.kind;
            r.engageR = 5;
            if (r.onWall) { r.mode = "wall"; r.engageR = 7; return; }
            if (r.spec.hold) { r.mode = "hold"; r.engageR = bd < 30 ? 12 : 6; if (k == (int)Kind.Archer && bd < 22) r.engageR = 14; return; }
            if (k == (int)Kind.Horsebow && r.spec.circle > 0)
            {
                r.mode = "circle"; r.circleR = r.spec.circle;
                HostCentre(best.side, out r.circleCx, out r.circleCz);
                return;
            }
            if (k == (int)Kind.Rider)
            {
                if (r.mode == "charge") { r.chargeT += dt; if (r.chargeT > 9) { r.mode = "wheel"; r.wheelT = 7; r.ax = r.cx - ux * 70; r.az = r.cz - uz * 70; } return; }
                if (r.mode == "wheel") { r.wheelT -= dt; if (r.wheelT > 0) return; }
                if (bd < 95) { r.mode = "charge"; r.chargeT = 0; r.ax = best.cx + ux * 45; r.az = best.cz + uz * 45; r.face = MathF.Atan2(ux, uz); Event("charge", r.side, r); return; }
                r.mode = "advance"; r.tx = best.cx - ux * 60; r.tz = best.cz - uz * 60; return;
            }
            if (k == (int)Kind.Archer && bd > 30) { r.mode = bd < 150 ? "shoot" : "advance"; r.tx = best.cx - ux * 130; r.tz = best.cz - uz * 130; return; }
            if (r.siege && f.wall != null) { r.mode = "assault"; return; }
            r.mode = bd > 42 ? "advance" : "melee";
            r.tx = best.cx; r.tz = best.cz;
        }

        bool AnyInnerEnemy(int s)
        {
            foreach (var r in regs) if (r.side != s && !r.gone && r.innerCount > 0) return true;
            return false;
        }

        public void HostCentre(int s, out float x, out float z)
        {
            float sx = 0, sz = 0, n = 0;
            foreach (var r in regs) if (r.side == s && !r.gone && r.mode != "rout") { sx += r.cx * r.alive; sz += r.cz * r.alive; n += r.alive; }
            if (n > 0) { x = sx / n; z = sz / n; } else { x = 0; z = 0; }
        }

        void MoveAnchor(Regiment r, float dt)
        {
            int k = r.kind;
            if (r.mode == "advance" || r.mode == "shoot" || r.mode == "melee")
            {
                float tx = float.IsNaN(r.tx) ? r.ax : r.tx, tz = float.IsNaN(r.tz) ? r.az : r.tz;
                float dx = tx - r.ax, dz = tz - r.az, d = Hypot(dx, dz);
                float slow = r.mode == "melee" ? 0.9f : MARCH[k] * SpeedAt(r.ax, r.az);
                float stop = r.mode == "melee" ? 7 : r.mode == "shoot" ? 0 : 2;
                if (d > stop + 0.5f) { r.ax += dx / d * slow * dt; r.az += dz / d * slow * dt; }
                if (d > 1) r.face += AngDiff(r.face, MathF.Atan2(dx, dz)) * Math.Min(1, dt * 0.8f);
                float lag = Hypot(r.ax - r.cx, r.az - r.cz);
                if (lag > 14) { r.ax = r.cx + (r.ax - r.cx) * 14 / lag; r.az = r.cz + (r.az - r.cz) * 14 / lag; }
                if (r.target != null && r.kind != (int)Kind.Archer) r.face += AngDiff(r.face, MathF.Atan2(r.target.cx - r.cx, r.target.cz - r.cz)) * Math.Min(1, dt * 0.6f);
            }
            else if (r.mode == "charge")
            {
                float dx = r.ax - r.cx, dz = r.az - r.cz; r.face = MathF.Atan2(dx, dz);
                if (Hypot(dx, dz) < 8) { r.mode = "wheel"; r.wheelT = 6; float a = r.face + MathF.PI * (Rnd() > 0.5f ? 0.6f : -0.6f); r.ax = r.cx + MathF.Sin(a) * 60; r.az = r.cz + MathF.Cos(a) * 60; }
            }
            else if (r.mode == "wheel")
            {
                float dx = r.ax - r.cx, dz = r.az - r.cz; if (Hypot(dx, dz) > 3) r.face += AngDiff(r.face, MathF.Atan2(dx, dz)) * Math.Min(1, dt * 1.5f);
            }
            else if (r.mode == "circle")
            {
                int dir = r.spec.dir == 0 ? 1 : r.spec.dir;
                r.circleA += dir * (RUN[k] * 0.75f / r.circleR) * dt;
                r.ax = r.circleCx + MathF.Sin(r.circleA) * r.circleR; r.az = r.circleCz + MathF.Cos(r.circleA) * r.circleR;
                r.face = r.circleA + dir * MathF.PI / 2;
            }
            else if (r.mode == "assault")
            {
                var W = f.wall; float tz = W.z + W.thick / 2 + 5;
                float dz = tz - r.az;
                if (MathF.Abs(dz) > 1) r.az += MathF.Sign(dz) * MARCH[k] * dt;
                r.face += AngDiff(r.face, MathF.PI) * Math.Min(1, dt);
            }
        }

        // ---------------------------------------------------------------- volleys
        void Volley(Regiment r)
        {
            var tg = r.target; if (tg == null) return;
            bool aimPlayer = eye[r.side] > 0 && player.active && Hypot(player.x - r.cx, player.z - r.cz) < 170;
            float range = r.kind == (int)Kind.Horsebow ? 120 : 190;
            if (!aimPlayer && r.tDist > range) return;
            int n = 0;
            foreach (var i in r.members)
            {
                if (state[i] != St.Alive || (tgt[i] >= 0 && atk[i] > 0)) continue;
                bool toPlayer = aimPlayer && Rnd() < 0.35f;
                float tx, tz, ty;
                if (toPlayer)
                {
                    const float lead = 1.6f;
                    tx = player.x + player.vx * lead + (Rnd() - 0.5f) * 8; tz = player.z + player.vz * lead + (Rnd() - 0.5f) * 8; ty = groundY(tx, tz);
                }
                else
                {
                    int m = tg.members[(int)(Rnd() * tg.members.Count)];
                    if (state[m] != St.Alive) continue;
                    tx = px[m] + (Rnd() - 0.5f) * 5; tz = pz[m] + (Rnd() - 0.5f) * 5; ty = py[m];
                }
                float ox = px[i], oz = pz[i], oyy = py[i] + 1.6f;
                float d = Hypot(tx - ox, tz - oz); if (d > (toPlayer ? 200 : range + 20)) continue;
                float T = Math.Min(3.4f, Math.Max(1.0f, d / 34));
                int a = aNext; aNext = (aNext + 1) % AMAX;
                ax[a] = ox; ay[a] = oyy; az[a] = oz;
                avx[a] = (tx - ox) / T; avz[a] = (tz - oz) / T; avy[a] = (ty - oyy + 0.5f * G * T * T) / T;
                aState[a] = 1; aLife[a] = 0; aDelay[a] = Rnd() * 0.9f; aSide[a] = (sbyte)r.side; aFire[a] = (byte)(r.fire ? 1 : 0); aAtPlayer[a] = (byte)(toPlayer ? 1 : 0);
                atk[i] = 1;
                if (++n > 140) break;
            }
            if (n > 20) Event("volley", r.side, r, n, r.cx, r.cz);
        }

        public float SurfaceY(float x, float z)
        {
            var W = f.wall;
            if (W != null && x > W.x0 && x < W.x1 && MathF.Abs(z - W.z) < W.thick / 2) return W.top;
            return groundY(x, z);
        }

        void UpdateArrows(float dt)
        {
            for (int a = 0; a < AMAX; a++)
            {
                byte s = aState[a]; if (s == 0) continue;
                if (s == 2) { aLife[a] += dt; if (aLife[a] > 5) aState[a] = 0; continue; }
                if (aDelay[a] > 0) { aDelay[a] -= dt; continue; }
                avy[a] -= G * dt;
                ax[a] += avx[a] * dt; ay[a] += avy[a] * dt; az[a] += avz[a] * dt;
                aLife[a] += dt;
                float gy = SurfaceY(ax[a], az[a]);
                if (ay[a] <= gy + 0.05f || aLife[a] > 6)
                {
                    ay[a] = gy + 0.05f; aState[a] = 2; aLife[a] = 0;
                    int sd = aSide[a]; bool fire = aFire[a] == 1;
                    int aa = a;
                    Near(ax[a], az[a], 0.75f, (j, d2) =>
                    {
                        if (side[j] == sd || MathF.Abs(py[j] - ay[aa]) > 2.5f) return false;
                        float armour = kind[j] == (int)Kind.Rider || regs[reg[j]].heavy ? 0.35f : 0.6f;
                        if (Rnd() < armour * (fire ? 1.3f : 1)) { Damage(j, 2, avx[aa], avz[aa]); return true; }
                        return false;
                    });
                    if (aAtPlayer[a] == 1 && player.active)
                    {
                        float d = Hypot(ax[a] - player.x, az[a] - player.z);
                        if (d < 1.6f) Event("playerHit", sd, fire: fire);
                    }
                }
            }
        }

        // ---------------------------------------------------------------- damage
        void Damage(int i, float amount, float dx = 0, float dz = 0)
        {
            if (state[i] != St.Alive) return;
            var r = regs[reg[i]];
            hp[i] -= amount * (r.heartenT > 0 ? 0.6f : 1);
            if (hp[i] <= 0) Kill(i, dx, dz);
        }
        void Kill(int i, float dx, float dz)
        {
            if (state[i] != St.Alive && state[i] != St.Fly) return;
            var r = regs[reg[i]];
            state[i] = St.Dead; deadT[i] = 0; fall[i] = 0;
            fallDir[i] = dx != 0 || dz != 0 ? MathF.Atan2(dx, dz) : face[i] + MathF.PI + (Rnd() - 0.5f);
            r.alive--; r.deaths++;
            if (ladder[i] >= 0) { ladders[ladder[i]].n--; ladder[i] = -1; }
            if (zone[i] == Z_CLIMB) { zone[i] = Z_OUTER; state[i] = St.Fly; vy[i] = 1; vx[i] = 0; vz[i] = 2.5f; t[i] = 1; }
        }
        /// <summary>Knocks a soldier into the air (spells, trampling). lethal = dies on landing.</summary>
        bool Knock(int i, float kvx, float kvy, float kvz, bool lethal)
        {
            if (state[i] != St.Alive) return false;
            var r = regs[reg[i]];
            if (ladder[i] >= 0) { ladders[ladder[i]].n--; ladder[i] = -1; }
            state[i] = St.Fly; vx[i] = kvx; vy[i] = kvy; vz[i] = kvz; flyRot[i] = 0;
            fallDir[i] = MathF.Atan2(kvx, kvz);
            t[i] = lethal ? 1 : 0;
            if (lethal) { r.alive--; r.deaths += 1.5f; } else r.deaths += 0.3f;
            return true;
        }

        // ---------------------------------------------------------------- the player's hand in it
        public int[] Explode(float x, float z, float radius, float power, float lethalChance)
        {
            var hit = new int[2];
            Near(x, z, radius, (j, d2) =>
            {
                float d = MathF.Sqrt(d2); if (d == 0) d = 0.1f;
                float k = 1 - d / radius;
                float ux = (px[j] - x) / d, uz = (pz[j] - z) / d;
                bool lethal = Rnd() < lethalChance * (0.4f + k);
                if (Knock(j, ux * power * k * 1.2f, power * (0.5f + k * 0.6f), uz * power * k * 1.2f, lethal)) hit[side[j]]++;
                return false;
            });
            Anger(hit);
            return hit;
        }
        public int[] Gale(float x, float z, float dx, float dz, float len, float width, float power)
        {
            var hit = new int[2];
            float cx = x + dx * len / 2, cz = z + dz * len / 2;
            Near(cx, cz, Hypot(len / 2, width / 2), (j, d2) =>
            {
                float rx = px[j] - x, rz = pz[j] - z;
                float along = rx * dx + rz * dz, across = MathF.Abs(-rx * dz + rz * dx);
                if (along < 0 || along > len || across > width / 2 * (0.4f + along / len)) return false;
                float k = 1 - along / len * 0.6f;
                if (Knock(j, dx * power * k + (Rnd() - 0.5f) * 2, power * 0.35f * k + 1, dz * power * k + (Rnd() - 0.5f) * 2, Rnd() < 0.18f)) hit[side[j]]++;
                return false;
            });
            Anger(hit);
            return hit;
        }
        public int Hearten(float x, float z)
        {
            Regiment best = null; float bd = 1e9f;
            foreach (var r in regs) { if (r.gone) continue; float d = Hypot(r.cx - x, r.cz - z); if (d < bd) { bd = d; best = r; } }
            if (best == null) return -1;
            int s = best.side;
            foreach (var r in regs)
                if (r.side == s && !r.gone)
                {
                    r.heartenT = 45; r.morale = 1;
                    if (r.mode == "rout") r.mode = r.spec.hold ? "hold" : "advance";
                }
            return s;
        }
        /// <summary>The horse: slow riding brushes soldiers aside, a gallop bowls them over.</summary>
        public int[] Trample(float x, float z, float tvx, float tvz, float spd)
        {
            var hit = new int[2];
            Near(x, z, spd > 7 ? 1.9f : 2.6f, (j, d2) =>
            {
                float d = MathF.Sqrt(d2); if (d == 0) d = 0.1f;
                float ux = (px[j] - x) / d, uz = (pz[j] - z) / d;
                if (spd > 8.5f) { if (Knock(j, ux * spd * 0.5f + tvx * 0.4f, 3 + spd * 0.2f, uz * spd * 0.5f + tvz * 0.4f, Rnd() < 0.25f)) hit[side[j]]++; }
                else { px[j] += ux * (2.6f - d) * 0.3f; pz[j] += uz * (2.6f - d) * 0.3f; }
                return false;
            });
            if (hit[0] + hit[1] > 0) Anger(hit, 0.5f);
            return hit;
        }
        void Anger(int[] hit, float scale = 1)
        {
            for (int s = 0; s < 2; s++)
                if (hit[s] > 0)
                {
                    bool was = eye[s] > 0;
                    eye[s] = Math.Max(eye[s], 30 * scale);
                    if (!was && hit[s] > 2) Event("eye", s);
                }
        }
        /// <summary>Soft-lock aim: the best regiment centre in front of (x, z) along (dx, dz).</summary>
        public Regiment AimAssist(float x, float z, float dx, float dz, float maxD)
        {
            Regiment best = null; float bs = -1e9f;
            foreach (var r in regs)
            {
                if (r.gone || r.alive < 5) continue;
                float rx = r.cx - x, rz = r.cz - z, d = Hypot(rx, rz);
                if (d < 12 || d > maxD) continue;
                float cos = (rx * dx + rz * dz) / d; if (cos < 0.9f) continue;
                float s = cos * 3 - d / maxD + Math.Min(1, r.alive / 80f) * 0.3f;
                if (s > bs) { bs = s; best = r; }
            }
            return best;
        }

        public int Strength(int s)
        {
            int a = 0;
            foreach (var r in regs) if (r.side == s && !r.gone && r.mode != "rout") a += r.alive;
            foreach (var q in reserveQ[s]) a += q.n;
            return a;
        }

        // ---------------------------------------------------------------- main step
        public void Step(float dt)
        {
            time += dt; frame++;
            for (int s = 0; s < 2; s++) eye[s] = Math.Max(0, eye[s] - dt);
            RebuildGrid();
            var W = f.wall;
            foreach (var r in regs) { r.sx = 0; r.sz = 0; r.sn = 0; r.innerCount = 0; }
            for (int i = 0; i < max; i++)
            {
                if (state[i] != St.Alive) continue;
                var r = regs[reg[i]]; r.sx += px[i]; r.sz += pz[i]; r.sn++;
                if (W != null && zone[i] == Z_GROUND && pz[i] < W.z && r.siege) r.innerCount++;
            }
            foreach (var r in regs)
            {
                if (r.sn > 0) { r.cx = r.sx / r.sn; r.cz = r.sz / r.sn; }
                r.alive = r.sn;
                if (r.gone) continue;
                r.heartenT = Math.Max(0, r.heartenT - dt);
                r.thinkT -= dt; if (r.thinkT <= 0) { r.thinkT = 0.5f; Think(r, 0.5f); }
                MoveAnchor(r, dt);
                if (r.kind == (int)Kind.Archer || r.kind == (int)Kind.Horsebow)
                {
                    r.volleyT -= dt;
                    if (r.volleyT <= 0 && r.mode != "rout" && r.mode != "melee") { r.volleyT = (r.kind == (int)Kind.Horsebow ? 4.5f : 7) + Rnd() * 2; Volley(r); }
                }
                if (r.siege) r.wallT += dt;
            }
            for (int i = 0; i < max; i++)
            {
                var st = state[i];
                if (st == St.Free) continue;
                if (st == St.Dead) { deadT[i] += dt; fall[i] = Math.Min(1, fall[i] + dt * 2.2f); continue; }
                if (st == St.Fly) { UpdateFly(i, dt); continue; }
                UpdateAgent(i, dt);
            }
            UpdateArrows(dt);
            UpdateHosts(dt);
        }

        void UpdateFly(int i, float dt)
        {
            vy[i] -= G * dt;
            px[i] += vx[i] * dt; pz[i] += vz[i] * dt; oy[i] += vy[i] * dt;
            flyRot[i] += dt * 6;
            var W = f.wall;
            if (zone[i] == Z_WALL && W != null && MathF.Abs(pz[i] - W.z) > W.thick / 2)
            {
                zone[i] = pz[i] > W.z ? Z_OUTER : Z_GROUND; oy[i] += W.top - groundY(px[i], pz[i]);
            }
            py[i] = zone[i] == Z_WALL ? W.top : groundY(px[i], pz[i]);
            if (oy[i] <= 0 && vy[i] < 0)
            {
                oy[i] = 0;
                if (t[i] > 0 || vy[i] < -14) { state[i] = St.Dead; deadT[i] = 0; fall[i] = 1; }
                else { state[i] = St.Alive; stun[i] = 1.8f + Rnd() * 1.5f; vx[i] = vz[i] = 0; }
            }
        }

        void UpdateAgent(int i, float dt)
        {
            var r = regs[reg[i]]; int k = kind[i]; var W = f.wall;
            float x = px[i], z = pz[i];
            atk[i] = Math.Max(0, atk[i] - dt * 2.2f);
            cool[i] -= dt;
            if (stun[i] > 0) { stun[i] -= dt; speed[i] = 0; py[i] = zone[i] == Z_WALL ? W.top : groundY(x, z); return; }

            if (zone[i] == Z_CLIMB)
            {
                var Ld = ladders[ladder[i]];
                oy[i] += 1.5f * dt; px[i] = Ld.x; pz[i] = W.z + W.thick / 2 + 1.3f;
                py[i] = groundY(px[i], pz[i]);
                phase[i] += dt * 5; speed[i] = 1;
                if (py[i] + oy[i] >= W.top) { zone[i] = Z_WALL; oy[i] = 0; pz[i] = W.z + W.thick / 2 - 1.4f; Ld.n--; ladder[i] = -1; }
                return;
            }

            float gx = x, gz = z, spd = MARCH[k]; bool engaged = false; float faceTo = float.NaN;
            bool rout = r.mode == "rout";
            if (rout)
            {
                gx = x + r.fleeX * 20; gz = z + r.fleeZ * 20; spd = RUN[k] * 1.1f;
                if (MathF.Abs(x) > half * 0.92f || MathF.Abs(z) > half * 0.92f) { state[i] = St.Free; r.alive--; return; }
            }
            else
            {
                float R = r.engageR > 0 ? r.engageR : 5;
                if (((frame + i) & 7) == 0)
                {
                    int best = -1; float bd = R * R;
                    Near(x, z, R, (j, d2) => { if (side[j] != side[i] && d2 < bd && CanFight(i, j)) { bd = d2; best = j; } return false; });
                    tgt[i] = best;
                }
                int tt = tgt[i];
                if (tt >= 0 && state[tt] == St.Alive && (k != (int)Kind.Archer || r.mode != "shoot" || r.engageR > 10))
                {
                    float tx = px[tt], tz = pz[tt];
                    if (zone[tt] == Z_CLIMB) tz = W.z + W.thick / 2;
                    float dx = tx - x, dz = tz - z, d = Hypot(dx, dz);
                    if (d < R * 1.3f)
                    {
                        engaged = true; faceTo = MathF.Atan2(dx, dz);
                        float reach = REACH[k];
                        if (d > reach) { gx = tx - dx / d * reach * 0.8f; gz = tz - dz / d * reach * 0.8f; spd = RUN[k] * (k >= 3 ? 0.4f : 0.7f); }
                        else
                        {
                            gx = x; gz = z; spd = 0;
                            if (cool[i] <= 0)
                            {
                                atk[i] = 1; cool[i] = 1.1f + Rnd() * 0.9f;
                                float p = new[] { 0.27f, 0.22f, 0.3f, 0.42f, 0.3f }[k];
                                if (kind[tt] == (int)Kind.Rider && k == (int)Kind.Pike) p *= 1.9f;
                                if (regs[reg[tt]].heavy) p *= 0.7f;
                                if (r.heartenT > 0) p *= 1.35f;
                                if (zone[tt] == Z_CLIMB) p *= 1.6f;
                                if (Rnd() < p) Damage(tt, 1, dx, dz);
                            }
                        }
                    }
                    else tgt[i] = -1;
                }
                if (!engaged)
                {
                    if (r.mode == "assault" && zone[i] == Z_OUTER)
                    {
                        bool nearWall = z - (W.z + W.thick / 2) < 14;
                        if (nearWall)
                        {
                            int li = -1; float ld = 1e9f;
                            for (int n = 0; n < ladders.Count; n++) { float d = MathF.Abs(ladders[n].x - x) + ladders[n].n * 3; if (d < ld) { ld = d; li = n; } }
                            var Ld = ladders[li];
                            gx = Ld.x + (Rnd() - 0.5f) * 0.5f; gz = W.z + W.thick / 2 + 1.6f; spd = RUN[k] * 0.7f;
                            if (Hypot(gx - x, gz - z) < 1.6f && Ld.n < 2) { zone[i] = Z_CLIMB; ladder[i] = (sbyte)li; Ld.n++; oy[i] = 0; return; }
                        }
                        else SlotPos(r, i, out gx, out gz);
                    }
                    else if (zone[i] == Z_WALL && r.siege)
                    {
                        int best = -1; float bd = 60 * 60;
                        if (((frame + i) & 15) == 0 || tgt[i] < 0)
                            Near(x, z, 60, (j, d2) => { if (side[j] != side[i] && zone[j] == Z_WALL && d2 < bd) { bd = d2; best = j; } return false; });
                        if (best >= 0) { gx = px[best]; gz = pz[best]; spd = RUN[k] * 0.6f; tgt[i] = best; }
                        else
                        {
                            float sx = x < 0 ? W.x0 + 4 : W.x1 - 4; gx = sx; gz = W.z; spd = RUN[k] * 0.6f;
                            if (MathF.Abs(x - sx) < 2) { zone[i] = Z_GROUND; pz[i] = W.z - W.thick / 2 - 2; oy[i] = 0; }
                        }
                    }
                    else
                    {
                        SlotPos(r, i, out gx, out gz);
                        if (r.mode == "charge") spd = RUN[k];
                        else if (r.mode == "circle") spd = RUN[k] * 0.9f;
                        else if (r.mode == "melee") spd = RUN[k] * 0.6f;
                        else if (r.mode == "wheel") spd = MARCH[k] * 1.4f;
                    }
                }
            }
            // steering
            float ddx = gx - x, ddz = gz - z, dd = Hypot(ddx, ddz);
            float sf = SpeedAt(x, z);
            float want = dd > 0.05f ? Math.Min(spd * sf, dd * 1.8f) : 0;
            float tvx = dd > 0.05f ? ddx / dd * want : 0, tvz = dd > 0.05f ? ddz / dd * want : 0;
            float sep = k >= 3 ? 1.7f : 0.85f;
            float ssx = 0, ssz = 0;
            float xx = x, zz = z;
            Near(x, z, sep, (j, d2) =>
            {
                if (j == i || zone[j] != zone[i]) return false;
                float d = MathF.Sqrt(d2); if (d == 0) d = 0.01f;
                float push = (sep - d) / sep;
                ssx += (xx - px[j]) / d * push; ssz += (zz - pz[j]) / d * push; return false;
            });
            if (player.active)
            {
                float pdx = x - player.x, pdz = z - player.z, pd = Hypot(pdx, pdz);
                if (pd < 3.2f && pd > 0.01f) { ssx += pdx / pd * (3.2f - pd) * 1.5f; ssz += pdz / pd * (3.2f - pd) * 1.5f; }
            }
            tvx += ssx * 2.2f; tvz += ssz * 2.2f;
            if (k == (int)Kind.Rider && r.mode == "charge" && speed[i] > 6)
            {
                Near(x, z, 1.4f, (j, d2) =>
                {
                    if (side[j] == side[i] || kind[j] >= 3) return false;
                    bool pike = kind[j] == (int)Kind.Pike;
                    if (pike && Rnd() < 0.5f) Damage(i, 3, -vx[i], -vz[i]);
                    else if (Rnd() < 0.6f) Knock(j, vx[i] * 0.4f, 3, vz[i] * 0.4f, Rnd() < 0.55f);
                    vx[i] *= 0.85f; vz[i] *= 0.85f; return false;
                });
                if (state[i] != St.Alive) return;
            }
            float acc = Math.Min(1, dt * (k >= 3 ? 2.2f : 5));
            vx[i] += (tvx - vx[i]) * acc; vz[i] += (tvz - vz[i]) * acc;
            x += vx[i] * dt; z += vz[i] * dt;
            if (W != null)
            {
                byte zn = zone[i];
                if (zn == Z_OUTER) z = Math.Max(z, W.z + W.thick / 2 + 0.6f);
                else if (zn == Z_WALL) { z = Math.Min(Math.Max(z, W.z - W.thick / 2 + 0.8f), W.z + W.thick / 2 - 0.8f); x = Math.Min(Math.Max(x, W.x0 + 2), W.x1 - 2); }
                else if (zn == Z_GROUND) z = Math.Min(z, W.z - W.thick / 2 - 0.6f);
            }
            if (f.hasStakes && k == (int)Kind.Rider && MathF.Abs(z - f.stakesZ) < 1.2f && x > f.stakesX0 && x < f.stakesX1 && side[i] == 1 && speed[i] > 4)
            {
                if (Rnd() < 0.08f) Knock(i, 0, 2, -3, true);
                z = f.stakesZ + 1.2f; vz[i] = MathF.Abs(vz[i]) * 0.3f;
            }
            if (f.hasWagons)
            {
                float rr = Hypot(x, z);
                if (MathF.Abs(rr - f.wagonsR) < 2.5f && rr > 0.1f) { float o = rr > f.wagonsR ? 1 : -1, nr = f.wagonsR + o * 2.5f; x *= nr / rr; z *= nr / rr; }
            }
            px[i] = x; pz[i] = z;
            py[i] = zone[i] == Z_WALL ? W.top : groundY(x, z);
            float sp = Hypot(vx[i], vz[i]); speed[i] = sp;
            phase[i] += sp * dt * (k >= 3 ? 1.1f : 2.7f);
            float fTarget = !float.IsNaN(faceTo) ? faceTo : sp > 0.4f ? MathF.Atan2(vx[i], vz[i]) : r.face;
            face[i] += AngDiff(face[i], fTarget) * Math.Min(1, dt * 6);
        }

        void SlotPos(Regiment r, int i, out float gx, out float gz)
        {
            int k = r.kind; float sx = SPACING[k, 0], sz = SPACING[k, 1];
            int n = slot[i], col = n % r.cols, row = n / r.cols;
            float lx = (col - (r.cols - 1) / 2f) * sx, lz = -row * sz;
            float c = MathF.Cos(r.face), s = MathF.Sin(r.face);
            if (r.onWall) { gx = r.ax + lx; gz = f.wall.z + 1.6f - row * 2.4f; return; }
            gx = r.ax + c * lx + s * lz; gz = r.az - s * lx + c * lz;
        }

        void Compact(Regiment r)
        {
            int n = 0;
            foreach (var i in r.members) if (state[i] == St.Alive && reg[i] == r.id) slot[i] = (short)n++;
        }

        void UpdateHosts(float dt)
        {
            if (frame % 30 == 0) foreach (var r in regs) if (!r.gone) Compact(r);
            if (frame % 15 != 0) return;
            if (over >= 0)
            {
                overT += dt * 15;
                if (overT > 40) { Setup(); Event("renew"); }
                return;
            }
            for (int s = 0; s < 2; s++)
            {
                int active = 0;
                foreach (var r in regs) if (r.side == s && !r.gone && r.mode != "rout") active += r.alive;
                var q = reserveQ[s];
                if (q.Count > 0 && active < initialActive[s] * 0.75f && time - lastReinforce[s] > 10)
                {
                    var spec = q[0]; q.RemoveAt(0); lastReinforce[s] = time;
                    var r = SpawnRegiment(s, spec, false);
                    if (r != null) Event("reinforce", s, r);
                }
                if (active == 0 && q.Count == 0)
                {
                    over = 1 - s; overT = 0;
                    foreach (var r in regs) if (r.side == over) { r.mode = "hold"; r.spec = r.spec.Clone(); r.spec.hold = true; }
                    Event("victory", 1 - s);
                    break;
                }
            }
        }

        /// <summary>Runs the battle forward before the warlock arrives, so he rides into it already raging.</summary>
        public void Warmup(float seconds)
        {
            var quiet = onEvent; onEvent = null;
            bool p = player.active; player.active = false;
            for (float tt = 0; tt < seconds; tt += 0.1f) Step(0.1f);
            onEvent = quiet; player.active = p;
        }
    }
}
