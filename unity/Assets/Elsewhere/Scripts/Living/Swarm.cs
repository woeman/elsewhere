using System;
using System.Collections.Generic;

namespace Elsewhere.Living
{
    /// <summary>
    /// Groups of creatures that move as one: flocks, shoals, packs and herds. No drawing and no Unity in here.
    /// The same code line for line as preview/living-worlds/swarm.js; tools/living-data/test.sh checks they agree.
    /// </summary>
    public class Swarm
    {
        public class Rule
        {
            public int near;                 // how many neighbours each one watches
            public double see, space;        // how far it notices them; the metres it keeps clear
            public double slow, fast, turn;  // metres a second, and how hard it can change course
            public double fear;              // how close a threat gets before it bolts
            public double align, join, part, home;
            public bool flat;                // walks on the ground instead of flying or swimming
            public Rule Copy() => (Rule)MemberwiseClone();
            public void Set(string k, double v)
            {
                switch (k)
                {
                    case "near": near = (int)v; break; case "see": see = v; break; case "space": space = v; break;
                    case "slow": slow = v; break; case "fast": fast = v; break; case "turn": turn = v; break; case "fear": fear = v; break;
                    case "align": align = v; break; case "join": join = v; break; case "part": part = v; break; case "home": home = v; break;
                    default: throw new ArgumentException("No swarm number called " + k);
                }
            }
        }

        public static readonly Dictionary<string, Rule> Kinds = new Dictionary<string, Rule>
        {
            ["flock"] = new Rule { near = 7, see = 4.5, space = 1.6, slow = 5, fast = 13, turn = 16, fear = 14, align = 1.1, join = .8, part = 2.2, home = .5 },
            ["shoal"] = new Rule { near = 6, see = 1.8, space = .7, slow = 1.2, fast = 7, turn = 14, fear = 9, align = 1.3, join = 1.2, part = 2.4, home = .6 },
            ["pack"] = new Rule { near = 4, see = 16, space = 2.4, slow = .6, fast = 9, turn = 10, fear = 4, align = .5, join = .5, part = 3, home = .7, flat = true },
            ["herd"] = new Rule { near = 5, see = 18, space = 3, slow = .7, fast = 13, turn = 11, fear = 30, align = .7, join = .5, part = 3, home = .5, flat = true },
        };

        public struct Threat { public double x, y, z, reach; }

        public readonly Rule rule;
        public readonly int count;
        public readonly double range, low, high;
        public Func<double, double, double> ground;
        public readonly double[] home = new double[3], pos, vel, alarm, own;
        public readonly List<Threat> threats = new List<Threat>();
        /// <summary>Something for a pack to circle at a distance (x, z, ring).</summary>
        public bool hunting; public double quarryX, quarryZ, quarryRing;
        public double time; int tick;
        readonly double[] next, nextAlarm, dist;
        readonly int[] cell, link, head, near;

        sealed class Rnd
        {
            uint s; public Rnd(uint seed) { s = seed; }
            public double Next() { unchecked { s = s * 1664525u + 1013904223u; } return s / 4294967296.0; }
        }

        public Swarm(Rule rule, int count, uint seed, double hx, double hy, double hz, double range, double low, double high, Func<double, double, double> ground)
        {
            this.rule = rule; this.count = count; this.range = range; this.low = low; this.high = high; this.ground = ground;
            pos = new double[count * 3]; vel = new double[count * 3]; next = new double[count * 3];
            alarm = new double[count]; nextAlarm = new double[count]; own = new double[count];
            cell = new int[count * 3]; link = new int[count];
            int m = 16; while (m < count * 2) m *= 2;
            head = new int[m]; near = new int[rule.near]; dist = new double[rule.near];
            Settle(hx, hy, hz, seed);
        }

        /// <summary>Put everyone down round a new home, calm.</summary>
        public void Settle(double hx, double hy, double hz, uint seed)
        {
            var rnd = new Rnd(seed); var R = rule;
            home[0] = hx; home[1] = hy; home[2] = hz;
            hunting = false; time = rnd.Next() * 200;
            for (int i = 0; i < count; i++)
            {
                double a = rnd.Next() * Math.PI * 2, r = Math.Sqrt(rnd.Next()) * Math.Min(range * .4, R.space * Math.Sqrt(count));
                double x = hx + Math.Cos(a) * r, z = hz + Math.Sin(a) * r;
                pos[i * 3] = x; pos[i * 3 + 1] = ground(x, z) + low + (R.flat ? 0 : rnd.Next() * (high - low)); pos[i * 3 + 2] = z;
                a = rnd.Next() * Math.PI * 2;
                vel[i * 3] = Math.Cos(a) * R.slow; vel[i * 3 + 1] = 0; vel[i * 3 + 2] = Math.Sin(a) * R.slow;
                own[i] = rnd.Next(); alarm[i] = 0;
            }
        }

