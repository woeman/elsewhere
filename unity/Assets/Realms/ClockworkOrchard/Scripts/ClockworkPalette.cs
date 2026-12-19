using UnityEngine;

namespace Elsewhere.Realms.ClockworkOrchard
{
    /// <summary>
    /// Colour and lighting bible for The Clockwork Orchard:
    /// burnished antique brass, verdigris copper, twilight plum shadows, molten tangerine-rose
    /// mechanical sunset, and luminous opal-cyan pocket-watch fruit cores.
    /// </summary>
    public static class ClockworkPalette
    {
        // Metals & orchard earth
        public static readonly Color BurnishedBrass = new Color(0.84f, 0.62f, 0.28f);
        public static readonly Color AgedBronze     = new Color(0.54f, 0.36f, 0.18f);
        public static readonly Color Verdigris      = new Color(0.20f, 0.50f, 0.44f);
        public static readonly Color DarkCopper     = new Color(0.46f, 0.24f, 0.16f);
        public static readonly Color VelvetEarth    = new Color(0.14f, 0.10f, 0.19f);
        public static readonly Color PorcelainIvory = new Color(0.90f, 0.86f, 0.78f);

        // Sunset & psychedelic jewel accents
        public static readonly Color SunsetGold     = new Color(1.00f, 0.66f, 0.28f);
        public static readonly Color SunsetCrimson  = new Color(0.92f, 0.26f, 0.44f);
        public static readonly Color TwilightPlum   = new Color(0.32f, 0.14f, 0.48f);
        public static readonly Color OpalCyan       = new Color(0.32f, 0.96f, 0.90f);
        public static readonly Color RubyBearing    = new Color(0.96f, 0.20f, 0.42f);
        public static readonly Color EnamelCream    = new Color(0.98f, 0.92f, 0.76f);

        // Fog & ambient transitions driven by ClockworkMechanicalSunset
        public static readonly Color FogWarmSunset  = new Color(0.28f, 0.13f, 0.22f, 1f);
        public static readonly Color FogDeepDusk    = new Color(0.12f, 0.06f, 0.19f, 1f);
        public static readonly float FogDensity     = 0.0088f;

        public static readonly Color AmbientSkyWarm = new Color(0.46f, 0.24f, 0.34f, 1f);
        public static readonly Color AmbientSkyDusk = new Color(0.20f, 0.12f, 0.34f, 1f);
        public static readonly Color AmbientEqWarm  = new Color(0.32f, 0.17f, 0.20f, 1f);
        public static readonly Color AmbientEqDusk  = new Color(0.16f, 0.09f, 0.22f, 1f);
        public static readonly Color AmbientGround  = new Color(0.08f, 0.05f, 0.11f, 1f);

        // HUD styling
        public static readonly Color UiBackdrop     = new Color(0.095f, 0.055f, 0.115f, 0.86f);
        public static readonly Color UiBorder       = new Color(0.88f, 0.64f, 0.28f, 0.78f);
        public static readonly Color UiTitle        = new Color(1.00f, 0.92f, 0.74f, 1f);
        public static readonly Color UiMuted        = new Color(0.86f, 0.76f, 0.68f, 1f);
        public static readonly Color UiAccent       = new Color(0.40f, 0.96f, 0.90f, 1f);
        public static readonly Color UiPrompt       = new Color(1.00f, 0.78f, 0.38f, 1f);
    }
}
