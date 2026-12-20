using UnityEngine;
using Elsewhere.Skate;

namespace Elsewhere.SkateLab
{
    /// <summary>
    /// What Skate Lab looks like: the concrete plaza drawn from the same park file the rules read, so every
    /// surface you see is exactly the surface you ride (the quarter pipes use the collision arc itself).
    /// Colours are the web preview's (preview/skate-lab/src/app.js ground()), all in one place below so
    /// ChatGPT can restyle without touching the rules. Uses the skate planets' faceted shader (Resources/Skate).
    /// </summary>
    public static class SkateLabArt
    {
        // ---- The palette (web hex values) ----------------------------------------------------------
        public static string Sky = "#859988", SkyTop = "#252f2b", Lawn = "#46574a";
        public static readonly string[] Slabs = { "#91998b", "#a1a596", "#999e90", "#969a8c", "#a5a899", "#a0a497" };
        public static string LaneLine = "#cecfad", PopZone = "#dce76b";
        public static string LedgeFront = "#6e7363", LedgeSide = "#636b5e", LedgeTop = "#b5baab", LedgeCoping = "#ecff66", LedgeArrow = "#dce888";
        public static string SideLedgeFront = "#71786b", SideLedgeSide = "#596a66", SideLedgeTop = "#bbc6b0", SideLedgeCoping = "#ffc390";
        public static string Rail = "#c1ddd3", RailDark = "#415c57", RailFoot = "#859a8e";
        public static string BankTop = "#b5bca0", BankRunout = "#afba9e", BankSideA = "#71806b", BankSideB = "#667663";
        public static string StairRamp = "#c4ad95", StairSideA = "#797c69", StairSideB = "#75705b", StairTop = "#c9b69d", StairFront = "#8d7968", StairNose = "#faa965";
        public static string QuarterSideA = "#65786f", QuarterSideB = "#5a6c62", QuarterBack = "#496055", QuarterCoping = "#eaf1ac", QuarterToe = "#d5dfad";
        public static string Fence = "#425640", FenceTop = "#a5ae89", FenceRail = "#7b8667", Blocks = "#6f8272", BlocksTop = "#859184";
        public static string Marker = "#dcf96a";

        static Color H(string hex) => SkateTheme.Hex(hex);

