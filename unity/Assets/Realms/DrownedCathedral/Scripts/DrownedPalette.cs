using UnityEngine;

namespace Elsewhere.Realms.DrownedCathedral
{
    /// <summary>
    /// Colour and atmosphere bible for The Drowned Cathedral:
    /// psychedelic low-poly dark fantasy under violet cathedral light,
    /// jewel stained glass, patinated underwater bronze, and deep abyssal shadows.
    /// </summary>
    public static class DrownedPalette
    {
        // Structural stone & masonry
        public static readonly Color WetBasalt      = new Color(0.11f, 0.10f, 0.18f);
        public static readonly Color CathedralSlate = new Color(0.18f, 0.16f, 0.28f);
        public static readonly Color VaultStone     = new Color(0.24f, 0.21f, 0.36f);
        public static readonly Color CryptObsidian  = new Color(0.08f, 0.08f, 0.14f);
        public static readonly Color BoneIvory      = new Color(0.76f, 0.72f, 0.80f);

        // Metals & sunken bronze
        public static readonly Color BellBronze     = new Color(0.56f, 0.44f, 0.26f);
        public static readonly Color VerdigrisTint  = new Color(0.20f, 0.48f, 0.46f);
        public static readonly Color OrganSilver    = new Color(0.54f, 0.56f, 0.68f);

        // Psychedelic violet & stained-glass accents
        public static readonly Color VioletKey      = new Color(0.74f, 0.44f, 1.00f);
        public static readonly Color DeepAmethyst   = new Color(0.54f, 0.22f, 0.96f);
        public static readonly Color RoseMagenta    = new Color(0.92f, 0.24f, 0.62f);
        public static readonly Color BiolumeTeal    = new Color(0.22f, 0.90f, 0.88f);
        public static readonly Color ChimeGold      = new Color(0.98f, 0.78f, 0.34f);

        // Atmosphere & fog
        public static readonly Color FogViolet      = new Color(0.075f, 0.045f, 0.155f, 1f);
        public static readonly float FogDensity     = 0.0115f;
        public static readonly Color AmbientSky     = new Color(0.24f, 0.14f, 0.42f, 1f);
        public static readonly Color AmbientEquator = new Color(0.11f, 0.09f, 0.22f, 1f);
        public static readonly Color AmbientGround  = new Color(0.04f, 0.06f, 0.12f, 1f);

        // HUD palette
        public static readonly Color UiBackdrop     = new Color(0.055f, 0.040f, 0.115f, 0.84f);
        public static readonly Color UiBorder       = new Color(0.62f, 0.42f, 0.96f, 0.72f);
        public static readonly Color UiTitle        = new Color(0.95f, 0.91f, 1.00f, 1f);
        public static readonly Color UiMuted        = new Color(0.74f, 0.68f, 0.88f, 1f);
        public static readonly Color UiAccent       = new Color(0.42f, 0.95f, 0.94f, 1f);
        public static readonly Color UiGold         = new Color(1.00f, 0.84f, 0.48f, 1f);
    }
}
