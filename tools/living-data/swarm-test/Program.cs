using System;
using Elsewhere.Living;

// Plays the same script as preview/living-worlds/tests/swarm-run.js and prints where everyone ends up.
static class Program
{
    static double Hill(double x, double z) => Math.Sin(x / 20) * 4 + Math.Cos(z / 17) * 3;
    static void Main(string[] args)
    {
        if (args.Length > 0) { Time(); return; }
        foreach (var (kind, count, range, low, high) in new[] { ("flock", 80, 60.0, 8.0, 40.0), ("shoal", 50, 25.0, 1.0, 8.0), ("pack", 9, 40.0, 0.0, 0.0), ("herd", 14, 45.0, 0.0, 0.0) })
        {
            var s = new Swarm(Swarm.Kinds[kind].Copy(), count, 7, 10, 0, -5, range, low, high, Hill);
            for (int i = 0; i < 240; i++)
            {
                if (i == 80) s.Carry(5, 1, -3);
                if (i == 120) s.threats.Add(new Swarm.Threat { x = s.pos[0], y = s.pos[1], z = s.pos[2] + 1, reach = 1 });
                if (i == 160) s.threats.Clear();
                if (i == 170 && kind == "pack") { s.hunting = true; s.quarryX = 0; s.quarryZ = 20; s.quarryRing = 8; }
                s.Step(1.0 / 60);
                if (i % 40 == 39) for (int k = 0; k < count; k += 7) Console.WriteLine($"{kind} {i} {k} {s.pos[k * 3]:F4} {s.pos[k * 3 + 1]:F4} {s.pos[k * 3 + 2]:F4} {s.alarm[k]:F4}");
            }
        }
    }
    static void Time()
    {
        foreach (var (kind, count, range, low, high) in new[] { ("flock", 240, 95.0, 14.0, 62.0), ("shoal", 90, 22.0, .3, 3.2), ("herd", 14, 45.0, 0.0, 0.0) })
        {
            var s = new Swarm(Swarm.Kinds[kind].Copy(), count, 7, 0, 0, 0, range, low, high, Hill);
            for (int i = 0; i < 600; i++) s.Step(1.0 / 60);
            var w = System.Diagnostics.Stopwatch.StartNew(); long b = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1200; i++) s.Step(1.0 / 60);
            Console.WriteLine($"{kind} {count}: {w.Elapsed.TotalMilliseconds / 1200:F3} ms a frame, {GC.GetAllocatedBytesForCurrentThread() - b} bytes of garbage");
        }
    }
}
