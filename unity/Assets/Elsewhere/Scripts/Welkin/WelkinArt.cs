using UnityEngine;

namespace Elsewhere.Welkin
{
    /// <summary>
    /// Every colour and the main shapes of the Welkin in one place, so ChatGPT's art review can restyle
    /// the world without touching the flight code. Colours are sRGB hex, exactly as in the web preview's
    /// ART block (preview/dragon-flight/index.html), so a new palette can be pasted across from either side.
    /// </summary>
    public static class WelkinArt
    {
        public class LightSet
        {
            public string Key, Label;
            public float SunElev, SunAzim, SunPower, Overcast, Stars;
            public string Sun, Zen0, Hor0, Zen1, Hor1, Limb, Glow, CloudLit, CloudShade, CloudUnder, CloudGrey, Deep;
        }

        /// <summary>Three lights, cycled with T / Y: golden hour, high noon, dusk.</summary>
        public static readonly LightSet[] Lights =
        {
            new LightSet { Key = "golden", Label = "golden hour", SunElev = 11, SunAzim = 205, Sun = "#ffd2a0", SunPower = 3.4f,
                Zen0 = "#4d7fbf", Hor0 = "#e8d9c8", Zen1 = "#03040c", Hor1 = "#3a64a8", Limb = "#9fd0ff", Glow = "#ffb36b",
                CloudLit = "#fff3e2", CloudShade = "#8a93a8", CloudUnder = "#7d8494", CloudGrey = "#c9ccd3",
                Deep = "#123a4c", Overcast = 0.42f, Stars = 0f },
            new LightSet { Key = "day", Label = "high noon", SunElev = 52, SunAzim = 160, Sun = "#fff6e6", SunPower = 3.0f,
                Zen0 = "#3f7fd0", Hor0 = "#cfe2f3", Zen1 = "#02030a", Hor1 = "#3d72c0", Limb = "#a8dcff", Glow = "#fff1d6",
                CloudLit = "#ffffff", CloudShade = "#9aa6bb", CloudUnder = "#8790a0", CloudGrey = "#d2d6dc",
                Deep = "#0e4a5e", Overcast = 0.5f, Stars = -0.15f },
            new LightSet { Key = "dusk", Label = "dusk", SunElev = 1.5f, SunAzim = 250, Sun = "#ff9a62", SunPower = 2.6f,
                Zen0 = "#2a2f62", Hor0 = "#e79a7a", Zen1 = "#020210", Hor1 = "#3b2f6e", Limb = "#c9a6ff", Glow = "#ff7a4a",
                CloudLit = "#ffc8a8", CloudShade = "#5a5577", CloudUnder = "#4c4a5e", CloudGrey = "#8f8a9c",
                Deep = "#1c3354", Overcast = 0.3f, Stars = 0.35f },
        };

        // The dragon (the same green dragon that circles Haven Isle, at riding size).
        public const float DragonScale = 1f;
        public const string DragonBody = "#5a9e57", DragonBelly = "#d8bb82", DragonWing = "#7fa66a", DragonSpines = "#5f4632",
            DragonBone = "#e9e0cc", DragonEyes = "#ff3a2a", Saddle = "#3a2218", SaddleGold = "#c9a24a";

        // Haven Isle as seen from the air (a low-poly stand-in: the real island stays in its own scene).
        public const string IsleSand = "#c9b48a", IsleGrass = "#4d6b3a", IsleRock = "#5d5a56", IsleStone = "#3b3a40",
            IsleRoof = "#2a2733", IsleWindow = "#ffb45e", IsleWood = "#4a3626";

        // Cloud rays, the pale sky creatures that circle above the Fleece.
        public const string RayBody = "#cfe6ff", RayGlow = "#9fe6ff";

        // World shape, metres.
        public const float CloudBase = 300f, CloudTop = 470f, Space = 2800f, PlanetR = 80000f, SeaR = 30000f, IsleR = 300f;

        /// <summary>sRGB hex to a Unity colour (gamma). Use .linear before handing it to a shader.</summary>
        public static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;
        }

        /// <summary>sRGB hex to linear, the way three.js's Color() reads it, for the custom shaders.</summary>
        public static Color Lin(string hex) => Hex(hex).linear;
    }
}