        /// <summary>Builds the whole plaza under parent. Returns the session-marker ring so the game can move it.</summary>
        public static Transform Build(Transform parent, LabPark park)
        {
            var mat = SkateArt.Lit(0.32f, 1.2f, true);
            var m = new SkateMesh();
            var b = park.bounds;

            // Lawn round the plaza, then the slabs in a 2 m grid, each a slightly different grey.
            m.Paint(Lawn); Flat(m, -110, -42, 220, 186, -.073f);
            for (float z = b.minZ; z < b.maxZ; z += 2)
                for (float x = b.minX; x < b.maxX; x += 2)
                {
                    int k = Mathf.Abs(Mathf.RoundToInt((x + 8) * 7 + (z + 8) * 11)) % 6;
                    m.Paint(Slabs[k]); Flat(m, x + .009f, z + .009f, 1.982f, Mathf.Min(1.98f, b.maxZ - z - .011f), -.012f);
                }
            m.Paint(LaneLine); Flat(m, b.minX + .2f, b.minZ + .18f, .046f, b.maxZ - b.minZ - .36f, .001f);
            Flat(m, b.maxX - .24f, b.minZ + .18f, .046f, b.maxZ - b.minZ - .36f, .001f);
            // The pop zone painted into the concrete before the main ledge: guidance, not a hidden snap.
            m.Paint(Color.Lerp(H(PopZone), H(Slabs[0]), .55f)); Flat(m, -.44f, 3.2f, .88f, 1.14f, .013f);

            // The main ledge, with its yellow coping and chevrons on the grind side.
            if (park.ledge != null && park.ledge.width > 0)
            {
                var L = park.ledge; float E = SkateLabCore.EdgeOf(L);
                Block(m, L.x, (L.start + L.end) * .5f, L.width, L.end - L.start, L.height, LedgeFront, LedgeSide, LedgeTop);
                m.Paint(LedgeCoping, .35f); Bar(m, new Vector3(E, L.height + .012f, L.start), new Vector3(E, L.height + .012f, L.end), .038f);
                float far = L.edge == "right" ? 1 : -1;
                m.Paint(LedgeArrow);
                for (float z = L.start + .45f; z < L.end; z += 1.48f)
                    m.Quad(new Vector3(E + far * .12f, .019f, z), new Vector3(E + far * .64f, .019f, z + .28f), new Vector3(E + far * .66f, .019f, z + .03f), new Vector3(E + far * .12f, .019f, z - .22f));
            }
            foreach (var l in park.ledges)
            {
                if (l == null || l.width <= 0) continue;
                Block(m, l.x, (l.start + l.end) * .5f, l.width, l.end - l.start, l.height, SideLedgeFront, SideLedgeSide, SideLedgeTop);
                float ex = SkateLabCore.EdgeOf(l);
                m.Paint(SideLedgeCoping, .3f); Bar(m, new Vector3(ex, l.height + .012f, l.start), new Vector3(ex, l.height + .012f, l.end), .035f);
            }

            // The bank and its runout.
            if (park.HasRamp)
            {
                var B = park.ramp; float x0 = B.x - B.width * .5f, x1 = B.x + B.width * .5f;
                m.Paint(BankTop); m.Quad(new Vector3(x0, 0, B.start), new Vector3(x1, 0, B.start), new Vector3(x1, B.height, B.end), new Vector3(x0, B.height, B.end));
                m.Paint(BankSideA); m.Tri(new Vector3(x0, 0, B.start), new Vector3(x0, 0, B.end), new Vector3(x0, B.height, B.end));
                m.Paint(BankSideB); m.Tri(new Vector3(x1, 0, B.start), new Vector3(x1, 0, B.end), new Vector3(x1, B.height, B.end));
                if (B.runout > 0)
                {
                    m.Paint(BankRunout); m.Quad(new Vector3(x0, B.height, B.end), new Vector3(x1, B.height, B.end), new Vector3(x1, 0, B.runout), new Vector3(x0, 0, B.runout));
                    m.Paint(BankSideA); m.Tri(new Vector3(x0, 0, B.end), new Vector3(x0, B.height, B.end), new Vector3(x0, 0, B.runout));
                    m.Paint(BankSideB); m.Tri(new Vector3(x1, 0, B.end), new Vector3(x1, B.height, B.end), new Vector3(x1, 0, B.runout));
                }
                else { m.Paint(BankSideB); m.Quad(new Vector3(x0, 0, B.end), new Vector3(x1, 0, B.end), new Vector3(x1, B.height, B.end), new Vector3(x0, B.height, B.end)); }
            }

            // Rails: three posts and a round bar.
            foreach (var r in park.rails)
            {
                foreach (var z in SkateLabCore.RailPosts(r))
                {
                    Block(m, r.x, z, .21f, .26f, .025f, RailDark, RailDark, RailFoot);
                    m.Paint(RailDark); Bar(m, new Vector3(r.x, .025f, z), new Vector3(r.x, r.height - .018f, z), .062f);
                }
                m.Paint(Rail, .1f); Bar(m, new Vector3(r.x, r.height - .02f, r.start), new Vector3(r.x, r.height - .02f, r.end), .05f);
            }

            // The stair set: a ramp up, a landing, then the steps down.
            if (park.HasStairs)
            {
                var S = park.stairs; float a = S.x - S.width * .5f, c = S.x + S.width * .5f, step = (S.end - S.lip) / S.steps;
                m.Paint(StairRamp); m.Quad(new Vector3(a, 0, S.approach), new Vector3(c, 0, S.approach), new Vector3(c, S.height, S.start), new Vector3(a, S.height, S.start));
                m.Paint(StairSideA); m.Tri(new Vector3(a, 0, S.approach), new Vector3(a, S.height, S.start), new Vector3(a, 0, S.start));
                m.Paint(StairSideB); m.Tri(new Vector3(c, 0, S.approach), new Vector3(c, S.height, S.start), new Vector3(c, 0, S.start));
                Block(m, S.x, (S.start + S.lip) * .5f, S.width, S.lip - S.start, S.height, StairFront, StairSideA, StairTop);
                for (int i = 0; i < S.steps - 1; i++)
                {
                    float z = S.lip + i * step;
                    Block(m, S.x, z + step * .5f, S.width, step, (S.steps - 1 - i) * S.height / S.steps, StairFront, StairSideA, StairTop);
                }
                m.Paint(StairNose, .3f); Bar(m, new Vector3(a, S.height + .012f, S.lip - .045f), new Vector3(c, S.height + .012f, S.lip - .045f), .04f);
            }

            foreach (var q in park.quarters) Quarter(m, q);

            // A low fence down both sides, and blocks of flats beyond the far end.
            for (float z = b.minZ; z <= b.maxZ; z += 2.15f)
            {
                Block(m, b.minX + .16f, z, .13f, .13f, .73f, Fence, Fence, FenceTop);
                Block(m, b.maxX - .16f, z, .13f, .13f, .73f, Fence, Fence, FenceTop);
                if (z + 2.15f <= b.maxZ)
                {
                    m.Paint(FenceRail); Bar(m, new Vector3(b.minX + .16f, .65f, z), new Vector3(b.minX + .16f, .65f, z + 2.15f), .065f);
                    Bar(m, new Vector3(b.maxX - .16f, .65f, z), new Vector3(b.maxX - .16f, .65f, z + 2.15f), .065f);
                }
            }
            for (int i = 0; i < 16; i++)
            {
                float x = (i % 8) * 4 - 16, z = 37 + (i / 8) * 7 + (i % 3), h = 1.8f + (i % 6) * 1.17f;
                Block(m, x, z, 3.7f, 3.8f, h, Blocks, Blocks, BlocksTop);
            }
            m.Make(parent, "Skate Lab plaza", mat);

            // The session marker: a lime ring on the ground, moved when you set it.
            var ring = new SkateMesh();
            ring.Paint(Marker, 1.2f);
            for (int k = 0; k < 24; k++)
            {
                float a0 = k * Mathf.PI * 2 / 24, a1 = (k + 1) * Mathf.PI * 2 / 24;
                ring.Quad(new Vector3(Mathf.Cos(a0) * .27f, 0, Mathf.Sin(a0) * .27f), new Vector3(Mathf.Cos(a0) * .33f, 0, Mathf.Sin(a0) * .33f),
                          new Vector3(Mathf.Cos(a1) * .33f, 0, Mathf.Sin(a1) * .33f), new Vector3(Mathf.Cos(a1) * .27f, 0, Mathf.Sin(a1) * .27f));
            }
            return ring.Make(parent, "Session marker", mat).transform;
        }

