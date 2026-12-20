using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere.Skate
{
    /// <summary>Colours for one planet (hex, sRGB, as in the web theme).</summary>
    public class PlanetLook
    {
        public string[] ground; public string low, ramp, rampEdge, bowl, bowlDeep, pad, props, accent, snake;
    }

    /// <summary>A board on the rack: deck colour, two graphic colours, a motif and the wheels.</summary>
    public class BoardRecipe
    {
        public string name, deck, a, b, motif, wheels;
        public BoardRecipe(string name, string deck, string a, string b, string motif, string wheels)
        { this.name = name; this.deck = deck; this.a = a; this.b = b; this.motif = motif; this.wheels = wheels; }
    }

    /// <summary>
    /// The skate planets' look, data only: every colour and glow, the sky, the black hole, the aurora, the
    /// boards and the titles. Same values as the web preview's theme.js ("Black Gyre Nocturne"), so
    /// ChatGPT can restyle either one. To try another look, make a new SkateTheme (or change the fields)
    /// and set SkateTheme.Current before the Orrery opens. No game logic reads this; only SkateArt does.
    /// House rule for Elsewhere: psychedelic low-poly dark fantasy. No cubes, voxels, blocky terrain or
    /// pixel textures.
    /// </summary>
    public class SkateTheme
    {
        static SkateTheme current;
        public static SkateTheme Current { get => current ?? (current = new SkateTheme()); set => current = value; }

        public string Name = "Black Gyre Nocturne";
        /// <summary>Rotating activity names, one picked per visit (Will's, from the call; not picked yet).</summary>
        public string[] Titles = { "a sesh on the Orrery", "a roll on the Drift", "a grind on the Vault" };

        // Sky
        public string SkyBase = "#010005", HorizonGlow = "#12041f", MilkyCore = "#ffd9a8", MilkyA = "#7a46ff", MilkyB = "#ff4fc8";
        public Vector3 MilkyNormal = new Vector3(0.32f, 0.88f, 0.35f);
        public float MilkyWidth = 0.2f;
        public string[] Nebulae = { "#3a0b6e", "#0b3f6e", "#6e0b4a" };
        public int StarCount = 7000;
        public string[] StarColours = { "#ffffff", "#cfe0ff", "#ffe2bd", "#ffc2f2", "#b7fff4" };
        public string ConstellationColour = "#8ef0ff"; public float ConstellationOpacity = 0.32f;
        /// <summary>Elsewhere constellations (names are placeholders for Will or ChatGPT).</summary>
        public string[] Constellations = { "The Hooded Warlock", "The Faceless Knight", "The Longship", "The Hen of Haven", "The Bell", "The Drowned Crown", "The Skater", "The Coffin Coach", "The Lantern" };

        // Black hole
        public float Horizon = 60, DiskInner = 78, DiskOuter = 265, DiskTilt = 24, DiskSpin = 0.35f;
        public string Hot = "#fff4dc", Mid = "#ff8a3c", Cool = "#b02cff", Edge = "#3b0f8a", PhotonRing = "#ffe3b0", Halo = "#6a3cff";
        public string HoleLight = "#ffd6d0"; public float HoleLightIntensity = 0.95f;

        // Aurora
        public string[] Aurora = { "#2dffa8", "#3fc8ff", "#ff3fd2" };
        public float AuroraHeight = 0.55f, AuroraRing = 0.62f, AuroraStrength = 0.85f;

        // Light
        public string AmbientSky = "#7a5ac8", AmbientGround = "#1c0c2a"; public float AmbientIntensity = 0.8f;
        public string Starlight = "#8fb0ff"; public float StarlightIntensity = 0.38f;

        // Rider stand-in (used only if The Commuter's model is missing)
        public string Cloak = "#3a1450", CloakTrim = "#e7b4ff", Hood = "#24092f", RiderGlow = "#8ef0ff", Lantern = "#9ffcff";

        // Effects
        public string Trail = "#8ef0ff", PopRing = "#ffd27a", LandRing = "#ffe9a8", BailText = "#ff3a5c", Tether = "#8ef0ff";
        public string GyreReady = "#7dfcff", GyreIdle = "#c27bff", GrindSpark = "#ffd27a", OrbitLines = "#b98cff"; public float OrbitOpacity = 0.08f;

        public Dictionary<string, PlanetLook> Planets = new Dictionary<string, PlanetLook>
        {
            ["ossuary"] = new PlanetLook { ground = new[] { "#cdbfa6", "#a99579", "#7d6a58" }, low = "#3b2a33", ramp = "#efe5d2", rampEdge = "#ff4f8b", bowl = "#e3d6bd", bowlDeep = "#9fd8d2", pad = "#d7c9b2", props = "ossuary", accent = "#ff4f8b" },
            ["vesper"] = new PlanetLook { ground = new[] { "#3d3557", "#2b2442", "#1d1830" }, low = "#120e1f", ramp = "#8f86b8", rampEdge = "#ffcf6a", bowl = "#7c74a6", bowlDeep = "#2ee0d1", pad = "#5c5385", props = "vesper", accent = "#ffcf6a" },
            ["prism"] = new PlanetLook { ground = new[] { "#1b5a6e", "#12384f", "#0b2236" }, low = "#071423", ramp = "#7ff6ff", rampEdge = "#ff5cf0", bowl = "#8fe9ff", bowlDeep = "#c65cff", pad = "#2a7d93", props = "prism", accent = "#ff5cf0" },
            ["cinder"] = new PlanetLook { ground = new[] { "#2a1a1e", "#1c1014", "#3b1712" }, low = "#0d0608", ramp = "#5a3a3a", rampEdge = "#ff6a1a", bowl = "#4a2e2e", bowlDeep = "#ff3d00", pad = "#3a2526", props = "cinder", accent = "#ff6a1a", snake = "#ff5a1f" },
            ["hush"] = new PlanetLook { ground = new[] { "#c8d6f0", "#9fb3d8", "#6f84b0" }, low = "#2b3458", ramp = "#eef5ff", rampEdge = "#7dfcff", bowl = "#d9e6ff", bowlDeep = "#6a7dff", pad = "#b8c8ea", props = "hush", accent = "#7dfcff" },
        };

        /// <summary>The boards on the rack. New boards are just new entries.</summary>
        public BoardRecipe[] Boards =
        {
            new BoardRecipe("Black Gyre", "#140a1f", "#ff4fc8", "#7a46ff", "spiral", "#ffd27a"),
            new BoardRecipe("Bone Choir", "#efe5d2", "#2b1a22", "#ff4f8b", "ribs", "#f5f0e6"),
            new BoardRecipe("Vesper Bell", "#2b2442", "#ffcf6a", "#8f86b8", "bell", "#ffcf6a"),
            new BoardRecipe("Prism Eel", "#0b2236", "#7ff6ff", "#ff5cf0", "waves", "#7ff6ff"),
            new BoardRecipe("Cinder Saint", "#1c1014", "#ff6a1a", "#ffd27a", "flame", "#ff6a1a"),
            new BoardRecipe("Long Hush", "#c8d6f0", "#2b3458", "#7dfcff", "stars", "#eef5ff"),
            new BoardRecipe("Faceless", "#2a2a2e", "#c9c9d4", "#55556a", "visor", "#c9c9d4"),
            new BoardRecipe("Hen of Haven", "#f2c14e", "#a3271c", "#2b1a12", "feather", "#a3271c"),
            new BoardRecipe("Drowned Crown", "#0f3b3a", "#d9b45a", "#5fe0c8", "crown", "#d9b45a"),
            new BoardRecipe("Moth Lantern", "#3b2a12", "#ffe9a8", "#9a6bff", "moth", "#ffe9a8"),
            new BoardRecipe("Acid Orrery", "#16002b", "#b6ff3b", "#ff3bd4", "orbits", "#b6ff3b"),
            new BoardRecipe("Funeral Express", "#101010", "#9fd8d2", "#5a1f6b", "rails", "#9fd8d2"),
        };

        // The board shed on Haven Isle
        public string ShedWood = "#3a2618", ShedWoodDark = "#22150d", ShedLantern = "#ffb766", PortalA = "#7a46ff", PortalB = "#8ef0ff", PortalC = "#ff4fc8";

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }
    }
}