        /// <summary>Shift the whole group, home and all: how an escort keeps up with a ship or a dragon.</summary>
        public void Carry(double dx, double dy, double dz)
        {
            home[0] += dx; home[1] += dy; home[2] += dz;
            for (int i = 0; i < count; i++) { pos[i * 3] += dx; if (!rule.flat) pos[i * 3 + 1] += dy; pos[i * 3 + 2] += dz; }
        }

        static int Hash(int x, int y, int z) { unchecked { return x * 73856093 ^ y * 19349663 ^ z * 83492791; } }

        public void Step(double dt)
        {
            if (dt <= 0) return;
            if (dt > .05) dt = .05;
            time += dt; tick++;
            var R = rule; int n = count, mask = head.Length - 1; bool flat = R.flat; double T = time;
            double[] P = pos, V = vel, N = next;
            // Big groups think on alternate moments, half of them each time; everyone moves every time.
            int turns = n > 60 ? 2 : 1; double st = dt * turns;
            for (int h = 0; h <= mask; h++) head[h] = -1;
            for (int i = n - 1; i >= 0; i--)
            {
                int cx = (int)Math.Floor(P[i * 3] / R.see), cy = (int)Math.Floor(P[i * 3 + 1] / R.see), cz = (int)Math.Floor(P[i * 3 + 2] / R.see);
                cell[i * 3] = cx; cell[i * 3 + 1] = cy; cell[i * 3 + 2] = cz;
                int h = Hash(cx, cy, cz) & mask;
                link[i] = head[h]; head[h] = i;
            }
            // The group follows a slow loop round home, so it travels instead of milling about.
            double wa = T * R.slow * 1.2 / Math.Max(range, 1);
            double wx = home[0] + Math.Cos(wa) * range * .55, wz = home[2] + Math.Sin(wa * 1.7) * range * .55;
            for (int i = 0; i < n; i++)
            {
                double vx = V[i * 3], vy = V[i * 3 + 1], vz = V[i * 3 + 2];
                if ((i + tick) % turns != 0) { N[i * 3] = vx; N[i * 3 + 1] = vy; N[i * 3 + 2] = vz; nextAlarm[i] = alarm[i]; continue; }
                double px = P[i * 3], py = P[i * 3 + 1], pz = P[i * 3 + 2]; int cx = cell[i * 3], cy = cell[i * 3 + 1], cz = cell[i * 3 + 2];
                int m = 0;
                for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) for (int c = -1; c <= 1; c++)
                    for (int j = head[Hash(cx + a, cy + b, cz + c) & mask]; j >= 0; j = link[j])
                    {
                        if (j == i || cell[j * 3] != cx + a || cell[j * 3 + 1] != cy + b || cell[j * 3 + 2] != cz + c) continue;
                        double ox = P[j * 3] - px, oy = P[j * 3 + 1] - py, oz = P[j * 3 + 2] - pz, d2 = ox * ox + oy * oy + oz * oz;
                        if (d2 > R.see * R.see || (m == R.near && d2 >= dist[m - 1])) continue;
                        int q = m < R.near ? m++ : m - 1;
                        for (; q > 0 && dist[q - 1] > d2; q--) { near[q] = near[q - 1]; dist[q] = dist[q - 1]; }
                        near[q] = j; dist[q] = d2;
                    }
                double ax = 0, ay = 0, az = 0, heard = 0;
                if (m > 0)
                {
                    double sx = 0, sy = 0, sz = 0, hx = 0, hy = 0, hz = 0;
                    for (int k = 0; k < m; k++)
                    {
                        int j = near[k]; double dx = P[j * 3] - px, dy = P[j * 3 + 1] - py, dz = P[j * 3 + 2] - pz, d = Math.Max(.001, Math.Sqrt(dist[k]));
                        sx += dx; sy += dy; sz += dz; hx += V[j * 3]; hy += V[j * 3 + 1]; hz += V[j * 3 + 2];
                        if (d < R.space) { double push = R.part * R.fast * (1 - d / R.space) / d; ax -= dx * push; ay -= dy * push; az -= dz * push; }
                        if (alarm[j] > heard) heard = alarm[j];
                    }
                    ax += sx / m * R.join + (hx / m - vx) * R.align;
                    ay += sy / m * R.join + (hy / m - vy) * R.align;
                    az += sz / m * R.join + (hz / m - vz) * R.align;
                }
                // Fear starts with whoever is close, then runs through the group a little weaker each time.
                double fright = Math.Max(alarm[i] - st * .6, heard * .92 - st);
                for (int k = 0; k < threats.Count; k++)
                {
                    var t = threats[k]; double reach = R.fear * t.reach, tx = px - t.x, ty = flat ? 0 : py - t.y, tz = pz - t.z;
                    double td = Math.Max(.001, Math.Sqrt(tx * tx + ty * ty + tz * tz));
                    if (td >= reach) continue;
                    double f = 1 - td / reach, g = R.fast * 5 * f / td;
                    fright = Math.Max(fright, .4 + f * .6);
                    ax += tx * g; ay += ty * g; az += tz * g;
                }
                fright = Math.Min(1, Math.Max(0, fright));
                nextAlarm[i] = fright;
                double top = R.slow + (R.fast - R.slow) * (flat ? .12 + .88 * fright : .35 + .65 * fright);
                if (hunting && flat)
                {
                    // Each has its own place on a ring that turns slowly, so a pack closes in from every side.
                    double g = (double)i / n * Math.PI * 2 + T * .25, gx = quarryX + Math.Cos(g) * quarryRing - px, gz = quarryZ + Math.Sin(g) * quarryRing - pz;
                    double gd = Math.Max(.001, Math.Sqrt(gx * gx + gz * gz)), want = Math.Min(R.fast, gd * 1.5);
                    ax += (gx / gd * want - vx) * 3; az += (gz / gd * want - vz) * 3; top = R.fast;
                }
                else
                {
                    double lx = wx - px, lz = wz - pz, ld = Math.Max(.001, Math.Sqrt(lx * lx + lz * lz)), pull = R.home * R.slow * Math.Min(1, ld / (range * .5));
                    ax += lx / ld * pull; az += lz / ld * pull;
                    double bx = home[0] - px, bz = home[2] - pz, bd = Math.Max(.001, Math.Sqrt(bx * bx + bz * bz));
                    if (bd > range) { ax += bx / bd * (bd - range) * 2; az += bz / bd * (bd - range) * 2; top = Math.Min(R.fast, top + (bd - range) * .5); }
                }
                // A private wobble keeps any two from moving in step.
                double w = own[i] * 40;
                ax += Math.Sin(T * 1.3 + w) * R.slow * .4; az += Math.Cos(T * 1.1 + w * 1.7) * R.slow * .4;
                if (flat) ay = 0;
                else
                {
                    double h = py - ground(px, pz), mid = low + (high - low) * (.3 + .4 * own[i]);
                    ay += (mid - h) * .25;
                    if (h < low) ay += (low - h) * 12;
                    if (h > high) ay -= (h - high) * 12;
                }
                double al = Math.Sqrt(ax * ax + ay * ay + az * az), cap = R.turn * (1 + fright), lim = al > cap ? cap / al : 1;
                vx += ax * lim * st; vz += az * lim * st; vy = flat ? 0 : (vy + ay * lim * st) * (1 - .6 * st);
                double sp = Math.Max(.001, Math.Sqrt(vx * vx + vy * vy + vz * vz)), to = sp;
                if (sp > top) to = Math.Max(top, sp - R.turn * 2 * st); else if (!flat && sp < R.slow) to = R.slow;
                N[i * 3] = vx * to / sp; N[i * 3 + 1] = vy * to / sp; N[i * 3 + 2] = vz * to / sp;
            }
            for (int i = 0; i < n; i++)
            {
                V[i * 3] = N[i * 3]; V[i * 3 + 1] = N[i * 3 + 1]; V[i * 3 + 2] = N[i * 3 + 2];
                P[i * 3] += V[i * 3] * dt; P[i * 3 + 1] += V[i * 3 + 1] * dt; P[i * 3 + 2] += V[i * 3 + 2] * dt;
                double g = ground(P[i * 3], P[i * 3 + 2]) + low;
                if (flat) P[i * 3 + 1] = g;
                else if (P[i * 3 + 1] < g - 1) { P[i * 3 + 1] = g - 1; if (V[i * 3 + 1] < 0) V[i * 3 + 1] = 0; }
                alarm[i] = nextAlarm[i];
            }
        }
    }
}
