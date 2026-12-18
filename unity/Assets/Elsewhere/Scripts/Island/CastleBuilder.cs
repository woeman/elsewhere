using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// The castle on the cliff, rebuilt as a gothic castle (Will, 18 Dec 2026): curtain walls with
    /// battlements, round corner towers with spires, a gatehouse, a great hall with pointed windows,
    /// buttresses, a rose window, pillars and ribs under a steep roof, a tower with a spiral stair to
    /// the battlements, a cold courtyard round an arcane well, and a dungeon under the hall.
    /// Everything you can see that looks solid has a collider. All numbers are island file
    /// coordinates (north is -z); see HavenIsle.
    /// </summary>
    public static class CastleBuilder
    {
        const float F = HavenIsle.CastleFloor;      // 17.7, top of every castle floor
        const float FB = F - 0.6f;                  // 17.1, underside of those floors (dungeon ceiling)
        const float G = HavenIsle.CastleGround;     // 11.5, ground inside the walls
        const float D = HavenIsle.DungeonFloor;     // 11.9, dungeon floor
        const float WallTop = 27.7f;                // wall walk
        const float HallTop = 28.7f;                // top of the hall walls
        const float Ridge = 37.2f;

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Vector2 P2(float a, float b) => new Vector2(a, b);

        public static void Make(Transform parent)
        {
            var castle = Build.Group(parent, "Castle");
            Curtain(castle);
            Floors(castle);
            Hall(castle);
            Tower(castle);
            Courtyard(castle);
            Dungeon(castle);
            Bridge(castle);
            Creepy(castle);
        }

        // ------------------------------------------------------------------ walls, towers, gate
        static void Curtain(Transform p)
        {
            var k = new Kit(p, "Curtain walls");
            var st = k.S("castle");
            var dk = k.S("castledark");
            var roof = k.S("castleroof");

            // Walls start low (y 4) so the chasm side and the cliff never show a gap under them.
            Walls.AlongX(st, -20, 14, -109.5f, -107.5f, 4, WallTop, null, new Hole(-3.8f, 0.2f, F, 21.7f));
            Walls.AlongX(st, -20, 14, -136, -134, 4, WallTop);
            Walls.AlongZ(st, -134, -109.5f, -20, -18, 4, WallTop);
            Walls.AlongZ(st, -134, -109.5f, 12, 14, 4, WallTop, null, new Hole(-124.3f, -122.3f, F, 20.7f));

            // Battlements on the outer edge of the wall walk.
            Walls.Merlons(dk, V(-20, 0, -107.8f), V(14, 0, -107.8f), WallTop, 0.6f);
            Walls.Merlons(dk, V(-20, 0, -135.7f), V(14, 0, -135.7f), WallTop, 0.6f);
            Walls.Merlons(dk, V(-19.7f, 0, -134), V(-19.7f, 0, -109.5f), WallTop, 0.6f);
            Walls.Merlons(dk, V(13.7f, 0, -134), V(13.7f, 0, -109.5f), WallTop, 0.6f);

            // Round corner towers with slate spires.
            foreach (var c in new[] { P2(-19, -108.5f), P2(13, -108.5f), P2(-19, -135), P2(13, -135) })
            {
                st.Cylinder(V(c.x, 4, c.y), 2.6f, 29f, 12);
                dk.Ring(V(c.x, 32.2f, c.y), 2.9f, 2.4f, 0.8f, 12);
                roof.Cone(V(c.x, 33f, c.y), 3.0f, 8.5f, 12);
                k.P("lancet", "light in a window").Slab(c.x - 0.15f, c.x + 0.15f, c.y - 2.66f, c.y - 2.58f, 25.5f, 27.0f);
                k.P("lancet", "light in a window").Slab(c.x - 0.15f, c.x + 0.15f, c.y + 2.58f, c.y + 2.66f, 21.5f, 23.0f);
            }

            // Gatehouse: two towers either side of the gate, with spires and arrow-slit lights.
            foreach (float gx in new[] { -6f, 2.4f })
            {
                st.Cylinder(V(gx, 4, -107.5f), 2.2f, 27f, 12);
                dk.Ring(V(gx, 30.3f, -107.5f), 2.5f, 2.0f, 0.7f, 12);
                roof.Cone(V(gx, 31f, -107.5f), 2.5f, 6.5f, 12);
                k.P("lancet", "light in a window").Slab(gx - 0.12f, gx + 0.12f, -105.36f, -105.26f, 23.5f, 25.2f);
            }
            // Raised portcullis: its spiked bottom shows under the arch.
            var iron = k.S("iron");
            for (float bx = -3.2f; bx <= -0.39f; bx += 0.4f)
            {
                iron.Cylinder(V(bx, 20.7f, -108.5f), 0.06f, 1.2f, 5);
                iron.Cone(V(bx, 20.4f, -108.5f), 0.06f, 0.3f, 5);
            }
            iron.Beam(V(-3.6f, 20.9f, -108.5f), V(-0.0f, 20.9f, -108.5f), 0.1f, 0.12f);
            k.Finish();

            // Open gate leaves, swung in against the passage; the left one creaks.
            Leaf(p, "Gate leaf left", Build.U(-3.8f, F, -109.5f), 0.15f, 2.0f, 3.5f, true);
            Leaf(p, "Gate leaf right", Build.U(0.2f, F, -109.5f), -0.15f, 2.0f, 3.5f, false);
        }

        /// <summary>A door leaf hinged at <paramref name="hinge"/> (Unity coordinates), opened into the courtyard or hall.</summary>
        static void Leaf(Transform p, string name, Vector3 hinge, float thick, float width, float height, bool creak)
        {
            var mb = new MeshBuilder();
            mb.Slab(Mathf.Min(0, thick), Mathf.Max(0, thick), 0, width, 0, height);
            var iron = new MeshBuilder();
            float sx = thick > 0 ? thick : thick - 0.03f;
            iron.Slab(sx, sx + 0.03f, 0.05f, width - 0.05f, height * 0.25f, height * 0.25f + 0.1f);
            iron.Slab(sx, sx + 0.03f, 0.05f, width - 0.05f, height * 0.7f, height * 0.7f + 0.1f);
            var go = Build.Piece(p, name, mb, "darkwood", hinge, Quaternion.identity, null);
            var bands = Build.Piece(go.transform, name + " bands", iron, "iron", hinge, Quaternion.identity, null);
            if (creak) go.AddComponent<Creak>().swing = 3f;
        }

        // ------------------------------------------------------------------ floors
        static void Floors(Transform p)
        {
            var k = new Kit(p, "Castle floors");
            var f = k.S("flagstone");
            f.Slab(-18, 12, -120, -109.5f, FB, F);          // courtyard
            f.Slab(-18, -16, -134, -120, FB, F);            // strip west of the hall
            f.Slab(4, 12, -134, -120, FB, F);               // east yard round the tower
            f.Slab(-3.8f, 0.2f, -107.5f, -106.6f, FB, F);  // threshold outside the gate
            f.Slab(14, 14.9f, -124.3f, -122.3f, FB, F);    // postern step to the rope bridge
            // Great hall floor, with a square hole over the dungeon stair.
            f.Slab(-15.2f, -0.15f, -133.2f, -120.8f, FB, F);
            f.Slab(-0.15f, 2.95f, -130.05f, -120.8f, FB, F);
            f.Slab(2.95f, 3.2f, -133.2f, -120.8f, FB, F);
            // Passage from the hall to the tower.
            f.Slab(4, 5.4f, -128, -126, FB, F);
            k.Finish();
        }

        // ------------------------------------------------------------------ great hall
        static void Hall(Transform p)
        {
            var k = new Kit(p, "Great hall");
            var st = k.S("castle");
            var dk = k.S("castledark");
            var glass = k.P("lancet", "stained glass");

            // Walls stand on the ground inside the castle, so they also wall in the dungeon below.
            Walls.AlongX(st, -16, 4, -120.8f, -120f, G, HallTop, glass,
                new Hole(-6.5f, -3.5f, F, 22.2f),
                new Hole(-11.3f, -9.7f, 20.3f, 25.6f, true, true),
                new Hole(-1.3f, 0.3f, 20.3f, 25.6f, true, true));
            Walls.AlongX(st, -16, 4, -134, -133.2f, G, HallTop);
            Walls.AlongZ(st, -133.2f, -120.8f, -16, -15.2f, G, HallTop);
            Walls.AlongZ(st, -133.2f, -120.8f, 3.2f, 4, G, HallTop, glass,
                new Hole(-128, -126, F, 20.6f),
                new Hole(-124.4f, -122.8f, 21.5f, 25.8f, true, true));

            // Gable ends and a steep slate roof whose underside is the hall's high ceiling.
            var gable = new[] { P2(-134, HallTop), P2(-120, HallTop), P2(-127, Ridge - 0.2f) };
            st.ExtrudeX(gable, -16, -15.2f);
            st.ExtrudeX(gable, 3.2f, 4);
            var roof = k.S("castleroof");
            roof.Beam(V(-6, HallTop - 0.2f, -134.7f), V(-6, Ridge, -127), 21.4f, 0.45f);
            roof.Beam(V(-6, HallTop - 0.2f, -119.3f), V(-6, Ridge, -127), 21.4f, 0.45f);
            dk.Beam(V(-16.9f, Ridge + 0.1f, -127), V(4.9f, Ridge + 0.1f, -127), 0.5f, 0.4f);

            // Rose window in the west gable, glowing on both faces.
            var rose = new[] { P2(0, 0), P2(2.2f, 0), P2(2.2f, 0.1f), P2(0, 0.1f) };
            k.P("rose", "stained glass").Lathe(V(-16.02f, 32.2f, -127), Quaternion.Euler(0, 0, 90), Vector3.one, rose, 16);
            k.P("rose", "stained glass").Lathe(V(-15.18f, 32.2f, -127), Quaternion.Euler(0, 0, -90), Vector3.one, rose, 16);
            var frame = new[] { P2(2.2f, 0), P2(2.5f, 0), P2(2.5f, 0.25f), P2(2.2f, 0.25f), P2(2.2f, 0) };
            dk.Lathe(V(-16.0f, 32.2f, -127), Quaternion.Euler(0, 0, 90), Vector3.one, frame, 16);

            // Buttresses with pinnacles along the courtyard face.
            foreach (float bx in new[] { -13f, -8f, -3f, 2f })
            {
                st.ExtrudeX(new[] { P2(-120, G), P2(-118.6f, G), P2(-118.6f, 22.5f), P2(-120, 27.5f) }, bx - 0.45f, bx + 0.45f);
                roof.Cone(V(bx, 27.2f, -119.75f), 0.38f, 2.4f, 6);
            }

            // Pillars, ribs and pointed arches: the vault.
            float[] px = { -11, -6, -1 };
            float[] pz = { -123.8f, -130.2f };
            foreach (float x in px)
            {
                foreach (float z in pz)
                {
                    st.Cylinder(V(x, F, z), 0.45f, HallTop - F, 8);
                    dk.Cylinder(V(x, F, z), 0.62f, 0.5f, 8);
                    dk.Tapered(V(x, HallTop - 0.8f, z), 0.45f, 0.72f, 0.8f, 8);
                }
                // Cross ribs: wall to pillar to the crown and down again.
                dk.Beam(V(x, HallTop - 0.4f, -120.9f), V(x, 30.0f, -122.3f), 0.32f, 0.32f);
                dk.Beam(V(x, 30.0f, -122.3f), V(x, HallTop, -123.8f), 0.32f, 0.32f);
                dk.Beam(V(x, HallTop, -123.8f), V(x, 34.0f, -127), 0.36f, 0.36f);
                dk.Beam(V(x, 34.0f, -127), V(x, HallTop, -130.2f), 0.36f, 0.36f);
                dk.Beam(V(x, HallTop, -130.2f), V(x, 30.0f, -131.7f), 0.32f, 0.32f);
                dk.Beam(V(x, 30.0f, -131.7f), V(x, HallTop - 0.4f, -133.1f), 0.32f, 0.32f);
            }
            // Pointed arches along each row of pillars.
            foreach (float z in pz)
            {
                float[] xs = { -15.2f, -11, -6, -1, 3.2f };
                for (int i = 0; i < xs.Length - 1; i++)
                {
                    float m = (xs[i] + xs[i + 1]) * 0.5f;
                    dk.Beam(V(xs[i], HallTop, z), V(m, HallTop + 1.7f, z), 0.3f, 0.34f);
                    dk.Beam(V(m, HallTop + 1.7f, z), V(xs[i + 1], HallTop, z), 0.3f, 0.34f);
                }
            }

            // West dais, the altar and the portal arch (dormant for now).
            dk.Slab(-15.2f, -12, -131, -123, F, F + 0.4f);
            k.S("altar").Slab(-14, -12.4f, -127.8f, -126.2f, F + 0.4f, F + 1.4f);
            var obs = k.S("obsidian");
            obs.Slab(-15.2f, -14.6f, -128.9f, -128.2f, F + 0.4f, F + 4.4f);
            obs.Slab(-15.2f, -14.6f, -125.8f, -125.1f, F + 0.4f, F + 4.4f);
            obs.ExtrudeX(new[] { P2(-128.9f, F + 4.4f), P2(-127.0f, F + 6.2f), P2(-125.1f, F + 4.4f) }, -15.2f, -14.6f);
            obs.Slab(-15.2f, -15.05f, -128.2f, -125.8f, F + 0.4f, F + 4.4f);
            k.P("runes", "faint glow").Slab(-14.58f, -14.55f, -128.7f, -128.4f, F + 1.0f, F + 3.8f);
            k.P("runes", "faint glow").Slab(-14.58f, -14.55f, -125.6f, -125.3f, F + 1.0f, F + 3.8f);

            // Long table and benches.
            var wood = k.S("darkwood");
            wood.Slab(-9, -1, -127.6f, -126.4f, F + 0.75f, F + 0.85f);
            foreach (float lx in new[] { -8.7f, -5f, -1.3f })
                foreach (float lz in new[] { -127.4f, -126.6f })
                    wood.Cylinder(V(lx, F, lz), 0.07f, 0.75f, 5);
            foreach (float bz in new[] { -128.5f, -125.5f })
            {
                wood.Slab(-9, -1, bz - 0.2f, bz + 0.2f, F + 0.42f, F + 0.5f);
                foreach (float lx in new[] { -8.7f, -5f, -1.3f }) wood.Cylinder(V(lx, F, bz), 0.06f, 0.42f, 5);
            }
            k.S("gold").Cylinder(V(-6, F + 0.85f, -127), 0.18f, 0.35f, 6); // a goblet or two
            k.S("gold").Cylinder(V(-3.2f, F + 0.85f, -127.2f), 0.12f, 0.28f, 6);

            // Hearth on the north wall, chimney through the roof.
            dk.Slab(-7.2f, -6.6f, -133.2f, -132.2f, F, F + 2.6f);
            dk.Slab(-3.4f, -2.8f, -133.2f, -132.2f, F, F + 2.6f);
            dk.Slab(-7.4f, -2.6f, -133.2f, -131.9f, F + 2.6f, F + 3.4f);
            st.Slab(-6.6f, -3.4f, -133.2f, -132.7f, F + 3.4f, HallTop);
            st.Slab(-6, -4, -134.4f, -132.8f, HallTop, 40f);
            wood.Beam(V(-6.0f, F + 0.15f, -132.6f), V(-4.0f, F + 0.15f, -132.8f), 0.22f, 0.22f);
            wood.Beam(V(-5.8f, F + 0.15f, -132.9f), V(-4.2f, F + 0.15f, -132.5f), 0.2f, 0.2f);
            var flames = k.P("flame", "fire");
            flames.Cone(V(-5.4f, F + 0.2f, -132.7f), 0.35f, 1.0f, 6);
            flames.Cone(V(-4.6f, F + 0.2f, -132.6f), 0.3f, 0.8f, 6);
            flames.Cone(V(-5.0f, F + 0.2f, -132.8f), 0.25f, 1.2f, 6);
            Build.PointLight(k.Root, "Hearth fire", Build.U(-5, F + 1.0f, -132.0f), new Color(1f, 0.55f, 0.25f), 13f, 3f, true);

            // Two iron chandeliers with candles.
            foreach (float cx in new[] { -9f, -2f })
            {
                var cIron = k.S("iron");
                cIron.Torus(V(cx, 25f, -127), 1.2f, 0.07f, 16, 4);
                cIron.Beam(V(cx, 25f, -127), V(cx, 34.2f, -127), 0.06f, 0.06f);
                for (int i = 0; i < 4; i++)
                {
                    float a = i * Mathf.PI / 2f;
                    cIron.Beam(V(cx, 25.9f, -127), V(cx + Mathf.Cos(a) * 1.2f, 25f, -127 + Mathf.Sin(a) * 1.2f), 0.04f, 0.04f);
                }
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4f;
                    float x = cx + Mathf.Cos(a) * 1.2f, z = -127 + Mathf.Sin(a) * 1.2f;
                    k.S("bone").Cylinder(V(x, 25.05f, z), 0.05f, 0.25f, 5);
                    k.P("flame", "candle flame").Cone(V(x, 25.3f, z), 0.04f, 0.12f, 4);
                }
                Build.PointLight(k.Root, "Chandelier", Build.U(cx, 24.6f, -127), new Color(1f, 0.75f, 0.45f), 14f, 2.2f, true);
            }

            // Banners (cloth, so you can brush through them) on gold rods.
            foreach (var b in new[] { (x: -12f, z: -133.15f, s: 1f), (x: 0.5f, z: -133.15f, s: 1f), (x: -14f, z: -120.85f, s: -1f), (x: 2.2f, z: -120.85f, s: -1f) })
            {
                var cloth = k.P("banner", "cloth");
                float x0 = b.x - 0.6f, x1 = b.x + 0.6f, top = 26.2f, low = 21.6f;
                cloth.TriBoth(V(x0, top, b.z), V(x1, top, b.z), V(x1, low, b.z));
                cloth.TriBoth(V(x0, top, b.z), V(x1, low, b.z), V(b.x, low + 0.5f, b.z));
                cloth.TriBoth(V(x0, top, b.z), V(b.x, low + 0.5f, b.z), V(x0, low, b.z));
                k.S("gold").Beam(V(x0 - 0.15f, top + 0.05f, b.z), V(x1 + 0.15f, top + 0.05f, b.z), 0.07f, 0.07f, Vector3.forward);
            }

            // Cobwebs in the high corners.
            Web(k, V(-15.2f, HallTop - 0.1f, -133.2f), 1, 1, 1.4f);
            Web(k, V(3.2f, HallTop - 0.1f, -133.2f), -1, 1, 1.2f);
            Web(k, V(-15.2f, HallTop - 0.1f, -120.8f), 1, -1, 1.1f);
            Web(k, V(3.2f, HallTop - 0.1f, -120.8f), -1, -1, 1.5f);
            k.Finish();

            // The hall door leaves, opened inwards; one creaks.
            Leaf(p, "Hall door left", Build.U(-6.5f, F, -120.8f), 0.12f, 1.5f, 4.0f, true);
            Leaf(p, "Hall door right", Build.U(-3.5f, F, -120.8f), -0.12f, 1.5f, 4.0f, false);
        }

        /// <summary>A cobweb across a corner: sx and sz say which way is into the room.</summary>
        static void Web(Kit k, Vector3 corner, float sx, float sz, float size)
        {
            var w = k.P("cobweb", "cobweb");
            w.TriBoth(corner + new Vector3(sx * size, 0, 0), corner + new Vector3(0, 0, sz * size), corner + new Vector3(0, -size, 0));
            w.TriBoth(corner + new Vector3(sx * size * 0.5f, -0.05f, 0), corner + new Vector3(0, -0.05f, sz * size * 0.5f), corner + new Vector3(0, -size * 0.55f, 0));
        }

        // ------------------------------------------------------------------ tower and spiral stair
        static void Tower(Transform p)
        {
            var k = new Kit(p, "Tower");
            var st = k.S("castle");
            var dk = k.S("castledark");
            var c = V(8, 0, -127);
            const float rO = 3.4f, rI = 2.85f, top = 33.7f;
            const int n = 24;
            float seg = Mathf.PI * 2f / n;
            for (int i = 0; i < n; i++)
            {
                float a0 = Mathf.PI + (i - 1) * seg, a1 = a0 + seg;
                if (i == 0 || i == 1)
                {   // west doorway from the hall passage
                    st.Wedge(c, rI, rO, a0, a1, G, F);
                    st.Wedge(c, rI, rO, a0, a1, 20.5f, top);
                }
                else st.Wedge(c, rI, rO, a0, a1, G, top);
            }
            // Parapet and battlements on top.
            st.Ring(V(8, top, -127), rO, rO - 0.45f, 1.0f, n);
            Walls.RingMerlons(dk, c, rO, rO - 0.45f, top + 1.0f, 12, 0.9f);
            // Floor at the hall's level.
            for (int i = 0; i < 16; i++) k.S("flagstone").Wedge(c, 0, rI + 0.02f, i * Mathf.PI / 8f, (i + 1) * Mathf.PI / 8f, FB, F);
            // Passage walls and roof between the hall's east door and the tower.
            st.Slab(4, 5.0f, -128.35f, -128, F, 20.8f);
            st.Slab(4, 5.0f, -126, -125.65f, F, 20.8f);
            st.Slab(4, 5.0f, -128.35f, -125.65f, 20.8f, 21.3f);

            // Central column and 48 thin wedge steps: three turns up to the roof.
            dk.Cylinder(V(8, F, -127), 0.5f, top - F, 10);
            const int steps = 48;
            float rise = (top - F) / steps, turn = Mathf.PI / 8f, start = Mathf.PI + 0.35f;
            for (int s = 0; s < steps; s++)
            {
                float y = F + (s + 1) * rise;
                float a0 = start + s * turn;
                dk.Wedge(c, 0.45f, rI + 0.02f, a0, a0 + turn * 1.03f, y - 0.3f, y);
            }
            // Roof floor, leaving an opening over the last nine steps.
            for (int i = 0; i < 7; i++)
            {
                float a0 = start + i * turn;
                k.S("flagstone").Wedge(c, 0.45f, rI + 0.02f, a0, a0 + turn * 1.02f, top - 0.6f, top);
            }
            // Beacon on the roof.
            k.S("iron").Tapered(V(8, top, -127), 0.3f, 0.7f, 0.9f, 8);
            k.P("flame", "fire").Cone(V(8, top + 0.85f, -127), 0.5f, 1.2f, 6);
            Build.PointLight(k.Root, "Tower beacon", Build.U(8, top + 1.6f, -127), new Color(1f, 0.6f, 0.3f), 18f, 2.5f, true);
            // Lit slits up the tower.
            var slit = k.P("lancet", "light in a window");
            for (int i = 0; i < 5; i++)
            {
                float a = 0.4f + i * 1.3f, y = 20f + i * 2.6f;
                slit.Wedge(c, rO, rO + 0.04f, a, a + 0.07f, y, y + 1.3f);
            }
            k.Finish();
        }

        // ------------------------------------------------------------------ courtyard
        static void Courtyard(Transform p)
        {
            var k = new Kit(p, "Courtyard");
            var st = k.S("castle");
            var dk = k.S("castledark");

            // The arcane well: stone basin, glowing water, a pillar holding an orb, an orrery turning round it.
            st.Ring(V(-3, F, -114.5f), 2.4f, 2.0f, 0.9f, 16);
            dk.Ring(V(-3, F + 0.9f, -114.5f), 2.55f, 1.9f, 0.18f, 16);
            k.P("arcane", "glowing water").Cylinder(V(-3, F, -114.5f), 2.0f, 0.55f, 16);
            st.Cylinder(V(-3, F, -114.5f), 0.35f, 3.3f, 8);
            dk.Tapered(V(-3, F + 3.3f, -114.5f), 0.35f, 0.55f, 0.25f, 8);
            k.S("arcane").Sphere(V(-3, 21.9f, -114.5f), 0.6f, 10, 6);
            k.P("runes", "flat glow").Ring(V(-3, F + 0.01f, -114.5f), 3.7f, 3.35f, 0.02f, 24);
            Build.PointLight(k.Root, "Arcane well", Build.U(-3, 21.9f, -114.5f), new Color(0.4f, 0.9f, 1f), 16f, 2.5f, false);
            var spins = new[] { (r: 1.3f, e: new Vector3(20, 0, 0), sp: 25f), (r: 1.8f, e: new Vector3(-35, 40, 0), sp: -18f), (r: 2.3f, e: new Vector3(70, 0, 15), sp: 12f) };
            foreach (var s in spins)
            {
                var ring = new MeshBuilder();
                ring.Torus(Vector3.zero, s.r, 0.05f, 32, 4);
                ring.Sphere(new Vector3(s.r, 0, 0), 0.12f, 6, 4);
                var go = Build.Piece(k.Root, "Orrery ring", ring, "gold", Build.U(-3, 21.9f, -114.5f), Quaternion.Euler(s.e), "moves");
                go.AddComponent<Spinner>().degreesPerSecond = s.sp;
            }

            // West cloister: columns, pointed arches and a lean-to roof against the curtain wall.
            float[] cz = { -119.2f, -117.1f, -115.0f, -112.9f, -110.8f };
            foreach (float z in cz)
            {
                st.Cylinder(V(-14.6f, F, z), 0.3f, 3.6f, 8);
                dk.Tapered(V(-14.6f, F + 3.3f, z), 0.3f, 0.5f, 0.3f, 8);
                dk.Cylinder(V(-14.6f, F, z), 0.42f, 0.35f, 8);
            }
            for (int i = 0; i < cz.Length - 1; i++)
            {
                float m = (cz[i] + cz[i + 1]) * 0.5f;
                dk.Beam(V(-14.6f, F + 3.6f, cz[i]), V(-14.6f, F + 4.4f, m), 0.3f, 0.3f);
                dk.Beam(V(-14.6f, F + 4.4f, m), V(-14.6f, F + 3.6f, cz[i + 1]), 0.3f, 0.3f);
            }
            dk.Beam(V(-14.6f, F + 4.55f, -119.6f), V(-14.6f, F + 4.55f, -110.4f), 0.4f, 0.3f);
            k.S("castleroof").Beam(V(-18.0f, F + 6.2f, -114.9f), V(-14.1f, F + 4.7f, -114.9f), 9.8f, 0.3f);
            k.P("snowstone", "snow").Beam(V(-18.0f, F + 6.4f, -114.9f), V(-14.1f, F + 4.9f, -114.9f), 9.4f, 0.08f);

            // Hooded statues on plinths, with snow on their heads.
            var robe = new[] { P2(0, 0), P2(0.55f, 0), P2(0.5f, 0.9f), P2(0.42f, 1.6f), P2(0.35f, 2.0f), P2(0.38f, 2.3f), P2(0.25f, 2.65f), P2(0, 2.8f) };
            foreach (var s in new[] { P2(-10, -111.5f), P2(4, -111.5f), P2(-10, -118), P2(4, -118) })
            {
                dk.Slab(s.x - 0.65f, s.x + 0.65f, s.y - 0.65f, s.y + 0.65f, F, F + 0.9f);
                st.Lathe(V(s.x, F + 0.9f, s.y), robe, 8);
                k.P("snowstone", "snow").Sphere(V(s.x, F + 3.62f, s.y), new Vector3(0.28f, 0.1f, 0.28f), 6, 3);
            }

            // Braziers.
            foreach (var b in new[] { P2(-7, -112), P2(1, -112), P2(-7, -117), P2(1, -117) })
            {
                var iron = k.S("iron");
                iron.Tapered(V(b.x, F + 0.9f, b.y), 0.25f, 0.55f, 0.35f, 8);
                for (int i = 0; i < 3; i++)
                {
                    float a = i * Mathf.PI * 2f / 3f;
                    iron.Beam(V(b.x + Mathf.Cos(a) * 0.45f, F, b.y + Mathf.Sin(a) * 0.45f), V(b.x + Mathf.Cos(a) * 0.2f, F + 0.95f, b.y + Mathf.Sin(a) * 0.2f), 0.06f, 0.06f);
                }
                dk.Cylinder(V(b.x, F + 1.2f, b.y), 0.45f, 0.05f, 8);
                k.P("flame", "fire").Cone(V(b.x, F + 1.25f, b.y), 0.35f, 0.9f, 6);
                Build.PointLight(k.Root, "Brazier", Build.U(b.x, F + 2.0f, b.y), new Color(1f, 0.55f, 0.25f), 9f, 2.2f, true);
            }

            // Snow drifted against the walls.
            var snow = k.P("snowstone", "snow");
            snow.Slab(-18, -14.9f, -111.2f, -109.6f, F + 0.01f, F + 0.08f);
            snow.Slab(-18, -16.2f, -132, -120.2f, F + 0.01f, F + 0.07f);
            snow.Slab(6.5f, 10.4f, -110.6f, -109.6f, F + 0.01f, F + 0.06f);
            snow.Slab(-12, -6.8f, -119.9f, -119.0f, F + 0.01f, F + 0.06f);
            snow.Slab(5.2f, 11.8f, -133.9f, -132.6f, F + 0.01f, F + 0.07f);

            // Stair up the inside of the east wall to the wall walk.
            for (int i = 0; i < 30; i++)
            {
                float z1 = -110.3f - i * 0.3f, z0 = z1 - 0.3f;
                st.Slab(10.6f, 12f, z0, z1, F, F + (i + 1) * ((WallTop - F) / 30f));
            }
            k.Finish();
        }

        // ------------------------------------------------------------------ dungeon
        static void Dungeon(Transform p)
        {
            var k = new Kit(p, "Dungeon");
            var damp = k.S("damp");
            var dk = k.S("castledark");
            var iron = k.S("iron");
            damp.Slab(-15.2f, 3.2f, -133.2f, -120.8f, G, D);

            // Spiral stair down from the great hall: 18 thin steps, one and a half turns.
            var c = V(1.4f, 0, -131.6f);
            dk.Cylinder(V(1.4f, D, -131.6f), 0.3f, F - D, 8);
            const int steps = 18;
            float rise = (F - D) / steps, turn = Mathf.PI / 6f;
            for (int s = 0; s < steps; s++)
            {
                float top = D + (s + 1) * rise;
                float a0 = (s - steps) * turn + Mathf.PI;
                dk.Wedge(c, 0.25f, 1.45f, a0, a0 + turn * 1.03f, top - 0.25f, top);
            }
            // Railing round the stairwell up in the hall, open on the west side.
            iron.Slab(-0.15f, 2.95f, -130.12f, -129.98f, F + 0.95f, F + 1.05f);
            iron.Slab(-0.22f, -0.08f, -133.2f, -132.4f, F + 0.95f, F + 1.05f);
            iron.Slab(-0.22f, -0.08f, -130.8f, -130.05f, F + 0.95f, F + 1.05f);
            iron.Slab(2.9f, 3.0f, -133.2f, -130.05f, F + 0.95f, F + 1.05f);
            foreach (var post in new[] { P2(-0.15f, -130.05f), P2(1.4f, -130.05f), P2(2.95f, -130.05f), P2(-0.15f, -132.4f), P2(-0.15f, -133.1f), P2(-0.15f, -130.8f), P2(2.95f, -131.6f), P2(2.95f, -133.1f) })
                iron.Cylinder(V(post.x, F, post.y), 0.05f, 1.05f, 5);

            // Pillars holding up the hall's pillars.
            foreach (float x in new[] { -11f, -6f, -1f })
                foreach (float z in new[] { -123.8f, -130.2f })
                    dk.Cylinder(V(x, D, z), 0.5f, FB - D, 8);

            // Four cells along the south wall, barred on the corridor side; one door hangs open.
            foreach (float wx in new[] { -11.6f, -8f, -4.4f })
                dk.Slab(wx - 0.15f, wx + 0.15f, -124.8f, -120.8f, D, FB);
            dk.Slab(-1.3f, -1.0f, -124.8f, -120.8f, D, FB);
            var cells = new[] { (a: -15.2f, b: -11.75f), (a: -11.45f, b: -8.15f), (a: -7.85f, b: -4.55f), (a: -4.25f, b: -1.3f) };
            foreach (var cell in cells)
            {
                for (float bx = cell.a + 0.12f; bx < cell.b - 0.05f; bx += 0.24f)
                {
                    if (cell.a < -7 && cell.b > -5 && bx > -7.65f && bx < -6.75f) continue; // the open door
                    iron.Cylinder(V(bx, D, -124.8f), 0.035f, FB - D, 5);
                }
                iron.Beam(V(cell.a, D + 0.15f, -124.8f), V(cell.b, D + 0.15f, -124.8f), 0.08f, 0.08f, Vector3.forward);
                iron.Beam(V(cell.a, D + 2.4f, -124.8f), V(cell.b, D + 2.4f, -124.8f), 0.08f, 0.08f, Vector3.forward);
            }
            var door = new MeshBuilder();
            for (int i = 0; i < 4; i++) door.Cylinder(new Vector3(0.1f + i * 0.22f, 0, 0), 0.035f, 2.3f, 5);
            door.Slab(0, 0.8f, -0.04f, 0.04f, 0.15f, 0.25f);
            door.Slab(0, 0.8f, -0.04f, 0.04f, 2.15f, 2.25f);
            var cellDoor = Build.Piece(k.Root, "Cell door (ajar)", door, "iron", Build.U(-7.6f, D, -124.8f), Quaternion.Euler(0, 55, 0), null);
            cellDoor.AddComponent<Creak>().swing = 6f;

            // Chains on the back walls, bones on the floors.
            var bone = k.S("bone");
            float[] chainX = { -13.4f, -9.8f, -6.2f, -2.8f };
            for (int i = 0; i < chainX.Length; i++)
            {
                float x = chainX[i];
                iron.Beam(V(x - 0.5f, 15.9f, -120.95f), V(x - 0.4f, 14.1f, -121.05f), 0.05f, 0.05f);
                iron.Beam(V(x + 0.5f, 15.9f, -120.95f), V(x + 0.4f, 14.1f, -121.05f), 0.05f, 0.05f);
                iron.Torus(V(x - 0.4f, 14.05f, -121.05f), 0.1f, 0.025f, 8, 3);
                iron.Torus(V(x + 0.4f, 14.05f, -121.05f), 0.1f, 0.025f, 8, 3);
                if (i % 2 == 0)
                {
                    bone.Sphere(V(x + 0.3f, D + 0.12f, -122.6f), 0.13f, 7, 4);
                    bone.Beam(V(x - 0.6f, D + 0.05f, -122.2f), V(x - 0.05f, D + 0.05f, -122.9f), 0.06f, 0.06f);
                    bone.Beam(V(x - 0.4f, D + 0.05f, -123.4f), V(x + 0.2f, D + 0.05f, -123.1f), 0.05f, 0.05f);
                }
            }
            bone.Sphere(V(-13.8f, D + 0.12f, -131.9f), 0.13f, 7, 4);

            // Puddles, drips, rats.
            var wet = k.P("lagoon", "water");
            wet.Cylinder(V(-12.5f, D + 0.004f, -128.5f), 0.9f, 0.01f, 9);
            wet.Cylinder(V(-4.0f, D + 0.004f, -131.8f), 0.7f, 0.01f, 9);
            wet.Cylinder(V(-8.6f, D + 0.004f, -122.4f), 0.6f, 0.01f, 9);
            foreach (var d in new[] { P2(-12.5f, -128.5f), P2(-4.0f, -131.8f), P2(-8.6f, -122.4f) })
            {
                var drop = new MeshBuilder();
                drop.Sphere(Vector3.zero, 0.03f, 5, 3);
                var go = Build.Piece(k.Root, "Drip", drop, "falls", Build.U(d.x, FB - 0.05f, d.y), Quaternion.identity, "falls");
                var dr = go.AddComponent<Drip>();
                dr.top = FB - 0.05f; dr.bottom = D;
            }
            for (int i = 0; i < 2; i++)
            {
                var rat = new MeshBuilder();
                rat.Sphere(Vector3.zero + new Vector3(0, 0.07f, 0), new Vector3(0.08f, 0.07f, 0.18f), 6, 4);
                rat.Sphere(new Vector3(0, 0.07f, 0.2f), 0.05f, 5, 3);
                rat.Beam(new Vector3(0, 0.05f, -0.16f), new Vector3(0, 0.02f, -0.42f), 0.015f, 0.015f);
                var go = Build.Piece(k.Root, "Rat", rat, "hide", Vector3.zero, Quaternion.identity, "moves");
                var sc = go.AddComponent<Scurry>();
                sc.a = Build.U(-14.2f + i * 2f, D, -132.7f + i * 0.2f);
                sc.b = Build.U(-3.0f - i * 1.5f, D, -132.7f + i * 0.2f);
                sc.speed = 1.4f + i * 0.5f;
            }

            // Torches in iron brackets.
            foreach (var t in new[] { (x: -9f, z: -133.1f, dz: 0.35f, dx: 0f), (x: 3.1f, z: -126f, dz: 0f, dx: -0.35f), (x: -15.1f, z: -130.6f, dz: 0f, dx: 0.35f) })
            {
                var basePos = V(t.x, 14.0f, t.z);
                var tip = V(t.x + t.dx, 14.6f, t.z + t.dz);
                iron.Beam(basePos, tip, 0.06f, 0.06f);
                k.S("darkwood").Beam(tip - Vector3.up * 0.25f, tip + Vector3.up * 0.15f, 0.07f, 0.07f, Vector3.forward);
                k.P("flame", "torch flame").Cone(tip + Vector3.up * 0.12f, 0.09f, 0.35f, 5);
                Build.PointLight(k.Root, "Dungeon torch", Build.U(tip.x, tip.y + 0.4f, tip.z), new Color(1f, 0.55f, 0.25f), 8f, 1.8f, true);
            }

            // The crypt door: locked, for later.
            k.S("darkwood").Slab(-15.2f, -14.98f, -128.9f, -127.1f, D, D + 2.6f);
            dk.ExtrudeX(new[] { P2(-129.2f, D + 2.4f), P2(-128.0f, D + 3.4f), P2(-126.8f, D + 2.4f) }, -15.2f, -14.9f);
            dk.Slab(-15.2f, -14.9f, -129.2f, -128.9f, D, D + 2.4f);
            dk.Slab(-15.2f, -14.9f, -127.1f, -126.8f, D, D + 2.4f);
            iron.Slab(-14.98f, -14.95f, -128.9f, -127.1f, D + 0.6f, D + 0.7f);
            iron.Slab(-14.98f, -14.95f, -128.9f, -127.1f, D + 1.9f, D + 2.0f);
            var runes = k.P("runes", "faint glow");
            for (int i = 0; i < 5; i++)
                runes.Slab(-14.96f, -14.93f, -128.6f + i * 0.33f, -128.45f + i * 0.33f, D + 1.1f + (i % 2) * 0.2f, D + 1.5f + (i % 2) * 0.2f);
            Build.PointLight(k.Root, "Crypt runes", Build.U(-14.6f, D + 1.3f, -128), new Color(0.3f, 1f, 0.5f), 4f, 0.8f, false);

            // Cobwebs.
            Web(k, V(-15.2f, FB - 0.05f, -133.2f), 1, 1, 1.2f);
            Web(k, V(3.2f, FB - 0.05f, -120.8f), -1, -1, 1.0f);
            Web(k, V(-15.2f, FB - 0.05f, -120.8f), 1, -1, 0.9f);
            Web(k, V(-1.3f, FB - 0.05f, -120.8f), -1, -1, 0.8f);
            k.Finish();
        }

        // ------------------------------------------------------------------ rope bridge over the chasm
        static void Bridge(Transform p)
        {
            var k = new Kit(p, "Rope bridge");
            const float x0 = 14.6f, x1 = 22.6f, y0 = 17.75f, y1 = 21.58f, z = -123.3f;
            const int n = 24;
            Vector3 Deck(float t) => V(Mathf.Lerp(x0, x1, t), Mathf.Lerp(y0, y1, t) - 0.35f * Mathf.Sin(Mathf.PI * t), z);
            var wood = k.S("wood");
            for (int i = 0; i < n; i++)
            {
                var c = Deck((i + 0.5f) / n);
                wood.Beam(c + new Vector3(0, -0.04f, -0.72f), c + new Vector3(0, -0.04f, 0.72f), 0.28f, 0.07f);
            }
            var rope = k.S("rope");
            foreach (float side in new[] { -0.78f, 0.78f })
            {
                for (int i = 0; i < n; i++)
                {
                    var a = Deck(i / (float)n); var b = Deck((i + 1) / (float)n);
                    var off = new Vector3(0, 0, side);
                    rope.Beam(a + off + Vector3.up * 1.0f, b + off + Vector3.up * 1.0f, 0.05f, 0.05f);
                    rope.Beam(a + off + Vector3.up * 0.45f, b + off + Vector3.up * 0.45f, 0.04f, 0.04f);
                    if (i % 3 == 0) rope.Beam(a + off, a + off + Vector3.up * 1.0f, 0.03f, 0.03f, Vector3.right);
                }
                k.S("darkwood").Cylinder(V(x0 + 0.1f, y0 - 0.6f, z + side * 1.1f), 0.12f, 1.9f, 6);
                k.S("darkwood").Cylinder(V(x1 - 0.1f, y1 - 0.6f, z + side * 1.1f), 0.12f, 1.9f, 6);
            }
            k.Finish();
        }

        // ------------------------------------------------------------------ gargoyles, crows, drone
        static void Creepy(Transform p)
        {
            var k = new Kit(p, "Gargoyles");
            var st = k.S("castledark");
            foreach (float gx in new[] { -15f, -10.5f, 5.5f, 10f })
            {
                st.Sphere(V(gx, 27.1f, -107.0f), new Vector3(0.45f, 0.4f, 0.7f), 7, 4);
                st.Sphere(V(gx, 27.45f, -106.35f), 0.3f, 7, 4);
                st.Cone(V(gx - 0.15f, 27.65f, -106.4f), 0.07f, 0.35f, 4);
                st.Cone(V(gx + 0.15f, 27.65f, -106.4f), 0.07f, 0.35f, 4);
                st.Beam(V(gx - 0.3f, 27.3f, -107.2f), V(gx - 0.9f, 27.9f, -107.4f), 0.5f, 0.06f);
                st.Beam(V(gx + 0.3f, 27.3f, -107.2f), V(gx + 0.9f, 27.9f, -107.4f), 0.5f, 0.06f);
                var eyes = k.P("eyes", "glow");
                eyes.Sphere(V(gx - 0.1f, 27.5f, -106.08f), 0.055f, 5, 3);
                eyes.Sphere(V(gx + 0.1f, 27.5f, -106.08f), 0.055f, 5, 3);
            }
            k.Finish();

            for (int i = 0; i < 5; i++)
            {
                var crow = new MeshBuilder();
                crow.Sphere(Vector3.zero, new Vector3(0.12f, 0.1f, 0.3f), 6, 4);
                crow.Sphere(new Vector3(0, 0.04f, 0.3f), 0.08f, 5, 3);
                crow.TriBoth(new Vector3(-0.6f, 0.05f, -0.05f), new Vector3(0, 0, 0.15f), new Vector3(0, 0, -0.12f));
                crow.TriBoth(new Vector3(0.6f, 0.05f, -0.05f), new Vector3(0, 0, -0.12f), new Vector3(0, 0, 0.15f));
                var go = Build.Piece(p, "Crow", crow, "castleroof", Vector3.zero, Quaternion.identity, "flies");
                var cc = go.AddComponent<CrowCircle>();
                cc.centre = Build.U(-3, 0, -121);
                cc.radius = 12f + i * 2.2f;
                cc.height = 38f + i * 1.7f;
                cc.speed = 0.22f + i * 0.04f;
                cc.phase = i * 1.3f;
            }
            Drone.Add(p, Build.U(-3, 20f, -121));
        }
    }
}
