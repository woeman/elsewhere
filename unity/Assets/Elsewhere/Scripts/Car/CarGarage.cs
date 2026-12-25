using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Elsewhere.Car
{
    /// <summary>
    /// The garage (garage.js): an add-on to the boat shed with four bays, one per class, each with its own
    /// character, a turntable on a lift (cars swap by sinking into the floor and rising again) and a roller
    /// door that rolls up onto the car portal by the water. Laid out mirrored on x so it reads left to right
    /// as the web's does (rally, hypercar, sports saloon, vintage), since Unity draws everything mirrored.
    /// Lives at its own spot below the Braes and has its own dusk light; CarGame switches between them.
    /// </summary>
    public class CarGarage : MonoBehaviour
    {
        public const float BAY_W = 5.8f, BAY_D = 11f, WALL_H = 4.6f, PD = 8.5f;
        public static readonly Vector3 Origin = new Vector3(0, -600, 0);

        class Bay
        {
            public string id; public int i; public Transform g, lift, holder, door; public float doorOpen; public BayLook look;
            public List<CarSpec> cars; public int index; public CarModel model; public float swapT = -1; public int swapDir; public bool swapped;
            public Transform vinyl;
        }

        readonly List<Bay> bays = new List<Bay>();
        public int Current;
        public string mode = "browse";
        float driveT;
        Vector3 camPos, camLook; bool camInit;
        Transform portalSwirl;
        Material swirlMat;
        public Light moon;
        CarTheme T;
        CarAudio sound;
        System.Action<CarSpec> onDone;
        public Transform driverSpot;

        static float X(float x) => -x;   // mirror the layout so it reads as the web's does
        float BayX(int i) => X(-BAY_W * CarCatalog.Bays.Length / 2 + BAY_W * (i + 0.5f));

        public CarSpec CurrentCar { get { var b = bays[Current]; return b.cars[b.index]; } }
        public CarModel CurrentModel => bays[Current].model;
        public bool Swapping => bays[Current].swapT >= 0;

        static Material M(string hex, float smooth = 0.2f, float metal = 0, Color? glow = null, bool twoSided = false) => CarArt.Lit(CarTheme.Hex(hex), smooth, metal, 0, glow, twoSided);

        public static CarGarage Build(Transform parent, CarAudio sound)
        {
            var go = new GameObject("The garage");
            go.transform.SetParent(parent, false);
            go.transform.position = Origin;
            var g = go.AddComponent<CarGarage>();
            g.T = CarTheme.Current; g.sound = sound;
            g.BuildShell();
            g.BuildBays();
            g.BuildOutside();
            g.Current = Mathf.Clamp(PlayerPrefs.GetInt("braes.bay", 1), 0, CarCatalog.Bays.Length - 1);
            for (int i = 0; i < g.bays.Count; i++) { g.bays[i].index = Mathf.Clamp(PlayerPrefs.GetInt("braes.car" + i, 0), 0, g.bays[i].cars.Count - 1); g.PlaceCar(g.bays[i]); }
            return g;
        }

        void Save()
        {
            PlayerPrefs.SetInt("braes.bay", Current);
            for (int i = 0; i < bays.Count; i++) PlayerPrefs.SetInt("braes.car" + i, bays[i].index);
        }

        void BuildShell()
        {
            int nb = CarCatalog.Bays.Length;
            float totalW = BAY_W * nb, x0 = -totalW / 2;
            var wall = new CarMesh(); var beam = new CarMesh(); var roof = new CarMesh();
            wall.At(new Vector3(0, (WALL_H + 1.4f) / 2, -BAY_D - 0.1f)).Box(totalW + 0.4f, WALL_H + 1.4f, 0.2f);
            roof.At(new Vector3(0, WALL_H + 1.4f, -BAY_D / 2 + 0.3f)).Box(totalW + 0.4f, 0.2f, BAY_D + 1);
            for (int k = 0; k <= nb * 2; k++) beam.At(new Vector3(X(x0 + k * BAY_W / 2), WALL_H + 1.0f, -BAY_D / 2)).Box(0.16f, 0.3f, BAY_D + 0.6f);
            wall.At(new Vector3(X(x0) - 0.1f * Mathf.Sign(X(1)), (WALL_H + 1.4f) / 2, -BAY_D / 2)).Box(0.2f, WALL_H + 1.4f, BAY_D);
            wall.At(new Vector3(0, WALL_H + 0.7f, 0.15f)).Box(totalW, 1.4f, 0.3f);
            for (int k = 0; k <= nb; k++) beam.At(new Vector3(X(x0 + k * BAY_W), WALL_H / 2, 0.15f)).Box(0.4f, WALL_H, 0.4f);
            // east wall shared with the boat shed, with an open doorway to it
            float eastX = X(-x0);
            wall.At(new Vector3(eastX, (WALL_H + 1.4f) / 2, -BAY_D / 2 - 1.6f)).Box(0.2f, WALL_H + 1.4f, BAY_D - 3.2f);
            wall.At(new Vector3(eastX, 2.6f + (WALL_H + 1.4f - 2.6f) / 2, -1.6f)).Box(0.2f, WALL_H + 1.4f - 2.6f, 3.2f);
            wall.Make(transform, "Garage walls", M(T.ShellWall, 0.1f));
            beam.Make(transform, "Garage beams", M(T.ShellBeam, 0.2f));
            roof.Make(transform, "Garage roof", M(T.ShellRoof, 0.1f));
            // the boat shed beyond: dim, wooden, a boat on dark water
            float dir = Mathf.Sign(eastX);
            var shed = new CarMesh();
            shed.At(new Vector3(eastX + dir * 5, -0.05f, -4)).Box(10, 0.1f, 12);
            shed.At(new Vector3(eastX + dir * 9, 3, -4)).Box(0.2f, 6, 12);
            shed.Make(transform, "Boat shed", M(T.ShedWood, 0.1f));
            var slip = new CarMesh().At(new Vector3(eastX + dir * 5.5f, 0.03f, -4), Quaternion.AngleAxis(-90, Vector3.right)).Plane(3.4f, 12);
            slip.Make(transform, "Slipway water", M(T.ShedWater, 0.95f, 0.3f), false);
            var boat = new CarMesh();
            for (int k = 0; k < 10; k++)
            {
                float t0 = k / 10f, t1 = (k + 1) / 10f;
                float r0 = Mathf.Sin(t0 * Mathf.PI) * 0.75f + 0.02f, r1 = Mathf.Sin(t1 * Mathf.PI) * 0.75f + 0.02f;
                float z0 = t0 * 4 - 2, z1 = t1 * 4 - 2;
                for (int s = 0; s < 8; s++)
                {
                    float a0 = Mathf.PI + s / 8f * Mathf.PI, a1 = Mathf.PI + (s + 1) / 8f * Mathf.PI;
                    Vector3 P(float r, float a, float z) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.8f, z);
                    boat.Quad(P(r0, a0, z0), P(r1, a0, z1), P(r1, a1, z1), P(r0, a1, z0));
                }
            }
            var bg = boat.Make(transform, "Rowing boat", M(T.ShedBoat, 0.2f, 0, null, true));
            bg.transform.localPosition = new Vector3(eastX + dir * 5.5f, 0.6f, -4);
            for (int k = 0; k < 4; k++)
                new CarMesh().At(new Vector3(eastX + dir * 8.85f, 1.4f + k * 0.12f, -6 + k * 0.6f), Quaternion.AngleAxis(90, Vector3.up)).Torus(0.3f, 0.05f, 6, 16).Make(transform, "Rope coil", M(T.ShedRope, 0.1f));
            AddLight(new Vector3(eastX + dir * 5, 3.5f, -4), CarTheme.Hex("#ffb870"), 12, 2.5f);
        }

        Light AddLight(Vector3 local, Color c, float range, float intensity, LightType type = LightType.Point)
        {
            var l = new GameObject("Garage light").AddComponent<Light>();
            l.transform.SetParent(transform, false); l.transform.localPosition = local;
            l.type = type; l.color = c; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
            return l;
        }

        void BuildBays()
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            for (int i = 0; i < CarCatalog.Bays.Length; i++)
            {
                string id = CarCatalog.Bays[i];
                var look = T.Bays[id];
                var b = new Bay { id = id, i = i, look = look, cars = CarCatalog.InBay(id) };
                b.g = new GameObject("Bay " + id).transform; b.g.SetParent(transform, false); b.g.localPosition = new Vector3(BayX(i), 0, 0);
                float polish = look.polish >= 0 ? look.polish : 0.15f;
                new CarMesh().At(new Vector3(0, -0.05f, -BAY_D / 2 + 3)).Box(BAY_W, 0.1f, BAY_D + 6).Make(b.g, "Floor", M(look.floor, look.wood ? 0.25f : polish + 0.2f, look.polish > 0 ? 0.15f : 0));
                if (look.mudAmount > 0)
                {
                    var mud = new CarMesh().Paint(Color.white);
                    var R = CarRng.Make(404 + (uint)i);
                    for (int k = 0; k < 40 * look.mudAmount; k++)
                    {
                        float r = 0.3f + (float)R() * 1.2f;
                        mud.At(new Vector3((float)(R() - 0.5) * BAY_W * 0.9f, 0.006f + k * 0.0004f, -BAY_D + 1 + (float)R() * (BAY_D + 3)), Quaternion.AngleAxis(-90, Vector3.right), new Vector3(1, 0.6f + (float)R() * 0.8f, 1)).Disc(r, 12);
                    }
                    mud.Make(b.g, "Mud", M(look.mud, 0.35f), false);
                }
                if (look.wood)
                {
                    var boards = new CarMesh();
                    for (float z = -BAY_D; z < 3; z += 0.5f) boards.At(new Vector3(0, 0.004f, z)).Box(BAY_W, 0.006f, 0.02f);
                    boards.Make(b.g, "Floorboard seams", M("#2a1608", 0.1f), false);
                }
                new CarMesh().At(new Vector3(0, WALL_H / 2, -BAY_D + 0.02f)).Plane(BAY_W - 0.3f, WALL_H).Make(b.g, "Back panel", M(look.wall, 0.15f), false);
                if (i > 0) new CarMesh().At(new Vector3(X(-BAY_W / 2), 1.2f, -BAY_D + 1.6f)).Box(0.12f, 2.4f, 3.2f).Make(b.g, "Partition", M(T.ShellBeam, 0.3f));
                new CarMesh().At(new Vector3(0, WALL_H - 0.4f, -BAY_D + 0.1f)).Box(BAY_W - 1, 0.05f, 0.05f).Make(b.g, "Accent strip", M(look.accent, 0.4f, 0, CarTheme.Hex(look.accent) * 1.6f), false);
                // bay name sign
                string words = id == "rally" ? "RALLY" : id == "super" ? "HYPERCAR" : id == "sedan" ? "SPORTS SALOON" : "VINTAGE";
                new CarMesh().At(new Vector3(0, WALL_H - 1.0f, -BAY_D + 0.06f)).Box(2.4f, 0.75f, 0.03f).Make(b.g, "Sign", M(look.wood ? "#e9dcc0" : "#101114", 0.4f), false);
                var tg = new GameObject("Sign words"); tg.transform.SetParent(b.g, false);
                tg.transform.localPosition = new Vector3(0, WALL_H - 1.0f, -BAY_D + 0.08f);
                tg.transform.localRotation = Quaternion.AngleAxis(180, Vector3.up);
                var tm = tg.AddComponent<TextMesh>(); tm.text = words; tm.font = font; tm.fontSize = 64; tm.characterSize = 0.04f; tm.fontStyle = FontStyle.Bold;
                tm.anchor = TextAnchor.MiddleCenter; tm.color = CarTheme.Hex(look.wood ? "#3b2a1a" : look.accent);
                if (font) tg.GetComponent<MeshRenderer>().sharedMaterial = font.material;
                // the bay's lamp: a spot over the turntable, and its glowing fixture
                var spot = AddLight(Vector3.zero, CarTheme.Hex(look.light), 14, 14, LightType.Spot);
                spot.transform.SetParent(b.g, false); spot.transform.localPosition = new Vector3(0, WALL_H + 0.8f, -4.8f);
                spot.transform.localRotation = Quaternion.LookRotation(new Vector3(0, -5.6f, -0.2f));
                spot.spotAngle = 86; spot.innerSpotAngle = 40;
                new CarMesh().At(new Vector3(0, WALL_H + 0.8f, -4.8f)).Cylinder(0.5f, 0.6f, 0.12f, 20).Make(b.g, "Lamp fixture", M("#202226", 0.4f), false);
                new CarMesh().At(new Vector3(0, WALL_H + 0.73f, -4.8f), Quaternion.AngleAxis(90, Vector3.right)).Disc(0.46f, 20).Make(b.g, "Lamp glow", M(look.light, 0.4f, 0, CarTheme.Hex(look.light) * 2.5f), false);
                // turntable on its lift
                var flat = Quaternion.AngleAxis(-90, Vector3.right);
                new CarMesh().At(new Vector3(0, 0.012f, -5), flat).Ring(2.55f, 2.75f, 48).Make(b.g, "Pit edge", M(T.TurntableRing, 0.6f, 0.6f, null, true), false);
                var ledC = id == "vintage" ? look.accent : T.TurntableLed;
                new CarMesh().At(new Vector3(0, 0.014f, -5), flat).Ring(2.48f, 2.55f, 64).Make(b.g, "LED ring", M(ledC, 0.4f, 0, CarTheme.Hex(ledC) * 2), false);
                b.lift = new GameObject("Lift").transform; b.lift.SetParent(b.g, false); b.lift.localPosition = new Vector3(0, 0, -5);
                new CarMesh().At(new Vector3(0, -0.02f, 0)).Cylinder(2.5f, 2.5f, 0.06f, 64).Make(b.lift, "Turntable", M(look.wood ? look.floor : T.TurntableTop, polish + 0.3f, 0.3f));
                new CarMesh().At(new Vector3(0, -1.05f, 0)).Cylinder(2.48f, 2.48f, 2.0f, 48, false, 1, false).Make(b.lift, "Shaft", M("#15161a", 0.2f, 0, null, true), false);
                b.holder = new GameObject("Car holder").transform; b.holder.SetParent(b.lift, false);
                BuildProps(b);
                // roller door
                var door = new CarMesh();
                door.Paint(CarArt.Lin(T.ShellDoor)).At(new Vector3(0, WALL_H / 2, 0)).Box(BAY_W - 0.4f, WALL_H, 0.04f);
                door.Paint(CarArt.Lin(T.ShellDoorRib));
                for (float y = 0.2f; y < WALL_H; y += 0.3f) door.At(new Vector3(0, y, 0)).Box(BAY_W - 0.42f, 0.05f, 0.07f);
                b.door = door.Make(b.g, "Roller door", CarArt.Lit(Color.white, 0.5f, 0.5f, 0, null, true)).transform;
                b.door.localPosition = new Vector3(0, 0, 0.32f);
                bays.Add(b);
            }
        }

        void BuildProps(Bay b)
        {
            var P = new GameObject("Props").transform; P.SetParent(b.g, false); P.localPosition = new Vector3(0, 0, -(BAY_D - PD));
            var R = CarRng.Make(404 + (uint)b.i * 7);
            Vector3 V(float x, float y, float z) => new Vector3(X(x), y, z);
            void Tyres(float x, float z, int n, float r = 0.34f) { var m = new CarMesh(); for (int k = 0; k < n; k++) m.At(V(x + (float)(R() - 0.5) * 0.05f, 0.12f + k * 0.24f, z), Quaternion.AngleAxis(90, Vector3.right)).Torus(r, 0.12f, 8, 18); m.Make(P, "Tyre stack", M("#151618", 0.05f)); }
            void Workbench(float x, float z, string top)
            {
                new CarMesh().At(V(x, 0.95f, z)).Box(2.2f, 0.08f, 0.8f).Make(P, "Workbench top", M(top, 0.2f));
                var legs = new CarMesh(); foreach (var (a, c) in new[] { (-1, -1), (-1, 1), (1, -1), (1, 1) }) legs.At(V(x + a * 1.0f, 0.47f, z + c * 0.33f)).Cylinder(0.04f, 0.04f, 0.95f, 6);
                legs.Make(P, "Workbench legs", M("#2b2b2b", 0.3f, 0.5f));
                new CarMesh().At(V(x + 0.8f, 1.08f, z)).Box(0.25f, 0.18f, 0.2f).Make(P, "Vice", M("#3a5a8a", 0.4f, 0.4f));
            }
            void Chest(float x, float z, string col)
            {
                new CarMesh().At(V(x, 0.6f, z)).Box(1.1f, 1.0f, 0.55f).Make(P, "Tool chest", M(col, 0.65f, 0.4f));
                var h = new CarMesh(); for (int k = 0; k < 5; k++) h.At(V(x, 0.25f + k * 0.18f, z + 0.29f)).Box(0.7f, 0.02f, 0.02f);
                h.Make(P, "Handles", M("#c9cdd2", 0.85f, 1));
            }
            if (b.id == "rally")
            {
                Tyres(-2.1f, -7.4f, 5); Tyres(-2.1f, -6.6f, 3); Tyres(2.3f, -6.0f, 4);
                for (int k = 0; k < 3; k++) new CarMesh().At(V(2.2f - k * 0.42f, 0.24f, -7.6f)).Box(0.35f, 0.48f, 0.18f).Make(P, "Jerry can", M(k == 1 ? "#2f6fd6" : "#c0322b", 0.5f));
                Workbench(1.3f, -7.7f, "#6b4a2e");
                new CarMesh().At(V(-2.2f, 0.25f, -5.2f)).Cone(0.9f, 0.5f, 12, true).Make(P, "Gravel pile", M("#7d6a52", 0.05f));
                var pod = new CarMesh(); for (int k = 0; k < 4; k++) pod.At(V(1.3f + (k - 1.5f) * 0.28f, 2.3f, -PD + 0.1f), Quaternion.AngleAxis(90, Vector3.right)).Cylinder(0.11f, 0.11f, 0.08f, 16);
                pod.Make(P, "Light pod", M("#fff7e0", 0.5f, 0, CarTheme.Hex("#fff2c0") * 0.4f));
            }
            else if (b.id == "super")
            {
                Chest(2.2f, -7.6f, b.look.accent2);
                var t = new CarMesh(); for (int k = 0; k < 4; k++) t.At(V(-2.3f, 0.6f + k * 0.6f, -6.4f + (k % 2) * 0.1f), Quaternion.AngleAxis(90, Vector3.up)).Torus(0.33f, 0.14f, 8, 20);
                t.Make(P, "Tyres on the rack", M("#121214", 0.1f));
                new CarMesh().At(V(-2.55f, 1.3f, -6.4f)).Box(0.06f, 2.6f, 1.0f).Make(P, "Tyre rack", M("#2a2c30", 0.7f, 0.8f));
                foreach (var sx in new[] { -1f, 1f }) new CarMesh().At(V(sx * 2.7f, 2.0f, -PD + 0.12f)).Box(0.05f, 3.2f, 0.05f).Make(P, "LED strip", M(b.look.accent, 0.4f, 0, CarTheme.Hex(b.look.accent) * 1.8f), false);
            }
            else if (b.id == "sedan")
            {
                Chest(2.2f, -7.6f, "#2b2d31");
                new CarMesh().At(V(-2.3f, 1.5f, -PD + 0.2f)).Box(0.5f, 0.8f, 0.2f).Make(P, "Wall charger", M("#e8ecef", 0.7f));
                new CarMesh().At(V(-2.3f, 1.65f, -PD + 0.31f)).Torus(0.12f, 0.02f, 6, 24).Make(P, "Charger light", M(b.look.accent, 0.4f, 0, CarTheme.Hex(b.look.accent) * 2), false);
                var t = new CarMesh(); for (int k = 0; k < 3; k++) t.At(V(2.3f, 0.45f, -5.6f + k * 0.32f)).Torus(0.33f, 0.13f, 8, 20);
                t.Make(P, "Spare tyres", M("#121214", 0.1f));
            }
            else
            {
                new CarMesh().At(V(0.6f, 2.2f, -PD + 0.05f)).Box(3.2f, 1.6f, 0.03f).Make(P, "Pegboard", M("#b08a5a", 0.1f));
                var tools = new CarMesh(); for (int k = 0; k < 10; k++) tools.At(V(-0.8f + k * 0.3f, 2.25f + (k % 2) * 0.25f, -PD + 0.08f)).Box(0.05f, 0.5f - (k % 3) * 0.1f, 0.02f);
                tools.Make(P, "Tools", M("#2a2a2a", 0.4f, 0.6f));
                Workbench(0.8f, -7.7f, "#5a3b22");
                new CarMesh().At(V(-2.2f, 0.3f, -7.4f)).Box(0.7f, 0.6f, 0.6f).Make(P, "Crate", M("#8a6a42", 0.1f));
                new CarMesh().At(V(-2.2f, 0.66f, -7.4f)).Box(0.5f, 0.12f, 0.42f).Make(P, "Record deck", M("#3a2a1a", 0.6f));
                var vin = new CarMesh(); vin.At(new Vector3(0, 0, 0)).Cylinder(0.17f, 0.17f, 0.01f, 32);
                vin.Paint(CarArt.Lin(b.look.accent2)).At(new Vector3(0, 0.001f, 0)).Cylinder(0.05f, 0.05f, 0.012f, 16);
                b.vinyl = vin.Make(P, "Record", CarArt.Lit(CarTheme.Hex("#ffffff"), 0.75f)).transform;
                b.vinyl.localPosition = V(-2.24f, 0.73f, -7.4f);
                var chair = new CarMesh(); chair.At(new Vector3(0, 0.35f, 0)).Box(0.9f, 0.35f, 0.8f); chair.At(new Vector3(0, 0.75f, -0.35f)).Box(0.9f, 0.8f, 0.2f);
                foreach (var sx in new[] { -1f, 1f }) chair.At(new Vector3(sx * 0.45f, 0.5f, 0)).Box(0.18f, 0.5f, 0.8f);
                var cg = chair.Make(P, "Armchair", M(b.look.accent2, 0.35f));
                cg.transform.localPosition = V(2.1f, 0, -6.6f); cg.transform.localRotation = Quaternion.AngleAxis(0.6f * Mathf.Rad2Deg, Vector3.up);
                string[] cans = { "#a8322b", "#2a5a8a", "#c9a25a", "#3d6a3a" };
                for (int k = 0; k < 4; k++) new CarMesh().At(V(0.2f + k * 0.2f, 1.1f, -7.75f)).Cylinder(0.08f, 0.08f, 0.22f, 12).Make(P, "Oil can", M(cans[k], 0.5f, 0.5f));
                var l = AddLight(Vector3.zero, CarTheme.Hex("#ffb35a"), 6, 2.5f); l.transform.SetParent(P, false); l.transform.localPosition = V(-2.1f, 1.6f, -7.2f);
            }
        }

        void BuildOutside()
        {
            float totalW = BAY_W * CarCatalog.Bays.Length;
            new CarMesh().At(new Vector3(0, -0.06f, 20)).Box(totalW + 30, 0.1f, 40).Make(transform, "Apron", M("#3a3c3e", 0.45f, 0.1f));
            new CarMesh().At(new Vector3(X(110), -0.5f, 10), Quaternion.AngleAxis(-90, Vector3.right)).Plane(200, 200).Make(transform, "Water", M("#0f2633", 0.95f, 0.6f), false);
            var portal = new GameObject("Garage portal").transform; portal.SetParent(transform, false); portal.localPosition = new Vector3(0, 0, 18);
            new CarMesh().At(new Vector3(0, 0.6f, 0)).Torus(4.2f, 0.7f, 8, 28, Mathf.PI, true).Make(portal, "Arch", M(T.PortalStone, 0.1f));
            swirlMat = CarArt.Fx(0, Color.white, 1.06f);
            swirlMat.SetColor("_ColorA", CarTheme.Hex(T.PortalA)); swirlMat.SetColor("_ColorB", CarTheme.Hex(T.PortalB)); swirlMat.SetColor("_ColorC", CarTheme.Hex(T.PortalCore));
            portalSwirl = CarArt.Put(portal, "Swirl", new CarMesh().At(new Vector3(0, 0.6f, 0)).Disc(3.7f, 48, true).ToMesh("Swirl"), swirlMat, false).transform;
            var pl = AddLight(Vector3.zero, CarTheme.Hex(T.PortalA), 30, 6); pl.transform.SetParent(portal, false); pl.transform.localPosition = new Vector3(0, 2.5f, 1);
            foreach (var x in new[] { -14f, 14f })
            {
                new CarMesh().At(new Vector3(x, 2, 9)).Cylinder(0.08f, 0.1f, 4, 8).Make(transform, "Lamp post", M("#222222", 0.3f, 0.5f));
                new CarMesh().At(new Vector3(x, 4, 9)).Sphere(0.18f, 10, 8, Vector3.one).Make(transform, "Lamp", M("#ffd49a", 0.4f, 0, CarTheme.Hex("#ffd49a") * 3), false);
                AddLight(new Vector3(x, 4, 9), CarTheme.Hex("#ffd49a"), 16, 4);
            }
            var stars = new CarMesh().Paint(new Color(0.75f, 0.8f, 1f));
            var R = CarRng.Make(4040);
            for (int k = 0; k < 600; k++)
            {
                double a = R() * Mathf.PI, e = R() * 1.2 + 0.1, d = 300;
                var p = new Vector3((float)(System.Math.Cos(a) * System.Math.Cos(e) * d), (float)(System.Math.Sin(e) * d), (float)(System.Math.Sin(a) * System.Math.Cos(e) * d + 40));
                stars.At(p, Quaternion.LookRotation(-p.normalized)).Disc(0.45f, 4);
            }
            stars.Make(transform, "Stars", CarArt.Lit(Color.black, 0, 0, 0, new Color(0.85f, 0.9f, 1f)), false);
            moon = new GameObject("Moon").AddComponent<Light>();
            moon.transform.SetParent(transform, false);
            moon.type = LightType.Directional; moon.color = CarTheme.Hex("#9fb4e0"); moon.intensity = 0.35f; moon.shadows = LightShadows.Soft;
            moon.transform.rotation = Quaternion.LookRotation(-new Vector3(X(-30), 40, 60).normalized);
            driverSpot = new GameObject("Driver waits here").transform; driverSpot.SetParent(transform, false);
        }

        /// <summary>Lighting for the garage: dusk over the water. Called when entering it.</summary>
        public void ApplyLook(Camera cam)
        {
            RenderSettings.sun = moon;
            RenderSettings.fog = false;
            Color top = CarTheme.Hex(T.SkyTop), mid = CarTheme.Hex(T.SkyMid), low = CarTheme.Hex(T.SkyLow);
            Shader.SetGlobalVector("_CwSkyTop", (Vector4)top.linear); Shader.SetGlobalVector("_CwSkyHor", (Vector4)low.linear);
            float k = 0.6f / Mathf.PI * 1.4f;
            Shader.SetGlobalVector("_CwHemiSky", (Vector4)(CarTheme.Hex("#8aa0c8").linear * k));
            Shader.SetGlobalVector("_CwHemiGround", (Vector4)(CarTheme.Hex("#1a1410").linear * k));
            Shader.SetGlobalFloat("_CwSnowCover", 0);
            Shader.SetGlobalFloat("_CwExposure", 1);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = CarTheme.Hex("#8aa0c8") * k; RenderSettings.ambientEquatorColor = mid * k; RenderSettings.ambientGroundColor = CarTheme.Hex("#1a1410") * k;
            if (cam) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = mid; }
        }

        void PlaceCar(Bay b)
        {
            b.model?.Destroy();
            var spec = b.cars[b.index];
            b.model = CarModel.Build(spec.id, b.holder);
            b.model.root.localRotation = Quaternion.AngleAxis(-0.5f * Mathf.Rad2Deg, Vector3.up);
        }

        public void SwapCar(int dir)
        {
            var b = bays[Current];
            if (b.swapT >= 0 || b.cars.Count < 2) return;
            b.swapT = 0; b.swapDir = dir; b.swapped = false;
            sound?.Play("lift", 0.8f);
        }

        public void SelectBay(int i)
        {
            Current = (i + bays.Count) % bays.Count;
            Save();
            sound?.Play("chime-down", 0.25f);
        }

        public void DriveOut(System.Action<CarSpec> done)
        {
            // Setting off mid-swap: finish the swap now, so the car you asked for is the one that leaves.
            var b = bays[Current];
            if (b.swapT >= 0)
            {
                if (!b.swapped) ShowNext(b);
                b.swapT = -1; b.lift.localPosition = new Vector3(0, 0, -5);
            }
            mode = "door"; onDone = done;
        }

        void ShowNext(Bay b)
        {
            b.swapped = true; b.index = (b.index + b.swapDir + b.cars.Count) % b.cars.Count;
            PlaceCar(b); Save();
        }

        public void Enter()
        {
            mode = "browse"; camInit = false;
            foreach (var b in bays) { b.doorOpen = 0; b.door.localScale = Vector3.one; b.door.localPosition = new Vector3(0, 0, 0.32f); b.lift.localPosition = new Vector3(0, 0, -5); b.holder.localPosition = Vector3.zero; }
        }

        static float EaseInOut(float t) => t < 0.5f ? 2 * t * t : 1 - Mathf.Pow(-2 * t + 2, 2) / 2;

        public void Tick(float dt, CarInput inp, Camera cam)
        {
            swirlMat?.SetFloat("_Intensity", 1.06f);
            var bay = bays[Current];
            foreach (var b in bays) if (b.vinyl) b.vinyl.Rotate(0, dt * 3.5f * Mathf.Rad2Deg, 0);
            if (mode == "browse")
            {
                if (inp.left) SelectBay(Current - 1);
                if (inp.right) SelectBay(Current + 1);
                if (inp.up) SwapCar(-1);
                if (inp.down) SwapCar(1);
            }
            foreach (var b in bays)
            {
                if (b.swapT >= 0)
                {
                    b.swapT += dt;
                    const float D = 0.9f;
                    float y;
                    if (b.swapT < D) y = -1.9f * EaseInOut(b.swapT / D);
                    else
                    {
                        if (!b.swapped) { ShowNext(b); sound?.Play("lift", 0.8f); }
                        y = -1.9f * (1 - EaseInOut(Mathf.Min(1, (b.swapT - D) / D)));
                        if (b.swapT > 2 * D) { y = 0; b.swapT = -1; }
                    }
                    b.lift.localPosition = new Vector3(0, y, -5);
                }
                if (b.model != null && mode == "browse") b.holder.Rotate(0, -dt * (b == bay ? 0.25f : 0.04f) * Mathf.Rad2Deg, 0);
            }
            float bx = BayX(Current);
            Vector3 desired, look;
            if (mode == "browse") { desired = new Vector3(bx + X(1.2f), 1.5f, -0.3f); look = new Vector3(bx + X(-1.6f), 0.6f, -5.2f); }
            else if (mode == "door")
            {
                float yaw = bay.holder.localEulerAngles.y; if (yaw > 180) yaw -= 360;
                bay.holder.localRotation = Quaternion.AngleAxis(yaw * (1 - Mathf.Min(1, dt * 4)), Vector3.up);
                bay.doorOpen = Mathf.Min(1, bay.doorOpen + dt * 0.8f);
                bay.door.localScale = new Vector3(1, 1 - bay.doorOpen * 0.92f, 1);
                bay.door.localPosition = new Vector3(0, WALL_H * bay.doorOpen * 0.92f, 0.32f);
                desired = new Vector3(bx + X(5.5f), 2.4f, 10.5f); look = new Vector3(bx, 1.2f, -1.5f);
                if (bay.doorOpen >= 1) { mode = "out"; driveT = 0; sound?.Play("chime-up", 0.4f); }
            }
            else if (mode == "out")
            {
                driveT += dt;
                float z = Mathf.Pow(Mathf.Max(0, driveT - 0.2f), 2) * 2.6f;
                bay.holder.localPosition = new Vector3(-bx * Mathf.Min(1, z / 21), 0, z);
                foreach (var w in bay.model.wheels) w.spin.Rotate(dt * (1 + z) * 3 * Mathf.Rad2Deg, 0, 0, Space.Self);
                desired = new Vector3(bx + X(4.2f) - Mathf.Min(z, 16) * bx / 30, 1.25f, 4.5f + Mathf.Min(z, 16) * 0.65f);
                look = new Vector3(bay.holder.localPosition.x + bx, 0.9f, -5.0f + z);
                if (-5.0f + z > 17.5f) { mode = "gone"; onDone?.Invoke(CurrentCar); }
            }
            else return;
            float k = Mathf.Min(1, dt * (mode == "browse" ? 3.5f : 2.2f));
            if (!camInit) { camPos = desired; camLook = look; camInit = true; }
            camPos = Vector3.Lerp(camPos, desired, k); camLook = Vector3.Lerp(camLook, look, k);
            if (cam)
            {
                cam.transform.position = transform.TransformPoint(camPos);
                // L / stick right looks right, I / stick up looks up (mirrored layout: right is -x here)
                var target = camLook + new Vector3(X(inp.lookX * 1.6f), -inp.lookY * 1.0f, 0);
                cam.transform.rotation = Quaternion.LookRotation(transform.TransformPoint(target) - cam.transform.position, Vector3.up);
            }
            // the driver waits beside the bay's car
            if (driverSpot) { driverSpot.localPosition = new Vector3(bx + X(2.15f), 0, -7.4f); driverSpot.localRotation = Quaternion.AngleAxis(0.15f * Mathf.Rad2Deg, Vector3.up); }
        }
    }
}
