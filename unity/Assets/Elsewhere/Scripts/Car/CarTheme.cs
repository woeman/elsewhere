using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere.Car
{
    /// <summary>One season's full look: sky, light, fog, ground, trees, water and the weather that falls.</summary>
    public class SeasonLook
    {
        public string skyTop, skyHorizon, sunGlow;
        public string fog; public float fogNear, fogFar;
        public string sun; public float sunIntensity, sunElev, sunAzim;
        public string hemiSky, hemiGround; public float hemiIntensity;
        public string grass, grass2, moor, heather, forest, rock, chalk, sand, verge, flowers; public float flowerAmount;
        public float snowLine, snowAmount;
        public string pine, birch, oak, rowan, blossom; public float leaf;
        public string waterDeep, waterShallow, waterLoch;
        public string weather;
        public float exposure;
    }

    /// <summary>An original car's shape and colours (art.js CARS). The builder lofts a body from these:
    /// top is the side silhouette (u from tail 0 to nose 1, height in metres), hw the half width along the
    /// length, and the cabin's glasshouse runs from u0 to u1 with the roof from r0 to r1.</summary>
    public class CarLook
    {
        public float length, width, wheelR, wheelW, ride, wheelbase;
        public float[,] top, hw;
        public float cu0, cu1, cr0, cr1, roof, roofW;
        public string body, accent, stripe, wheel, trim, glass;
        public string livery = "plain", number;
        public bool glassRoof;
        public HashSet<string> extras = new HashSet<string>();

        public static float Interp(float[,] keys, float u)
        {
            int n = keys.GetLength(0);
            if (u <= keys[0, 0]) return keys[0, 1];
            for (int k = 1; k < n; k++)
                if (u <= keys[k, 0])
                {
                    float u0 = keys[k - 1, 0], v0 = keys[k - 1, 1], u1 = keys[k, 0], v1 = keys[k, 1];
                    float t = (u - u0) / (u1 - u0), s = (1 - Mathf.Cos(t * Mathf.PI)) / 2;
                    return v0 + (v1 - v0) * s;
                }
            return keys[n - 1, 1];
        }
        public float TopAt(float u) => Interp(top, u);
        public float HwAt(float u) => Interp(hw, u);
        public float Track => HwAt(0.5f) - wheelW * 0.38f;
    }

    public class BayLook
    {
        public string floor, wall, accent, accent2, light, mud;
        public float mudAmount, polish = -1; public bool wood;
        public string[] props;
    }

    /// <summary>
    /// Every colour, palette, livery, car body shape and garage look for the Braes, ported from the web
    /// preview's art.js. Mechanics never hard-code a colour: to try a new art direction (ChatGPT's job), make
    /// another CarTheme and set Current before the world builds. Names and words live here too (words.js):
    /// no real car brands anywhere, every car is an original design with an invented name.
    /// </summary>
    public class CarTheme
    {
        public static CarTheme Current = Braes();

        public SeasonLook[] Seasons;
        public string SnowColor = "#f4f7fb", SnowShadow = "#c9d6ea";
        // roads
        public string TarmacBase = "#45474a", TarmacEdge = "#e8e6df", TarmacCentre = "#ecebe4", TarmacWinter = "#c9cfd8";
        public string GravelBase = "#8a7356", GravelRuts = "#6b563f", GravelStones = "#a99579", GravelWinter = "#b9b2a8";
        public string WallStone = "#9a968a", Posts = "#e9e6dc";
        // props
        public string Rock = "#7b7a74", CastleStone = "#6e6a63", CastleRoof = "#3d3f45", CastleWindow = "#f7c46a";
        public string CottageWall = "#ecebe4", CottageRoof = "#3a3c42", CottageDoor = "#8b2d2a";
        public string LighthouseWhite = "#f1efe8", LighthouseRed = "#c0322b", Lamp = "#fff0b0", StandingStone = "#6f6e6a";
        public string SheepWool = "#efece4", SheepFace = "#2a2624", CooCoat = "#b0662e", CooHorns = "#e8dcc0", CooFringe = "#8a4a20";
        public string SignBoard = "#f2c014", SignInk = "#1b1b1b", SignPost = "#9a9a9a";
        public string TrapPole = "#d8d8d8", TrapHead = "#2b2b2b", TrapLamp = "#ff4b3a";
        public string PortalStone = "#5c5a64", PortalA = "#7cf3ff", PortalB = "#b06bff", PortalCore = "#0b1030";
        public string Trunk = "#4b3a2a", BirchTrunk = "#e8e4da";
        // garage
        public string ShellWall = "#2b2d31", ShellBeam = "#1d1f22", ShellRoof = "#18191c", ShellLight = "#fff2d8", ShellDoor = "#3a3d42", ShellDoorRib = "#4b4f55";
        public string SkyTop = "#0b1020", SkyMid = "#23304f", SkyLow = "#7a6272";
        public string ShedWood = "#5a4532", ShedRope = "#b49a6a", ShedBoat = "#6e3b2a", ShedWater = "#1d3a46";
        public string TurntableRing = "#3a3d42", TurntableTop = "#55595f", TurntableLed = "#9fd8ff";
        public Dictionary<string, BayLook> Bays;
        // cars
        public Dictionary<string, CarLook> Cars;
        public string Tyre = "#16171a", Brake = "#d33a2b", Disc = "#77797d", Grille = "#0d0e10", Head = "#fffbe8", Tail = "#d0141a", Plate = "#f4f1e6", Chrome = "#d9dde2", Interior = "#151619";

        // ---- Words (proposed names for Will to pick) ----
        public string Activity = "a hoon on the Braes";
        public string[] Rotating = { "a hoon on the Braes", "a tear on the Fells", "a run on the Strath" };
        public string World = "the Braes";
        public string Tagline = "Highland roads, chalk cliffs, four seasons. Drive and the year turns.";
        public string[] SeasonNames = { "Spring", "Summer", "Autumn", "Winter" };
        public Dictionary<string, (string name, string blurb)> Classes = new Dictionary<string, (string, string)>
        {
            { "rally", ("Rally", "All-wheel drive, long travel, at home on gravel and mud.") },
            { "super", ("Hypercar", "Absurd power, wings and downforce. Tarmac only, really.") },
            { "sedan", ("Sports saloon", "Four doors, fast, planted. The all-weather all-rounder.") },
            { "vintage", ("Vintage", "Chrome, leather and torque. British GTs and big muscle.") },
        };
        public (string name, float x, float z)[] Places =
        {
            ("Loch Ruadh", -40, -150), ("Bealach na Gaoithe pass", 420, -830), ("The White Cliffs", 60, 900),
            ("Caisteal Dubh", 120, -150), ("Coille Mhor forest stage", -980, -40), ("The moor road", 960, 120), ("Gull Head light", 850, 838),
        };

        public static Color Hex(string hex)
        {
            if (hex.Length == 4) hex = "#" + hex[1] + hex[1] + hex[2] + hex[2] + hex[3] + hex[3];
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }

        static float[,] K(params float[] v)
        {
            var a = new float[v.Length / 2, 2];
            for (int i = 0; i < v.Length / 2; i++) { a[i, 0] = v[i * 2]; a[i, 1] = v[i * 2 + 1]; }
            return a;
        }

        static CarLook Car(float length, float width, float wheelR, float wheelW, float ride, float wb, float[,] top, float[,] hw,
            float u0, float u1, float r0, float r1, float roof, float roofW, string body, string accent, string stripe, string wheel, string trim, string glass,
            string livery, string number, params string[] extras)
            => new CarLook
            {
                length = length, width = width, wheelR = wheelR, wheelW = wheelW, ride = ride, wheelbase = wb, top = top, hw = hw,
                cu0 = u0, cu1 = u1, cr0 = r0, cr1 = r1, roof = roof, roofW = roofW,
                body = body, accent = accent, stripe = stripe, wheel = wheel, trim = trim, glass = glass,
                livery = livery, number = number, extras = new HashSet<string>(extras),
            };

        public static CarTheme Braes()
        {
            var t = new CarTheme();
            t.Seasons = new[]
            {
                new SeasonLook { // Spring: fresh greens, yellow gorse, cold bright light
                    skyTop = "#5d8fd0", skyHorizon = "#cfe0ee", sunGlow = "#fff4d8", fog = "#c9d9e4", fogNear = 260, fogFar = 2300,
                    sun = "#fff3dc", sunIntensity = 2.6f, sunElev = 0.62f, sunAzim = 2.4f, hemiSky = "#cfe3ff", hemiGround = "#5d6b45", hemiIntensity = 1.05f,
                    grass = "#6f9a3c", grass2 = "#8fb04a", moor = "#7d8a4a", heather = "#86704f", forest = "#4c5f2a", rock = "#7b7a74", chalk = "#ece9df", sand = "#d8cfae", verge = "#9cbf4f",
                    flowers = "#f2d23a", flowerAmount = 0.55f, snowLine = 320, snowAmount = 0.6f,
                    pine = "#2e4a2c", birch = "#9cc25a", oak = "#7fae45", rowan = "#8bbf55", blossom = "#f3d6dc", leaf = 0.85f,
                    waterDeep = "#1f4a63", waterShallow = "#4f8ea0", waterLoch = "#2a4a4f", weather = "blossom", exposure = 1.0f },
                new SeasonLook { // Summer: deep greens, purple heather on the moor, warm haze
                    skyTop = "#3f7fd6", skyHorizon = "#d9e7f0", sunGlow = "#fff0c8", fog = "#cfdde6", fogNear = 320, fogFar = 2600,
                    sun = "#fff1d2", sunIntensity = 3.0f, sunElev = 0.85f, sunAzim = 2.0f, hemiSky = "#d6e8ff", hemiGround = "#55663a", hemiIntensity = 1.1f,
                    grass = "#55832f", grass2 = "#6f9838", moor = "#6b7140", heather = "#8a4f86", forest = "#3a5223", rock = "#827f77", chalk = "#f2efe6", sand = "#e0d6b2", verge = "#7aa43e",
                    flowers = "#b65ab0", flowerAmount = 0.75f, snowLine = 2000, snowAmount = 0f,
                    pine = "#284526", birch = "#6f9e3c", oak = "#4f7f2c", rowan = "#5d8d33", blossom = "#4f7f2c", leaf = 1.0f,
                    waterDeep = "#1b4f6e", waterShallow = "#4fa0b0", waterLoch = "#233f44", weather = "none", exposure = 1.0f },
                new SeasonLook { // Autumn: bracken rust, golden birch, red rowan, low amber sun
                    skyTop = "#5a76a6", skyHorizon = "#ead2b0", sunGlow = "#ffc98a", fog = "#d8c4a8", fogNear = 200, fogFar = 1900,
                    sun = "#ffcf96", sunIntensity = 2.5f, sunElev = 0.32f, sunAzim = 1.6f, hemiSky = "#e6d3c0", hemiGround = "#6a4a2a", hemiIntensity = 0.95f,
                    grass = "#7f8a3a", grass2 = "#a07a35", moor = "#9a5f2c", heather = "#6e4a3a", forest = "#5a4426", rock = "#77716a", chalk = "#e8e2d4", sand = "#d2c3a0", verge = "#a3953f",
                    flowers = "#c4562a", flowerAmount = 0.5f, snowLine = 330, snowAmount = 0.55f,
                    pine = "#2b4229", birch = "#e0ad2e", oak = "#c06a24", rowan = "#b3321f", blossom = "#c06a24", leaf = 0.8f,
                    waterDeep = "#26414f", waterShallow = "#5d7f85", waterLoch = "#2c3a3a", weather = "leaves", exposure = 1.0f },
                new SeasonLook { // Winter: snow to the shore, blue shadows, pink low sun
                    skyTop = "#6c86ad", skyHorizon = "#e9e3e6", sunGlow = "#ffd9c2", fog = "#dfe3ea", fogNear = 140, fogFar = 1500,
                    sun = "#ffe2cc", sunIntensity = 2.2f, sunElev = 0.22f, sunAzim = 1.3f, hemiSky = "#dfe9ff", hemiGround = "#8d96a6", hemiIntensity = 1.15f,
                    grass = "#7a8064", grass2 = "#8a8a6a", moor = "#7c6f5c", heather = "#6a5a50", forest = "#4a4a3a", rock = "#6f7078", chalk = "#e6e6e6", sand = "#c9c6bb", verge = "#9a9a86",
                    flowers = "#ffffff", flowerAmount = 0f, snowLine = -40, snowAmount = 0.92f,
                    pine = "#27392f", birch = "#8a7f70", oak = "#6a5a4a", rowan = "#7a4a3a", blossom = "#6a5a4a", leaf = 0f,
                    waterDeep = "#2a3e52", waterShallow = "#7d97a6", waterLoch = "#3d4d58", weather = "snow", exposure = 1.05f },
            };
            t.Bays = new Dictionary<string, BayLook>
            {
                { "rally", new BayLook { floor = "#5b5249", mud = "#4a3a2a", mudAmount = 0.75f, wall = "#3e3a35", accent = "#2f6fd6", accent2 = "#f2c014", light = "#ffe8c4", props = new[] { "tyreStack", "jerryCans", "workbench", "lightPod", "gravelPile" } } },
                { "super", new BayLook { floor = "#8d9196", polish = 0.12f, wall = "#1a1b1e", accent = "#e8edf5", accent2 = "#ff3b2f", light = "#f2f6ff", props = new[] { "ledRing", "toolChest", "tyreRack" } } },
                { "sedan", new BayLook { floor = "#6f7276", polish = 0.35f, wall = "#25282c", accent = "#47c3a8", accent2 = "#d7dbe0", light = "#eef3ff", props = new[] { "charger", "toolChest", "tyreRack" } } },
                { "vintage", new BayLook { floor = "#6b4a2e", wood = true, wall = "#4a3a2c", accent = "#c9a25a", accent2 = "#8a2b22", light = "#ffd49a", props = new[] { "pegboard", "recordPlayer", "workbench", "oilCans", "armchair" } } },
            };
            t.Cars = new Dictionary<string, CarLook>
            {
                // ---- Rally bay ----
                { "kestrel", Car(4.45f, 1.80f, 0.34f, 0.24f, 0.26f, 2.62f, K(0, 0.95f, 0.08f, 1.02f, 0.3f, 1.0f, 0.72f, 0.98f, 0.92f, 0.86f, 1, 0.62f), K(0, 0.78f, 0.1f, 0.88f, 0.5f, 0.9f, 0.9f, 0.86f, 1, 0.7f),
                    0.2f, 0.68f, 0.28f, 0.55f, 1.45f, 0.72f, "#1f43a8", "#f2c014", "#f2c014", "#d8b040", "#111", "#1a2230", "rally", "7", "bigWing", "roofScoop", "mudflaps", "lightPod", "flares", "hoodScoop") },
                { "moss", Car(4.0f, 1.76f, 0.33f, 0.23f, 0.27f, 2.5f, K(0, 1.05f, 0.06f, 1.1f, 0.25f, 1.06f, 0.75f, 0.98f, 0.92f, 0.85f, 1, 0.62f), K(0, 0.8f, 0.12f, 0.87f, 0.5f, 0.88f, 0.88f, 0.85f, 1, 0.72f),
                    0.06f, 0.66f, 0.08f, 0.52f, 1.48f, 0.74f, "#f1efe8", "#d93a2b", "#1f7a4a", "#f1efe8", "#111", "#1a2230", "rally", "22", "roofWing", "mudflaps", "lightPod", "flares") },
                { "taiga", Car(4.2f, 1.84f, 0.35f, 0.26f, 0.25f, 2.48f, K(0, 1.02f, 0.12f, 1.06f, 0.3f, 1.0f, 0.7f, 0.92f, 0.95f, 0.72f, 1, 0.58f), K(0, 0.86f, 0.15f, 0.92f, 0.5f, 0.9f, 0.85f, 0.9f, 1, 0.76f),
                    0.3f, 0.68f, 0.36f, 0.56f, 1.36f, 0.7f, "#e9672a", "#1b1b1b", "#f1efe8", "#f1efe8", "#111", "#1a2230", "rally", "4", "tableWing", "mudflaps", "lightPod", "flares", "louvres") },
                // ---- Hypercar bay ----
                { "vesper", Car(4.8f, 2.05f, 0.36f, 0.32f, 0.11f, 2.72f, K(0, 0.98f, 0.06f, 1.02f, 0.3f, 1.0f, 0.55f, 0.9f, 0.85f, 0.7f, 1, 0.42f), K(0, 0.92f, 0.12f, 1.02f, 0.45f, 0.98f, 0.85f, 0.98f, 1, 0.82f),
                    0.36f, 0.78f, 0.44f, 0.6f, 1.13f, 0.56f, "#8bd12a", "#111214", "#111214", "#1b1c1f", "#0e0e10", "#0d1118", "twoTone", null, "bigWing", "sideIntakes", "diffuser", "louvres") },
                { "rosso", Car(4.7f, 1.98f, 0.36f, 0.3f, 0.12f, 2.72f, K(0, 0.98f, 0.08f, 1.04f, 0.22f, 1.0f, 0.45f, 0.92f, 0.85f, 0.82f, 1, 0.5f), K(0, 0.88f, 0.15f, 0.99f, 0.5f, 0.94f, 0.8f, 0.98f, 1, 0.78f),
                    0.22f, 0.62f, 0.3f, 0.48f, 1.18f, 0.6f, "#c4161c", "#f1efe8", "#f1efe8", "#c9c9c9", "#111", "#0d1118", "plain", null, "duckTail", "sideIntakes", "diffuser", "quadExhaust") },
                { "corvo", Car(4.65f, 2.0f, 0.36f, 0.31f, 0.1f, 2.68f, K(0, 1.0f, 0.1f, 1.0f, 0.35f, 0.98f, 0.6f, 0.86f, 0.88f, 0.66f, 1, 0.4f), K(0, 0.9f, 0.12f, 1.0f, 0.4f, 0.96f, 0.8f, 0.98f, 1, 0.8f),
                    0.32f, 0.8f, 0.4f, 0.62f, 1.12f, 0.55f, "#ff8a1e", "#1b1c1f", "#1b1c1f", "#2a2b2f", "#0e0e10", "#0d1118", "sideStripe", null, "activeWing", "sideIntakes", "diffuser", "roofSnorkel") },
                // ---- Sports saloon bay ----
                { "halden", Car(4.85f, 1.87f, 0.35f, 0.26f, 0.15f, 2.9f, K(0, 1.0f, 0.08f, 1.04f, 0.3f, 1.02f, 0.72f, 0.96f, 0.92f, 0.84f, 1, 0.62f), K(0, 0.82f, 0.12f, 0.92f, 0.5f, 0.93f, 0.88f, 0.9f, 1, 0.72f),
                    0.1f, 0.68f, 0.3f, 0.55f, 1.4f, 0.7f, "#7a1622", "#1b1c1f", "#1b1c1f", "#2b2d31", "#111", "#0f141c", "plain", null, "lipSpoiler", "quadExhaust", "diffuser") },
                { "volta", Car(4.72f, 1.85f, 0.35f, 0.25f, 0.15f, 2.88f, K(0, 1.0f, 0.08f, 1.05f, 0.28f, 1.04f, 0.7f, 0.95f, 0.93f, 0.8f, 1, 0.6f), K(0, 0.8f, 0.12f, 0.9f, 0.5f, 0.92f, 0.88f, 0.9f, 1, 0.74f),
                    0.12f, 0.7f, 0.3f, 0.6f, 1.42f, 0.72f, "#eef0f2", "#16181b", "#16181b", "#9ea3aa", "#16181b", "#0f141c", "plain", null, "lipSpoiler", "aeroWheels", "noGrille") },
                { "ardent", Car(4.7f, 1.9f, 0.35f, 0.28f, 0.14f, 2.86f, K(0, 1.02f, 0.08f, 1.08f, 0.26f, 1.06f, 0.72f, 0.98f, 0.93f, 0.86f, 1, 0.66f), K(0, 0.84f, 0.12f, 0.94f, 0.5f, 0.92f, 0.88f, 0.94f, 1, 0.76f),
                    0.16f, 0.67f, 0.28f, 0.52f, 1.42f, 0.72f, "#2a5fd1", "#1b1c1f", "#1b1c1f", "#1f2023", "#111", "#0f141c", "plain", null, "lipSpoiler", "flares", "quadExhaust", "hoodVents") },
                // ---- Vintage bay ----
                { "brackley", Car(3.95f, 1.55f, 0.32f, 0.17f, 0.18f, 2.32f, K(0, 0.82f, 0.06f, 0.86f, 0.3f, 0.86f, 0.7f, 0.82f, 0.93f, 0.76f, 1, 0.6f), K(0, 0.68f, 0.1f, 0.76f, 0.5f, 0.77f, 0.9f, 0.74f, 1, 0.6f),
                    0.12f, 0.6f, 0.18f, 0.45f, 1.27f, 0.76f, "#1f4d33", "#d8d4c8", "#d8d4c8", "#d0d3d6", "#cfd3d6", "#1a2230", "plain", null, "chromeBumpers", "roundLights", "wireWheels") },
                { "thunder", Car(4.9f, 1.92f, 0.36f, 0.29f, 0.17f, 2.9f, K(0, 0.98f, 0.05f, 1.0f, 0.25f, 0.98f, 0.62f, 0.98f, 0.95f, 0.94f, 1, 0.82f), K(0, 0.88f, 0.1f, 0.95f, 0.5f, 0.94f, 0.9f, 0.93f, 1, 0.84f),
                    0.12f, 0.6f, 0.3f, 0.48f, 1.33f, 0.74f, "#16171a", "#f1efe8", "#f1efe8", "#c9cbcf", "#c9cbcf", "#1a2230", "stripes", null, "hoodScoop", "duckTail", "chromeBumpers", "sidePipes") },
                { "comet", Car(4.65f, 1.82f, 0.35f, 0.26f, 0.17f, 2.75f, K(0, 0.95f, 0.05f, 0.98f, 0.22f, 0.96f, 0.62f, 0.95f, 0.94f, 0.9f, 1, 0.76f), K(0, 0.84f, 0.1f, 0.9f, 0.5f, 0.9f, 0.9f, 0.88f, 1, 0.78f),
                    0.08f, 0.6f, 0.3f, 0.5f, 1.3f, 0.74f, "#23402e", "#c9cbcf", "#c9cbcf", "#c9cbcf", "#c9cbcf", "#1a2230", "plain", null, "chromeBumpers", "roundLights", "duckTail", "hoodScoop") },
            };
            t.Cars["volta"].glassRoof = true;
            return t;
        }
    }
}
