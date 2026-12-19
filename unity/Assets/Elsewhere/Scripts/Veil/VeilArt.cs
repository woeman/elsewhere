using UnityEngine;

namespace Elsewhere.Veil
{
    /// <summary>
    /// ART and naming for "a burn through the Veil" (preview/space-ascent/art.js). Everything an art pass
    /// (ChatGPT's) is likely to change lives here: names, captions, colours, sizes. The sky shader keeps its
    /// own copy of the nebulas and the Milky Way (VeilSky.shader), and the planet and sea take their colours
    /// from here at start-up.
    /// </summary>
    public static class VeilArt
    {
        public const string Activity = "a burn through the Veil";
        public const string World = "the Veil";
        public const string Ship = "the Rebethan";
        public const string Tagline = "Lift off from the quarters, skim the sea, and climb through the cloud deck to the edge of space.";
        public const string ShipCredit = "Rustwave Courier by Bitslayer on Meshy (CC0). A drawn stand-in until the model file is added.";

        // World scale, in metres. The planet is small on purpose so the climb to orbit takes under a minute.
        public const float PlanetRadius = 30000, CloudBase = 1500, CloudTop = 2300, Ozone = 9000, VeilAlt = 14000;

        public struct TimeOfDay { public string name; public float elev, azim; }
        public static readonly TimeOfDay[] Times =
        {
            new TimeOfDay { name = "Golden hour", elev = 2.5f, azim = 200 },
            new TimeOfDay { name = "High noon", elev = 62, azim = 170 },
            new TimeOfDay { name = "Dusk", elev = -2.5f, azim = 205 },
            new TimeOfDay { name = "Night", elev = -40, azim = 240 },
        };

        public static readonly Vector3 SeaDeep = new Vector3(0.004f, 0.03f, 0.05f), SeaShallow = new Vector3(0.02f, 0.16f, 0.17f);
        public static readonly Vector3 Sand = new Vector3(0.62f, 0.52f, 0.36f), Grass = new Vector3(0.16f, 0.24f, 0.09f),
            Rock = new Vector3(0.24f, 0.21f, 0.19f), Snow = new Vector3(0.85f, 0.86f, 0.9f);
        public static readonly Vector3 CityLights = new Vector3(1.0f, 0.62f, 0.28f);
        public static readonly Color AuroraA = new Color(0.15f, 1.0f, 0.55f), AuroraB = new Color(0.6f, 0.25f, 1.0f);

        // The ringed giant that hangs in the sky.
        public static readonly Vector3 GiantDir = new Vector3(-0.45f, 0.42f, -0.79f);
        public const float GiantDistance = 1.6e7f, GiantRadius = 1.5e6f;
        public static readonly Vector3[] GiantBands = { new Vector3(0.82f, 0.62f, 0.42f), new Vector3(0.55f, 0.36f, 0.25f), new Vector3(0.92f, 0.84f, 0.7f) };

        public const string HullBase = "#8c4a2b", HullRust = "#4f2617", HullPaint = "#c9b08a", HullTrim = "#3fc2b0", Canopy = "#7fe8ff";
        public static readonly Color FlameCore = new Color(0.75f, 0.92f, 1.0f), FlameEdge = new Color(1.0f, 0.55f, 0.2f);

        public struct Layer { public float alt; public string name, say; }
        public static readonly Layer[] Layers =
        {
            new Layer { alt = -1e9f, name = "The launch pad, by the quarters" },
            new Layer { alt = 40, name = "Low over the sea" },
            new Layer { alt = 1500, name = "The cloud deck", say = "Into the cloud deck" },
            new Layer { alt = 2300, name = "Above the clouds", say = "Above the clouds" },
            new Layer { alt = 5500, name = "Stratosphere", say = "The sky deepens" },
            new Layer { alt = 8500, name = "The ozone layer", say = "Through the ozone layer" },
            new Layer { alt = 9500, name = "The thin blue", say = "The thin blue" },
            new Layer { alt = 14000, name = "The Veil", say = "The Veil, edge of space" },
            new Layer { alt = 30000, name = "Open space", say = "Look back (hold B)" },
        };

        public static Color Hex(string h) => Elsewhere.Car.CarTheme.Hex(h);
    }
}