        /// <summary>A soft dark ellipse under the skater (the web draws the same).</summary>
        public static Transform Shadow(Transform parent)
        {
            var s = new SkateMesh();
            s.Paint(new Color(0.12f, 0.18f, 0.16f));
            for (int k = 0; k < 16; k++)
            {
                float a0 = k * Mathf.PI * 2 / 16, a1 = (k + 1) * Mathf.PI * 2 / 16;
                s.Tri(Vector3.zero, new Vector3(Mathf.Cos(a0) * .54f, 0, Mathf.Sin(a0) * .85f), new Vector3(Mathf.Cos(a1) * .54f, 0, Mathf.Sin(a1) * .85f));
            }
            return s.Make(parent, "Skater shadow", SkateArt.Lit(0.15f, 0, true)).transform;
        }

        // ---- Shapes -----------------------------------------------------------------------------------
        static void Flat(SkateMesh m, float x, float z, float w, float d, float y) =>
            m.Quad(new Vector3(x, y, z), new Vector3(x + w, y, z), new Vector3(x + w, y, z + d), new Vector3(x, y, z + d));

        /// <summary>A box standing on y0, centred on (x, z): front/back faces, sides, top.</summary>
        static void Block(SkateMesh m, float x, float z, float w, float d, float h, string front, string side, string top, float y0 = 0)
        {
            float l = x - w * .5f, r = x + w * .5f, f = z - d * .5f, k = z + d * .5f, t = y0 + h;
            m.Paint(front);
            m.Quad(new Vector3(l, y0, f), new Vector3(r, y0, f), new Vector3(r, t, f), new Vector3(l, t, f));
            m.Quad(new Vector3(l, y0, k), new Vector3(r, y0, k), new Vector3(r, t, k), new Vector3(l, t, k));
            m.Paint(side);
            m.Quad(new Vector3(l, y0, f), new Vector3(l, y0, k), new Vector3(l, t, k), new Vector3(l, t, f));
            m.Quad(new Vector3(r, y0, f), new Vector3(r, y0, k), new Vector3(r, t, k), new Vector3(r, t, f));
            m.Paint(top);
            m.Quad(new Vector3(l, t, f), new Vector3(r, t, f), new Vector3(r, t, k), new Vector3(l, t, k));
        }

