using System;
using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// The Wend's look and words, read from Resources/Wend/wend-art.json and wend-lines.json. Those
    /// files are written from the web prototype's art.js and lines.js (prototypes/wend/tools/
    /// export-for-unity.mjs), so ChatGPT or anyone restyling the Wend changes one file and both the
    /// web preview and Unity follow. Nothing here decides how the Wend plays.
    /// </summary>
    public static class WendArt
    {
        [Serializable] public class Look { public float selfLight = 0.32f, seaSelfLight = 0.3f; }
        [Serializable] public class Sea
        {
            public string id = "wend", verb = "A rove", name = "the Wend", blurb = "An endless sea that bends wherever it likes.";
            public string skyTop = "#0b0620", skyMid = "#3a1352", skyHorizon = "#ff6a9a", skyBand = "#3ff2e0", fog = "#4a1c5c";
            public float fogDensity = 0.0042f;
            public string waterDeep = "#10406a", waterShallow = "#23a6b0", waterCrest = "#9ffcff", waterGlow = "#4a1a8a", foam = "#f2e9ff";
            public string sun = "#ff9ad6"; public float sunIntensity = 1.4f;
            public string ambient = "#5a3a8a"; public float ambientIntensity = 0.9f;
            public string moon = "#ffe6b0", moon2 = "#7ff6ff";
            public string[] aurora = { "#3ff2e0", "#ff4fd8", "#8a5bff" };
            public float swell = 1.25f, windYaw = 35f;
        }
        [Serializable] public class Isles
        {
            public string sand = "#d8b8a0", rock = "#2a2238", rockLight = "#4a3a5a", moss = "#1fbf8f", mossGlow = "#3ff2c0", pine = "#0f3a3a";
            public string[] mushroomCap = { "#ff4fd8", "#8a5bff", "#3ff2e0", "#ffb02a" };
            public string mushroomStem = "#f0e0ff", ruin = "#6a5a7a", ruinGlow = "#ff9ad6", crystal = "#7ff6ff";
            public float spireChance = 0.35f, mushroomChance = 0.55f, crystalChance = 0.3f, arch = 0.25f;
        }
        [Serializable] public class Ship
        {
            public string hull = "#3a2418", hullDark = "#24140c", trim = "#c8a050";
            public string[] sail = { "#8a1a3a", "#f0e0c0" };
            public string runes = "#3ff2e0", oarGlow = "#7ff6ff";
        }
        [Serializable] public class Seafarer { public string coat = "#6a3a1a", beard = "#e0a040", skin = "#e0a090", helm = "#8a8a9a", tankard = "#c8a050", nose = "#ff6a6a"; }
        [Serializable] public class Board { public string deck = "#f0e0ff", rail = "#ff4fd8", stripe = "#3ff2e0", glow = "#7ff6ff"; }
        [Serializable] public class Pixies
        {
            public int count = 14;
            public string[] colours = { "#ff4fd8", "#3ff2e0", "#ffe06a", "#9a7aff", "#7aff9a" };
            public float size = 0.55f, trailSpacing = 0.9f;
        }
        [Serializable] public class Serpent { public string body = "#1a3a4a", belly = "#3ff2c0", fin = "#ff4fd8", eye = "#ffe06a"; }
        [Serializable] public class Whale { public string body = "#2a2a4a", belly = "#b0a0d0", glow = "#3ff2e0"; }
        [Serializable] public class Kraken { public string body = "#5a1a3a", sucker = "#ffb0d0", glow = "#ff4fd8"; }
        [Serializable] public class Albatross { public string body = "#f0f0f0", wingTip = "#1a1a2a", beak = "#ffc860"; }
        [Serializable] public class Creatures { public Serpent serpent = new Serpent(); public Whale whale = new Whale(); public Kraken kraken = new Kraken(); public Albatross albatross = new Albatross(); }
        [Serializable] public class Bottle { public string glass = "#7ff6c0", cork = "#c8a050", glow = "#3ff2e0"; }
        [Serializable] public class Magic { public string ramp = "#3ff2e0", bowl = "#ff4fd8", roller = "#ffe06a", whirl = "#9a7aff"; }

        [Serializable] public class Data
        {
            public Look look = new Look();
            public Sea[] seas = { new Sea() };
            public Isles isles = new Isles();
            public Ship longship = new Ship();
            public Seafarer seafarer = new Seafarer();
            public Board surfboard = new Board();
            public Pixies pixies = new Pixies();
            public Creatures creatures = new Creatures();
            public Bottle bottle = new Bottle();
            public Magic magic = new Magic();
        }

        [Serializable] public class Lines
        {
            public string[] intro = { "The warlock was bored in his quarters. So he went for {verbLower} on {sea}." };
            public string seafarerName = "The Seafarer";
            public string[] idle = { "Skål! Mind the scuppergrout." }, boardOff = { "Off he goes on a plank!" }, boardOn = { "Back aboard!" };
            public string[] trickBig = { "Skål to that!" }, bail = { "Splash!" }, whirlpool = { "WHIRLPOOL!" }, albatross = { "Albatross!" };
            public string[] ramp = { "A wave like a hill. Witchery!" }, bowl = { "A bowl in the sea!" }, roller = { "Ride it!" }, isle = { "Land ho!" };
            public string[] serpent = { "Serpent!" }, whale = { "WHALE HO!" }, kraken = { "ARMS!" };
            public string[] trickIds = { }, trickNames = { }, combo = { "Nice" };
            public string[] bottles = { "If found, return to the Wend." }, drunk = { "sober-ish", "merry", "legless" }, toast = { "SKÅL!" };

            public string Trick(string id)
            {
                for (int i = 0; i < trickIds.Length && i < trickNames.Length; i++) if (trickIds[i] == id) return trickNames[i];
                return id;
            }
        }

        static Data data;
        static Lines lines;

        public static Data D
        {
            get
            {
                if (data != null) return data;
                var ta = Resources.Load<TextAsset>("Wend/wend-art");
                try { data = ta != null ? JsonUtility.FromJson<Data>(ta.text) : null; } catch (Exception e) { Debug.LogWarning("Wend art file unreadable, using defaults: " + e.Message); }
                if (data == null || data.seas == null || data.seas.Length == 0) data = new Data();
                return data;
            }
        }

        public static Lines L
        {
            get
            {
                if (lines != null) return lines;
                var ta = Resources.Load<TextAsset>("Wend/wend-lines");
                try { lines = ta != null ? JsonUtility.FromJson<Lines>(ta.text) : null; } catch (Exception e) { Debug.LogWarning("Wend lines file unreadable, using defaults: " + e.Message); }
                if (lines == null) lines = new Lines();
                return lines;
            }
        }

        /// <summary>"#rrggbb" to a colour (magenta if it can't be read, so a typo shows).</summary>
        public static Color C(string hex)
        {
            if (!string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out var c)) return c;
            return Color.magenta;
        }

        public static string Pick(string[] a) => a == null || a.Length == 0 ? "" : a[UnityEngine.Random.Range(0, a.Length)];
    }
}
