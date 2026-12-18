using UnityEngine;

namespace Elsewhere.FuneralExpress
{
    /// <summary>
    /// Single source of truth for every colour in The Funeral Express realm.
    /// Derived from the Funeral Express mood reference (slate-teal mist, wet iron,
    /// tarnished brass, oxblood &amp; black velvet, candlelight amber, garnet glass)
    /// elevated into psychedelic low-poly dark fantasy with spectral teal &amp; violet accents.
    /// </summary>
    public static class FuneralPalette
    {
        public static Color Hex(string hex, float alpha = 1f)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            c.a = alpha;
            return c;
        }

        // Sky, mist & environment
        public static readonly Color SkyZenith       = Hex("#070A0F");
        public static readonly Color SkyMid          = Hex("#141D26");
        public static readonly Color SkyHorizon      = Hex("#26353B");
        public static readonly Color AuroraTeal      = Hex("#2F9E8F");
        public static readonly Color AuroraViolet    = Hex("#6A3CA8");
        public static readonly Color AuroraCrimson   = Hex("#9E1C3F");
        public static readonly Color FogSlate        = Hex("#10171C");
        public static readonly Color MoonPale        = Hex("#DDD6C4");

        // Ambient gradient (luminous moonlit slate-teal shadow bounce so dark forms stay rich & sculpted)
        public static readonly Color AmbientSky      = Hex("#5B7888");
        public static readonly Color AmbientEquator  = Hex("#31424C");
        public static readonly Color AmbientGround   = Hex("#1E1A20");
        public static readonly Color KeyMoonLight    = Hex("#D8CFC0");
        public static readonly Color RimMoonLight    = Hex("#6EB5AC");

        // Train materials (mourning elegance: lacquered iron, rosewood, rich velvet, gleaming antique brass)
        public static readonly Color IronBlack       = Hex("#252B33");
        public static readonly Color EbonyPlate      = Hex("#1A1E26");
        public static readonly Color Rosewood        = Hex("#4C241E");
        public static readonly Color BlackVelvet     = Hex("#1F1929");
        public static readonly Color OxbloodVelvet   = Hex("#7D1A30");
        public static readonly Color CarpetGold      = Hex("#BA9452");
        public static readonly Color DamaskLinen     = Hex("#E6DEC8");
        public static readonly Color TarnishedBrass  = Hex("#CFA868");
        public static readonly Color WetStone        = Hex("#3B464C");
        public static readonly Color BogOak          = Hex("#362820");
        public static readonly Color PeatMoss        = Hex("#23362E");
        public static readonly Color GorgeWater      = Hex("#0E1D23");
        public static readonly Color FoliageDark     = Hex("#1F3830");
        public static readonly Color FoliageGhost    = Hex("#345856");
        public static readonly Color RidgeMist       = Hex("#1D2C34");
        public static readonly Color BarkDark        = Hex("#332924");

        // Accents & HDR emissives (bloom-kissed focal points)
        public static readonly Color CandleAmber     = Hex("#F6B256");
        public static readonly Color FurnaceEmber    = Hex("#F26422");
        public static readonly Color CrimsonGarnet   = Hex("#D41A44");
        public static readonly Color SpectralTeal    = Hex("#5CDAC0");
        public static readonly Color EtherealViolet  = Hex("#985AE8");
        public static readonly Color GhostCloth      = Hex("#8FA9A4");
        public static readonly Color ConservatoryGlass = Hex("#3A635E");
        public static readonly Color SmokePlume      = Hex("#1C2329");
        public static readonly Color VolumetricMist  = Hex("#5C7880");

        // UI palette (deep obsidian Art Nouveau vellum & vermeil — authored for Linear color space!)
        public static readonly Color UiBackdrop      = new Color(0.015f, 0.022f, 0.030f, 0.86f);
        public static readonly Color UiBorder        = new Color(0.62f, 0.49f, 0.28f, 0.85f);
        public static readonly Color UiVellum        = Hex("#EFE7D4");
        public static readonly Color UiVellumDim     = Hex("#C2B69F");

        public struct WeatherMood
        {
            public string Name;
            public Color SkyTop;
            public Color SkyMid;
            public Color SkyHorizon;
            public Color FogColor;
            public float FogDensity;
            public Color KeyColor;
            public float KeyIntensity;
            public Color AmbientSky;
            public Color AmbientEquator;
            public Color AuroraTintA;
            public Color AuroraTintB;
            public Color PassingLightColor;
        }

        public static readonly WeatherMood[] Moods =
        {
            new WeatherMood
            {
                Name = "Rain-Slicked Peat Moor",
                SkyTop = Hex("#0A0F17"),
                SkyMid = Hex("#1C2B37"),
                SkyHorizon = Hex("#31464D"),
                FogColor = Hex("#162128"),
                FogDensity = 0.0064f,
                KeyColor = Hex("#DDD4C2"),
                KeyIntensity = 2.65f,
                AmbientSky = Hex("#5B7A8A"),
                AmbientEquator = Hex("#31424C"),
                AuroraTintA = Hex("#3CC2AE"),
                AuroraTintB = Hex("#7A4AC2"),
                PassingLightColor = Hex("#84F2DA")
            },
            new WeatherMood
            {
                Name = "Smouldering Ash Eclipse",
                SkyTop = Hex("#110B10"),
                SkyMid = Hex("#2F1D20"),
                SkyHorizon = Hex("#52322B"),
                FogColor = Hex("#221716"),
                FogDensity = 0.0060f,
                KeyColor = Hex("#F0B47E"),
                KeyIntensity = 2.85f,
                AmbientSky = Hex("#725048"),
                AmbientEquator = Hex("#3C2826"),
                AuroraTintA = Hex("#D83256"),
                AuroraTintB = Hex("#E58D4C"),
                PassingLightColor = Hex("#FFB266")
            },
            new WeatherMood
            {
                Name = "Drowned Reliquary Fen",
                SkyTop = Hex("#081218"),
                SkyMid = Hex("#173239"),
                SkyHorizon = Hex("#2B5054"),
                FogColor = Hex("#122429"),
                FogDensity = 0.0072f,
                KeyColor = Hex("#B8DDD6"),
                KeyIntensity = 2.45f,
                AmbientSky = Hex("#457474"),
                AmbientEquator = Hex("#223E42"),
                AuroraTintA = Hex("#5AEAD0"),
                AuroraTintB = Hex("#4878CC"),
                PassingLightColor = Hex("#74F8DC")
            },
            new WeatherMood
            {
                Name = "Pale Spore Gloaming",
                SkyTop = Hex("#0E0C1B"),
                SkyMid = Hex("#26203E"),
                SkyHorizon = Hex("#423A58"),
                FogColor = Hex("#1C192A"),
                FogDensity = 0.0062f,
                KeyColor = Hex("#D8D0F0"),
                KeyIntensity = 2.55f,
                AmbientSky = Hex("#625688"),
                AmbientEquator = Hex("#342E4E"),
                AuroraTintA = Hex("#AE6EF5"),
                AuroraTintB = Hex("#5CE0CC"),
                PassingLightColor = Hex("#C28AFF")
            }
        };
    }
}