        /// <summary>A square bar of the given width between two points (coping, rails, posts).</summary>
        static void Bar(SkateMesh m, Vector3 a, Vector3 b, float w)
        {
            Vector3 dir = (b - a).normalized;
            Vector3 side = Vector3.Cross(dir, Mathf.Abs(dir.y) > .9f ? Vector3.forward : Vector3.up).normalized * (w * .5f);
            Vector3 up = Vector3.Cross(side, dir).normalized * (w * .5f);
            Vector3[] c = { side + up, -side + up, -side - up, side - up };
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = c[i], q = c[(i + 1) % 4];
                m.Quad(a + p, b + p, b + q, a + q);
            }
        }

        /// <summary>The quarter pipe drawn on the exact collision arc, in equal angle steps.</summary>
        static void Quarter(SkateMesh m, LabQuarter q)
        {
            float l = q.x - q.width / 2, r = q.x + q.width / 2; const int n = 26;
            Vector2 Sample(int i)
            {
                float d = q.radius * Mathf.Sin(q.angle * i / n);
                SkateLabCore.QuarterProfile(q, d, out float h, out _);
                return new Vector2(q.toe + q.dir * d, h);   // (z, y)
            }
            for (int i = 0; i < n; i++)
            {
                Vector2 a = Sample(i), c = Sample(i + 1);
                float mid = (i + .5f) / n, shade = (187 - 26 * mid) / 255f;
                m.Paint(new Color(shade, shade + 7 / 255f, shade - 2 / 255f));
                m.Quad(new Vector3(l, a.y, a.x), new Vector3(r, a.y, a.x), new Vector3(r, c.y, c.x), new Vector3(l, c.y, c.x));
                m.Paint(QuarterSideA); m.Quad(new Vector3(l, 0, a.x), new Vector3(l, 0, c.x), new Vector3(l, c.y, c.x), new Vector3(l, a.y, a.x));
                m.Paint(QuarterSideB); m.Quad(new Vector3(r, 0, a.x), new Vector3(r, 0, c.x), new Vector3(r, c.y, c.x), new Vector3(r, a.y, a.x));
            }
            Vector2 top = Sample(n);
            float back = top.x + q.dir * .35f;
            m.Paint(QuarterBack);
            m.Quad(new Vector3(l, 0, top.x), new Vector3(r, 0, top.x), new Vector3(r, top.y, top.x), new Vector3(l, top.y, top.x));
            // A deck behind the coping so the top reads as a platform, not a paper edge.
            m.Quad(new Vector3(l, top.y, top.x), new Vector3(r, top.y, top.x), new Vector3(r, top.y, back), new Vector3(l, top.y, back));
            m.Quad(new Vector3(l, 0, back), new Vector3(r, 0, back), new Vector3(r, top.y, back), new Vector3(l, top.y, back));
            m.Paint(QuarterCoping, .35f); Bar(m, new Vector3(l, top.y + .016f, top.x), new Vector3(r, top.y + .016f, top.x), .058f);
            m.Paint(QuarterToe); Flat(m, l + .12f, q.toe + Mathf.Min(0, -q.dir * .16f), q.width - .24f, .14f, .007f);
        }
    }
}
