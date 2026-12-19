using UnityEngine;
using UnityEngine.Rendering;

namespace Elsewhere.Pale
{
    /// <summary>
    /// Everything the Pale looks like: colours, fog, materials and every model. The mechanics
    /// (PaleLand, PaleRider, PaleSaucer, PaleGame) never pick a colour. To try another look, subclass
    /// this (or copy PaleDusk), override what you like, and set PaleArt.Current before the Pale opens.
    /// The web preview's art/pale-default.js is the same pack, so ChatGPT can restyle either one.
    /// House rules for Elsewhere: psychedelic low-poly dark fantasy. Faceted, never cubes, voxels,
    /// blocky terrain or pixel textures.
    /// </summary>
    public abstract class PaleArt
    {
        static PaleArt current;
        public static PaleArt Current { get => current ?? (current = new PaleDusk()); set => current = value; }

        public abstract string Name { get; }

        // ---- Atmosphere -------------------------------------------------------------------
        public abstract Color Fog { get; }
        public abstract Color FogFlipped { get; }
        public abstract float FogDensity { get; }
        public abstract void Atmosphere(Transform root, out Light sun);
        /// <summary>Every frame: time, how far the world has turned (0..1), the music's kick pulse.</summary>
        public virtual void Tick(float t, float flip, float pulse) { }

        // ---- Terrain -----------------------------------------------------------------------
        /// <summary>Colour (gamma space) of one terrain facet. ny = how flat (1 = flat), depth = metres below the snow line.</summary>
        public abstract Color TerrainColour(float x, float y, float z, float ny, float depth);
        public abstract Material Terrain { get; }

        // ---- Models (each returns a new object under parent) -------------------------------
        public abstract SaucerLook MakeSaucer(Transform parent);
        public abstract RiderLook MakeRider(Transform parent);
        public abstract GameObject MakeTunnel(Transform parent, PaleLand.Feature f);
        public abstract GameObject MakeSerac(Transform parent, PaleLand.Pillar s);
        public abstract GameObject MakeFalls(Transform parent, PaleLand.Rail rail);
        public abstract GameObject MakeFrozen(Transform parent, PaleLand.Pillar block);
        public abstract GameObject MakeBridge(Transform parent, Vector3 at, float half, float width, float skewAngle);
        public abstract GameObject MakeKickerFlags(Transform parent, Vector3 left, Vector3 right);
        public abstract void AddWallShard(PaleMesh into, Vector3 at, float r, float h, int seed);
        public abstract GameObject MakeQuarters(Transform parent, Vector3 q);
        public abstract GameObject MakeTurnMarker(Transform parent, Vector3 at);
        public abstract GameObject MakeWisp(Transform parent);
        public abstract GameObject MakeColossus(Transform parent);
        public abstract GameObject MakePad(Transform parent);
        public abstract Material Puff { get; }
        public abstract Material Spark { get; }
    }

    /// <summary>The saucer's moving parts, for the game to drive.</summary>
    public class SaucerLook
    {
        public Transform root, body, pilot, beam;
        public Transform[] lights;
        public Material beamMat;
        public Light glow;
        float beamA;
        public void Tick(float t, bool beamOn, float beamLength)
        {
            for (int i = 0; i < lights.Length; i++)
                lights[i].localScale = Vector3.one * (((int)(t * 12) + i) % 4 == 0 ? 1.5f : 0.8f);
            body.localRotation = Quaternion.Euler(0, t * 0.6f * Mathf.Rad2Deg, 0);
            beamA += ((beamOn ? 0.28f : 0) - beamA) * 0.1f;
            beam.gameObject.SetActive(beamA > 0.01f);
            var c = beamMat.GetColor("_BaseColor"); c.a = beamA; beamMat.SetColor("_BaseColor", c);
            float L = Mathf.Max(1, beamLength);
            beam.localScale = new Vector3(1, L, 1);
            beam.localPosition = new Vector3(0, -0.75f - L, 0);
            glow.intensity = beamOn ? 6f : 1.2f;
        }
    }

    /// <summary>The warlock on skis or a board, with a crouch and grab.</summary>
    public class RiderLook
    {
        public Transform root, body, robe, hood, hat, skis, board, shadow;
        public Transform[] arms, poles;
        public Material shadowMat;
        bool isBoard;
        public void SetGear(bool b)
        {
            isBoard = b;
            skis.gameObject.SetActive(!b);
            board.gameObject.SetActive(b);
            foreach (var p in poles) p.gameObject.SetActive(!b);
            // Board riders stand sideways on the deck.
            body.localRotation = Quaternion.Euler(0, b ? 76.5f : 0, 0);
        }
        /// <summary>The Commuter (the player's warlock model, as on Haven Isle) once UseCommuter has found him.</summary>
        public GltfWarlock commuter;

        /// <summary>Puts The Commuter in place of the hooded stand-in. Keeps the stand-in if his model is missing.</summary>
        public void UseCommuter()
        {
            commuter = GltfWarlock.Load(body, "Models/Commuter/Commuter", WarlockKind.Commuter, "The Commuter");
            if (!commuter) return;
            commuter.transform.localPosition = Vector3.zero;
            commuter.transform.localScale = Vector3.one * 1.06f;   // a touch over his Haven Isle size, to suit the long skis
            robe.gameObject.SetActive(false); hood.gameObject.SetActive(false); hat.gameObject.SetActive(false);
            foreach (var a in arms) { var sl = a.Find("Sleeve"); if (sl) sl.gameObject.SetActive(false); }
        }

        public void Animate(float t, float crouch, float grab, float speed, bool walking = false)
        {
            float c = Mathf.Max(crouch, grab);
            if (commuter)
            {
                // On foot he walks at the given speed; on skis or the board he stands and rides (Idle).
                commuter.transform.localScale = new Vector3(1.06f, 1.06f * (1 - c * 0.28f), 1.06f);
                commuter.transform.localRotation = Quaternion.Euler(!isBoard && !walking ? Mathf.Min(20f, speed * 0.65f) : 0f, 0, 0);
                commuter.Drive(new WarlockMotion
                {
                    velocity = walking ? root.forward * speed : Vector3.zero,
                    grounded = true,
                    riding = !walking,
                });
                for (int i = 0; i < arms.Length; i++)
                {
                    float s = i == 0 ? -1 : 1;
                    arms[i].localPosition = new Vector3(s * 0.3f, 1.0f - c * 0.3f, 0.12f);
                    arms[i].localRotation = Quaternion.Euler((!isBoard ? 0.25f - Mathf.Sin(t * 3 + i) * 0.05f : 0f) * Mathf.Rad2Deg, 0, -s * 0.15f * Mathf.Rad2Deg);
                }
                return;
            }
            robe.localScale = new Vector3(1, 1 - c * 0.22f, 1);
            hood.localPosition = new Vector3(0, -c * 0.36f, 0);
            hat.localPosition = new Vector3(0, 1.86f - c * 0.36f, 0);
            hat.localRotation = Quaternion.Euler(Mathf.Min(0.5f, speed / 70) * Mathf.Rad2Deg, 0, (Mathf.Sin(t * 9) * 0.04f * Mathf.Min(1, speed / 20) - 0.1f) * Mathf.Rad2Deg);
            for (int i = 0; i < arms.Length; i++)
            {
                float s = i == 0 ? -1 : 1;
                arms[i].localPosition = new Vector3(s * 0.42f, 1.35f - c * 0.36f, 0.05f);
                float rx = !isBoard ? 0.4f - Mathf.Sin(t * 3 + i) * 0.05f : (grab > 0.5f ? -1.1f : -0.2f);
                arms[i].localRotation = Quaternion.Euler(rx * Mathf.Rad2Deg, 0, -s * (isBoard ? 0.9f : 0.35f) * Mathf.Rad2Deg);
            }
        }
    }

    /// <summary>"Pale dusk": Claude's first pass. Lavender whiteout, violet rock, glowing blue ice.</summary>
    public class PaleDusk : PaleArt
    {
        public override string Name => "Pale dusk";

        static Color Hex(uint h) => new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f);

        // Palette (gamma-space colours, as the web pack).
        public static readonly Color FogC = Hex(0x9a93b8), FogFlip = Hex(0xb79ac4);
        public static readonly Color Ice = Hex(0x8fe3ff), IceGlow = Hex(0x3a7bff), IceDeep = Hex(0x2b3d8f);
        public static readonly Color Robe = Hex(0x2b1838), Trim = Hex(0xe0b04a), HatC = Hex(0x3a1f4d), Eyes = Hex(0x9effe6);
        public static readonly Color Skis = Hex(0xd8364f), Board = Hex(0x18c0a8), BoardTop = Hex(0x2a1236);
        public static readonly Color Hull = Hex(0x5b5f78), Dome = Hex(0x9fffe8), Beam = Hex(0xbfffee);
        public static readonly Color[] RimLights = { Hex(0xff5cc8), Hex(0x5cf2ff), Hex(0xfff05c) };
        public static readonly Color Monolith = Hex(0xe8e0f4), TurnLight = Hex(0xfff3c8), Stone = Hex(0x4a4058), Windows = Hex(0xffb866);
        public static readonly Color[] Flags = { Hex(0xff4d8d), Hex(0x4dd6ff), Hex(0xffe14d), Hex(0x9d5cff), Hex(0x5cff9d) };
        public static readonly Color Avalanche = Hex(0xf4f2ff), Sun = Hex(0xffc7d8), HemiSky = Hex(0xcfc6ff), HemiGround = Hex(0x2a2148);
        // Terrain colours are given linear in the web pack; kept linear here and converted per facet.
        static readonly Vector3 Snow = new Vector3(0.88f, 0.9f, 0.97f), SnowShade = new Vector3(0.62f, 0.6f, 0.82f);
        static readonly Vector3 RockC = new Vector3(0.2f, 0.15f, 0.27f), RockLight = new Vector3(0.36f, 0.28f, 0.42f), Deep = new Vector3(0.05f, 0.07f, 0.22f);

        public override Color Fog => FogC;
        public override Color FogFlipped => FogFlip;
        public override float FogDensity => 0.0105f;   // Will: "super foggy". Hides things past ~180 m.

        // ---- Materials ------------------------------------------------------------------------
        Material terrain, solid, ice, iceSolid, glow, metal, dome, beamMat, shadowMat, puff, spark;

        static Shader Lit()
        {
            var s = Shader.Find("Universal Render Pipeline/Lit");
            return s ? s : Shader.Find("Standard");
        }

        static Material Atlas(string name, float smooth, float metallic = 0)
        {
            var m = new Material(Lit()) { name = "Pale " + name };
            m.SetTexture("_BaseMap", Palette.Texture);
            m.mainTexture = Palette.Texture;
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_EnvironmentReflections", 0);
            return m;
        }

        static void Emit(Material m, Color c, bool fromAtlas)
        {
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            if (fromAtlas) m.SetTexture("_EmissionMap", Palette.Texture);
            m.SetColor("_EmissionColor", c);
        }

        /// <summary>URP Lit, made see-through (alpha or additive) in code.</summary>
        public static void Transparent(Material m, float alpha, bool additive = false, bool twoSided = true)
        {
            m.SetFloat("_Surface", 1);
            m.SetFloat("_Blend", additive ? 2 : 0);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)(additive ? BlendMode.SrcAlpha : BlendMode.SrcAlpha));
            m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0);
            if (twoSided) m.SetFloat("_Cull", (float)CullMode.Off);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            var c = m.GetColor("_BaseColor"); c.a = alpha; m.SetColor("_BaseColor", c);
        }

        void Materials()
        {
            if (terrain) return;
            terrain = Atlas("snow", 0.12f);
            solid = Atlas("solid", 0.1f);
            metal = Atlas("hull", 0.65f, 0.7f);
            iceSolid = Atlas("ice", 0.75f);
            Emit(iceSolid, IceGlow * 0.4f, false);
            ice = Atlas("clear ice", 0.82f);
            Emit(ice, IceGlow * 0.35f, false);
            Transparent(ice, 0.72f);
            glow = Atlas("glow", 0);
            glow.SetColor("_BaseColor", new Color(0.15f, 0.15f, 0.15f));
            Emit(glow, Color.white * 1.2f, true);
            dome = Atlas("dome", 0.9f);
            Emit(dome, Dome * 0.45f, false);
            Transparent(dome, 0.6f);
            beamMat = Atlas("beam", 0);
            beamMat.SetColor("_BaseColor", new Color(Beam.r, Beam.g, Beam.b, 0));
            Emit(beamMat, Beam * 0.6f, false);
            Transparent(beamMat, 0, true);
            shadowMat = Atlas("blob shadow", 0);
            shadowMat.SetColor("_BaseColor", new Color(0.1f, 0.06f, 0.19f, 0.35f));
            Transparent(shadowMat, 0.35f, false, false);
            puff = MagicFx.Smoke;
            spark = MagicFx.Glow;
        }

        public override Material Terrain { get { Materials(); return terrain; } }
        public override Material Puff { get { Materials(); return puff; } }
        public override Material Spark { get { Materials(); return spark; } }

        // ---- Lights and fog -------------------------------------------------------------------
        public override void Atmosphere(Transform root, out Light sun)
        {
            Materials();
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = FogC;
            RenderSettings.fogDensity = FogDensity;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = HemiSky * 0.9f;
            RenderSettings.ambientEquatorColor = Color.Lerp(HemiSky, HemiGround, 0.5f) * 0.8f;
            RenderSettings.ambientGroundColor = HemiGround;
            RenderSettings.skybox = null;
            var go = new GameObject("Pale sun");
            go.transform.SetParent(root, false);
            // The web pack's sun sits at (-0.5, 0.45, -0.75): light travels the other way.
            go.transform.rotation = Quaternion.LookRotation(-new Vector3(-0.5f, 0.45f, -0.75f).normalized);
            sun = go.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = Sun;
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.None;
        }

        float lastHue = -1;
        public override void Tick(float t, float flip, float pulse)
        {
            Materials();
            RenderSettings.fogColor = Color.Lerp(FogC, FogFlip, flip);
            // Psychedelic breathing in the ice: the glow drifts through blue, violet and teal,
            // and flares a little on the kick drum.
            float hue = 0.6f + 0.08f * Mathf.Sin(t * 0.21f);
            if (Mathf.Abs(hue - lastHue) > 0.002f || pulse > 0.05f)
            {
                lastHue = hue;
                var c = Color.HSVToRGB(Mathf.Repeat(hue, 1), 0.85f, 0.55f + 0.1f * Mathf.Sin(t * 0.9f) + pulse * 0.25f);
                ice.SetColor("_EmissionColor", c * 0.6f);
                iceSolid.SetColor("_EmissionColor", Color.HSVToRGB(Mathf.Repeat(hue + 0.03f, 1), 0.8f, 0.5f) * 0.6f);
            }
        }

        // ---- Terrain colour --------------------------------------------------------------------
        static float S01(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }

        public override Color TerrainColour(float wx, float wy, float wz, float ny, float depth)
        {
            float steep = 1 - S01(0.62f, 0.8f, ny);
            // Slow psychedelic shimmer across the snow: cyan, magenta and gold, very faint.
            float s1 = Mathf.Sin(wx * 0.013f + wz * 0.007f), s2 = Mathf.Sin(wz * 0.011f - wx * 0.005f + 2.0f);
            float shade = 0.5f + 0.5f * ny;
            Vector3 c = Snow * shade + SnowShade * (1 - shade);
            c += new Vector3(0.05f * s1 + 0.03f * s2, 0.035f * s2 - 0.02f * s1, 0.03f * s1);
            // Rock on the steeps, a little lighter on high crests (the slope falls 0.3 m per metre of z).
            float hi = S01(40, 200, wy - (-0.3f * wz));
            Vector3 rock = Vector3.Lerp(RockC, RockLight, hi);
            c = c * (1 - steep) + rock * steep;
            // Crevasses fall into a deep blue glow.
            if (depth > 0.5f)
            {
                float d = Mathf.Min(1, depth / 14);
                c = new Vector3(c.x * (1 - d) + Deep.x * d, c.y * (1 - d) + Deep.y * d, c.z * (1 - d) + (Deep.z + 0.15f * (1 - d)) * d);
            }
            return new Color(Mathf.LinearToGammaSpace(Mathf.Clamp01(c.x)), Mathf.LinearToGammaSpace(Mathf.Clamp01(c.y)), Mathf.LinearToGammaSpace(Mathf.Clamp01(c.z)));
        }

        // ---- The saucer -------------------------------------------------------------------------
        public override SaucerLook MakeSaucer(Transform parent)
        {
            Materials();
            // Small, one-person, conventional flying saucer (Will: "only really fit one person, so quite small").
            var root = new GameObject("Saucer").transform;
            root.SetParent(parent, false);
            var g = new GameObject("Saucer model").transform;
            g.SetParent(root, false);
            g.localScale = Vector3.one * 0.5f;
            var prof = new[] { new Vector2(0, -1.6f), new Vector2(2.2f, -1.5f), new Vector2(4.2f, -0.9f), new Vector2(6.2f, -0.25f), new Vector2(7.0f, 0), new Vector2(6.4f, 0.35f), new Vector2(4.6f, 0.8f), new Vector2(2.6f, 1.05f), new Vector2(0, 1.1f) };
            var body = new PaleMesh().Paint(Hull);
            body.Lathe(prof, 18);
            // Panel seams: a darker band round the rim.
            body.Paint(Color.Lerp(Hull, Color.black, 0.35f)).At(new Vector3(0, -0.05f, 0)).Ring(6.75f, 0.18f, 18, 4);
            var bodyT = body.Make(g, "Hull", metal).transform;
            var domeM = new PaleMesh().Paint(Dome);
            var dprof = new System.Collections.Generic.List<Vector2>();
            for (int i = 0; i <= 6; i++) { float a = i / 6f * Mathf.PI / 2; dprof.Add(new Vector2(Mathf.Cos(a) * 2.4f, 1.0f + Mathf.Sin(a) * 2.4f)); }
            domeM.Lathe(dprof, 12);
            domeM.Make(g, "Dome", dome);
            // A tiny warlock silhouette in the dome (hidden when the rider is out).
            var pilot = new PaleMesh().Paint(HatC).At(new Vector3(0, 1.0f, 0));
            pilot.Cone(0.55f, 2.0f, 6);
            var pilotT = pilot.Make(g, "Pilot", solid).transform;
            // Rim lights that chase round.
            var lights = new Transform[16];
            for (int i = 0; i < 16; i++)
            {
                float a = i / 16f * Mathf.PI * 2;
                var m = new PaleMesh().Paint(RimLights[i % 3]);
                m.Octa(0.28f);
                lights[i] = m.Make(g, "Rim light", glow).transform;
                lights[i].localPosition = new Vector3(Mathf.Cos(a) * 6.6f, 0.05f, Mathf.Sin(a) * 6.6f);
            }
            var ring = new PaleMesh().Paint(Beam).At(new Vector3(0, -1.45f, 0));
            ring.Ring(2.4f, 0.25f, 18, 6);
            ring.Make(g, "Underglow", glow);
            // Tractor beam: an open cone, additive; scaled to length 1 down -y.
            var beam = new PaleMesh().Paint(Beam);
            beam.Lathe(new[] { new Vector2(3.2f, 0), new Vector2(1.1f, 1) }, 18);
            var beamT = beam.Make(root, "Beam", beamMat).transform;
            var lg = new GameObject("Beam light");
            lg.transform.SetParent(root, false);
            lg.transform.localPosition = new Vector3(0, -2, 0);
            var l = lg.AddComponent<Light>();
            l.type = LightType.Point; l.color = Beam; l.range = 60; l.intensity = 1.2f; l.shadows = LightShadows.None;
            return new SaucerLook { root = root, body = bodyT, pilot = pilotT, beam = beamT, lights = lights, beamMat = beamMat, glow = l };
        }

        // ---- The warlock rider ------------------------------------------------------------------
        public override RiderLook MakeRider(Transform parent)
        {
            Materials();
            var root = new GameObject("Warlock rider").transform;
            root.SetParent(parent, false);
            var body = new GameObject("Body").transform; body.SetParent(root, false);
            var robe = new PaleMesh().Paint(Robe);
            robe.Lathe(new[] { new Vector2(0, 0.25f), new Vector2(0.55f, 0.3f), new Vector2(0.48f, 0.7f), new Vector2(0.36f, 1.15f), new Vector2(0.3f, 1.45f), new Vector2(0, 1.5f) }, 7);
            robe.Paint(Trim).At(new Vector3(0, 0.33f, 0)).Ring(0.53f, 0.05f, 7, 4);
            var robeT = robe.Make(body, "Robe", solid).transform;
            // Head in a deep hood: the face is never seen, only two eyes.
            var hood = new PaleMesh().Paint(HatC).At(new Vector3(0, 1.68f, 0));
            hood.Rock(0.3f, 7, 0.1f, 1);
            var hoodT = hood.Make(body, "Hood", solid).transform;
            var eyes = new PaleMesh().Paint(Eyes);
            foreach (int s in new[] { -1, 1 }) { eyes.At(new Vector3(s * 0.1f, 1.7f, 0.26f)); eyes.Octa(0.045f); }
            eyes.Make(hoodT, "Eyes", glow);
            // A tall crooked hat.
            var hat = new PaleMesh().Paint(HatC);
            hat.Column(0.6f, 0.55f, 0.05f, 9, true, true);
            hat.At(new Vector3(0, 0.02f, 0)); hat.Column(0.3f, 0.2f, 0.5f, 7, false);
            hat.At(new Vector3(0.06f, 0.52f, -0.04f), Quaternion.Euler(0, 0, -20), Vector3.one); hat.Cone(0.2f, 0.7f, 7);
            hat.Paint(Trim).At(new Vector3(0, 0.08f, 0)).Ring(0.29f, 0.035f, 9, 4);
            var hatT = hat.Make(body, "Hat", solid).transform;
            hatT.localPosition = new Vector3(0, 1.86f, 0);
            // Arms with poles (skis only).
            var arms = new Transform[2]; var poles = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1 : 1;
                var arm = new GameObject("Arm").transform; arm.SetParent(body, false);
                var sl = new PaleMesh().Paint(Robe).At(Vector3.zero, Quaternion.Euler(180, 0, 0), Vector3.one);
                sl.Cone(0.13f, 0.65f, 5);
                sl.Make(arm, "Sleeve", solid);
                var pole = new PaleMesh().Paint(Trim).At(new Vector3(0, -1.4f, 0.3f), Quaternion.Euler(-14, 0, 0), Vector3.one);
                pole.Column(0.02f, 0.02f, 1.3f, 4);
                poles[i] = pole.Make(arm, "Pole", solid).transform;
                arm.localPosition = new Vector3(s * 0.42f, 1.35f, 0.05f);
                arms[i] = arm;
            }
            // Skis: two long thin slats with upturned tips.
            var skis = new PaleMesh().Paint(Skis);
            foreach (int s in new[] { -1, 1 })
            {
                float x = s * 0.17f, y = 0.04f, h = 0.035f;
                var pts = new[] { new Vector3(x - 0.055f, y, -0.85f), new Vector3(x + 0.055f, y, -0.85f), new Vector3(x + 0.06f, y, 0.8f), new Vector3(x, y + 0.1f, 0.98f), new Vector3(x - 0.06f, y, 0.8f) };
                Slab(skis, pts, h);
            }
            var skisT = skis.Make(root, "Skis", solid).transform;
            // Board: a rounded deck with a bright base.
            var board = new PaleMesh();
            var outline = new Vector3[20];
            for (int i = 0; i < 20; i++) { float a = i / 20f * Mathf.PI * 2; outline[i] = new Vector3(Mathf.Cos(a) * 0.17f, 0.05f, Mathf.Sin(a) * 0.78f); }
            board.Paint(Board); Slab(board, outline, 0.04f, BoardTop);
            var boardT = board.Make(root, "Board", solid).transform;
            // Blob shadow (a flat ten-sided disc), placed on the snow by the game.
            var sh = new PaleMesh().Paint(Color.white);
            for (int i = 0; i < 10; i++)
            {
                float a0 = i / 10f * Mathf.PI * 2, a1 = (i + 1) / 10f * Mathf.PI * 2;
                sh.Tri(Vector3.zero, new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * 0.75f, new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * 0.75f);
            }
            var shT = sh.Make(parent, "Rider shadow", shadowMat).transform;
            var look = new RiderLook { root = root, body = body, robe = robeT, hood = hoodT, hat = hatT, skis = skisT, board = boardT, shadow = shT, arms = arms, poles = poles, shadowMat = shadowMat };
            look.SetGear(false);
            return look;
        }

        /// <summary>A flat outline (convex, round y) extruded downward by h: top in the current colour, base in another.</summary>
        static void Slab(PaleMesh m, Vector3[] pts, float h, Color? baseColour = null)
        {
            var top = m.Colour;
            Vector3 c = Vector3.zero; foreach (var p in pts) c += p; c /= pts.Length;
            var dn = Vector3.down * h;
            for (int i = 0; i < pts.Length; i++)
            {
                var a = pts[i]; var b = pts[(i + 1) % pts.Length];
                m.TriOut(c, a, b, c + dn);
                m.Paint(baseColour ?? top);
                m.TriOut(c + dn, a + dn, b + dn, c);
                m.TriOut(a, b, b + dn, c + dn * 0.5f);
                m.TriOut(a, b + dn, a + dn, c + dn * 0.5f);
                m.Paint(top);
            }
        }

        // ---- Ice and the things in it -------------------------------------------------------------
        public override GameObject MakeTunnel(Transform parent, PaleLand.Feature f)
        {
            Materials();
            var g = new GameObject("Ice tunnel " + f.id);
            g.transform.SetParent(parent, false);
            float R = (float)(f.R + f.shell * 0.5), len = (float)f.tubeLen;
            var rnd = new Rng(f.k * 7919 + f.j);
            int seg = 12, rings = Mathf.Max(4, Mathf.RoundToInt(len / 6));
            // A faceted tube along +y, jittered so it reads as ice, not a pipe.
            var pts = new Vector3[rings + 1, seg];
            for (int r = 0; r <= rings; r++)
                for (int s = 0; s < seg; s++)
                {
                    float a = s / (float)seg * Mathf.PI * 2, k = 1 + (rnd.Next() - 0.5f) * 0.07f;
                    float y = -len / 2 + r * len / rings;
                    if (r > 0 && r < rings) y += (rnd.Next() - 0.5f) * 0.8f;
                    pts[r, s] = new Vector3(Mathf.Cos(a) * R * k, y, Mathf.Sin(a) * R * k);
                }
            var tube = new PaleMesh();
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < seg; s++)
                {
                    int s2 = (s + 1) % seg;
                    tube.Paint(Color.Lerp(Ice, IceDeep, rnd.Next() * 0.35f));
                    tube.Tri(pts[r, s], pts[r + 1, s], pts[r + 1, s2]);
                    tube.Tri(pts[r, s], pts[r + 1, s2], pts[r, s2]);
                }
            tube.Make(g.transform, "Tube", ice);
            // Ribs of darker ice every few metres, and an icicle fringe round each mouth.
            var solidBits = new PaleMesh().Paint(IceDeep);
            int ribs = Mathf.FloorToInt(len / 9);
            for (int i = 1; i < ribs; i++)
            {
                solidBits.At(new Vector3(0, -len / 2 + i / (float)ribs * len, 0));
                solidBits.Ring((float)(f.R + f.shell * 0.6), 0.35f, 12, 4);
            }
            solidBits.Paint(Ice);
            foreach (int end in new[] { -1, 1 })
                for (int i = 0; i < 10; i++)
                {
                    float a = i / 10f * Mathf.PI + Mathf.PI * 0.5f + (rnd.Next() - 0.5f) * 0.2f;
                    float h = 1.4f + rnd.Next() * 1.8f;
                    var at = new Vector3(Mathf.Cos(a) * (float)f.R * 0.98f, end * len / 2, Mathf.Sin(a) * (float)f.R * 0.98f);
                    // Icicles hang toward the axis from the mouth's rim.
                    solidBits.At(at, Quaternion.FromToRotation(Vector3.up, new Vector3(-at.x, 0, -at.z).normalized), Vector3.one);
                    solidBits.Cone(0.25f, h, 4);
                }
            solidBits.Make(g.transform, "Ribs and icicles", iceSolid);
            var lg = new GameObject("Glow");
            lg.transform.SetParent(g.transform, false);
            var l = lg.AddComponent<Light>();
            l.type = LightType.Point; l.color = IceGlow; l.range = (float)f.R * 6; l.intensity = 4; l.shadows = LightShadows.None;
            g.transform.rotation = Quaternion.FromToRotation(Vector3.up, f.dir);
            g.transform.position = (f.a + f.b) * 0.5f;
            return g;
        }

        public override GameObject MakeSerac(Transform parent, PaleLand.Pillar s)
        {
            Materials();
            var m = new PaleMesh().Paint(Color.Lerp(Ice, Color.white, 0.2f));
            m.Shard(s.r, s.h + 1.2f, s.seed + 11, 6);
            var go = m.Make(parent, "Serac", (s.seed & 3) != 0 ? iceSolid : ice);
            go.transform.position = new Vector3(s.x, s.y, s.z);
            go.transform.rotation = Quaternion.Euler(0, (s.seed % 17) * 0.37f * Mathf.Rad2Deg, 0);
            return go;
        }

        // Frozen waterfall with a grindable lip: a thin ice rail with a curtain of icicles below it.
        public override GameObject MakeFalls(Transform parent, PaleLand.Rail rail)
        {
            Materials();
            var g = new GameObject("Frozen falls");
            g.transform.SetParent(parent, false);
            Vector3 a = rail.a, b = rail.b;
            float len = Vector3.Distance(a, b);
            var lip = new PaleMesh().Paint(Hex(0xe9fbff)).At(a, Quaternion.FromToRotation(Vector3.up, (b - a).normalized), Vector3.one);
            lip.Column(0.16f, 0.16f, len, 6);
            lip.Make(g.transform, "Lip", glow);
            int n = Mathf.FloorToInt(len / 0.9f);
            var side = Vector3.Cross(b - a, Vector3.up).normalized;
            var rnd = new Rng(Mathf.FloorToInt(a.x * 13 + a.z * 7));
            var solidIce = new PaleMesh().Paint(Ice);
            var clear = new PaleMesh().Paint(Color.Lerp(Ice, Color.white, 0.3f));
            for (int i = 0; i <= n; i++)
            {
                var p = Vector3.Lerp(a, b, i / (float)n) + side * 0.35f;
                float ground = PaleLand.H(p.x, p.z);
                float h = Mathf.Max(0.4f, p.y - ground + 0.5f);
                var m = i % 3 != 0 ? solidIce : clear;
                m.At(new Vector3(p.x, p.y + 0.05f, p.z), Quaternion.Euler(180, 0, 0), Vector3.one);
                m.Cone(0.28f + rnd.Next() * 0.25f, h, 4);
            }
            // A frozen spill fanning out behind, so it reads as a waterfall.
            for (int i = 0; i < n; i += 3)
            {
                var p = Vector3.Lerp(a, b, i / (float)n) + side * 2.2f;
                clear.At(new Vector3(p.x, PaleLand.H(p.x, p.z) - 0.4f, p.z));
                clear.Shard(1.1f, 0.9f + rnd.Next() * 1.4f, i + 3, 5);
            }
            solidIce.Make(g.transform, "Curtain", iceSolid);
            clear.Make(g.transform, "Spill", ice);
            return g;
        }

        // An ice boulder with something frozen inside: mammoth, longship, hand, eye, serpent or bell.
        public override GameObject MakeFrozen(Transform parent, PaleLand.Pillar block)
        {
            Materials();
            var g = new GameObject("Frozen " + block.kind);
            g.transform.SetParent(parent, false);
            var rnd = new Rng(block.seed * 97 + 5);
            var inner = new PaleMesh();
            var shine = new PaleMesh();
            float S = block.r * 0.55f;
            var turn = Quaternion.Euler(0, rnd.Next() * 360, 0);
            var centre = new Vector3(0, block.h / 2, 0);
            void Put(PaleMesh m, Vector3 p, Vector3 euler, Vector3 scale) => m.At(centre + turn * (p * S), turn * Quaternion.Euler(euler), scale * S);
            var dark = Hex(0x1b1430);
            inner.Paint(dark);
            switch (block.kind)
            {
                case "mammoth":
                    Put(inner, new Vector3(0, 0.1f, 0), Vector3.zero, new Vector3(1.2f, 0.85f, 0.8f)); inner.Rock(1, 3, 0.15f);
                    Put(inner, new Vector3(1.2f, 0.3f, 0), Vector3.zero, Vector3.one); inner.Rock(0.5f, 4, 0.1f);
                    shine.Paint(Hex(0xf6eedc));
                    foreach (float z in new[] { 0.25f, -0.25f }) { Put(shine, new Vector3(1.55f, -0.6f, z), new Vector3(0, 0, -70), Vector3.one); shine.Cone(0.09f, 1.1f, 4); }
                    foreach (var p in new[] { new Vector2(-0.6f, 0.4f), new Vector2(-0.6f, -0.4f), new Vector2(0.6f, 0.4f), new Vector2(0.6f, -0.4f) })
                    { Put(inner, new Vector3(p.x, -1.15f, p.y), Vector3.zero, Vector3.one); inner.Column(0.2f, 0.18f, 0.9f, 5); }
                    break;
                case "longship":
                    Put(inner, new Vector3(-1.6f, 0, 0), new Vector3(0, 0, -90), new Vector3(1, 1, 0.6f)); inner.Column(0.5f, 0.5f, 3.2f, 6);
                    Put(inner, new Vector3(1.6f, 0.3f, 0), new Vector3(0, 0, -28), Vector3.one); inner.Cone(0.12f, 1.2f, 4);
                    Put(inner, new Vector3(0, 0, 0), Vector3.zero, Vector3.one); inner.Column(0.05f, 0.05f, 2.2f, 4);
                    inner.Paint(Hex(0x6b1f2e)); Put(inner, new Vector3(0, 1.3f, 0.05f), Vector3.zero, Vector3.one);
                    inner.TwoSided(new Vector3(-0.7f, -0.55f, 0), new Vector3(0.7f, -0.55f, 0), new Vector3(0.7f, 0.55f, 0));
                    inner.TwoSided(new Vector3(-0.7f, -0.55f, 0), new Vector3(0.7f, 0.55f, 0), new Vector3(-0.7f, 0.55f, 0));
                    break;
                case "hand":
                    Put(inner, new Vector3(0, -0.9f, 0), Vector3.zero, Vector3.one); inner.Column(0.55f, 0.45f, 1.0f, 6);
                    for (int i = 0; i < 4; i++) { Put(inner, new Vector3(-0.33f + i * 0.22f, -0.05f, 0), new Vector3(0, 0, (i - 1.5f) * 4.6f), Vector3.one); inner.Column(0.12f, 0.1f, 1.0f, 5); }
                    Put(inner, new Vector3(0.5f, -0.3f, 0), new Vector3(0, 0, -52), Vector3.one); inner.Column(0.13f, 0.11f, 0.7f, 5);
                    break;
                case "eye":
                    shine.Paint(Hex(0xf2e9ff)); Put(shine, Vector3.zero, Vector3.zero, Vector3.one); shine.Rock(0.9f, 5, 0.05f);
                    shine.Paint(Hex(0xff6a3d)); Put(shine, new Vector3(0, 0, 0.62f), Vector3.zero, Vector3.one); shine.Rock(0.42f, 6, 0.05f);
                    Put(inner, new Vector3(0, 0, 0.92f), Vector3.zero, Vector3.one); inner.Rock(0.2f, 7, 0.05f, 0);
                    break;
                case "serpent":
                    for (int i = 0; i < 9; i++) { Put(inner, new Vector3(Mathf.Cos(i * 0.8f) * 0.9f, -0.6f + i * 0.16f, Mathf.Sin(i * 0.8f) * 0.9f), Vector3.zero, Vector3.one); inner.Rock(0.32f - i * 0.015f, 20 + i, 0.15f, 0); }
                    Put(inner, new Vector3(Mathf.Cos(7.2f) * 0.9f, 0.9f, Mathf.Sin(7.2f) * 0.9f), new Vector3(46, 0, 0), Vector3.one); inner.Cone(0.28f, 0.6f, 5);
                    break;
                default: // bell
                    inner.Paint(Hex(0x8a6a2a));
                    Put(inner, Vector3.zero, new Vector3(17, 0, 11), Vector3.one);
                    inner.Lathe(new[] { new Vector2(0, -0.6f), new Vector2(0.85f, -0.6f), new Vector2(0.6f, -0.2f), new Vector2(0.45f, 0.4f), new Vector2(0.3f, 0.85f), new Vector2(0, 0.9f) }, 8);
                    break;
            }
            inner.Make(g.transform, "Thing", solid);
            shine.Make(g.transform, "Thing glow", glow);
            var shell = new PaleMesh().Paint(Hex(0xbff0ff)).At(centre, Quaternion.identity, new Vector3(block.r, block.h / 2, block.r));
            shell.Rock(1, block.seed * 97 + 5, 0.3f);
            shell.Make(g.transform, "Ice shell", ice);
            var lg = new GameObject("Glow"); lg.transform.SetParent(g.transform, false); lg.transform.localPosition = centre;
            var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.color = Hex(0x6fa8ff); l.range = block.r * 4; l.intensity = 2.5f; l.shadows = LightShadows.None;
            g.transform.position = new Vector3(block.x, block.y, block.z);
            return g;
        }

        // A thin ice bridge over a crevasse: an arched, faceted slab.
        public override GameObject MakeBridge(Transform parent, Vector3 at, float half, float width, float yaw)
        {
            Materials();
            float len = width + 2.2f;
            var m = new PaleMesh().Paint(Color.Lerp(Ice, Color.white, 0.25f));
            int n = 6;
            for (int i = 0; i < n; i++)
            {
                float z0 = -len / 2 + i * len / n, z1 = z0 + len / n;
                float y0 = Arch(z0 / len), y1 = Arch(z1 / len);
                Vector3 l0 = new Vector3(-half, y0, z0), r0 = new Vector3(half, y0, z0), l1 = new Vector3(-half * 1.05f, y1, z1), r1 = new Vector3(half * 1.05f, y1, z1);
                var d = Vector3.down * 0.35f;
                m.Tri(l0, l1, r1); m.Tri(l0, r1, r0);
                m.Tri(l0 + d, r1 + d, l1 + d); m.Tri(l0 + d, r0 + d, r1 + d);
                m.Tri(l0, l0 + d, l1 + d); m.Tri(l0, l1 + d, l1);
                m.Tri(r0, r1 + d, r0 + d); m.Tri(r0, r1, r1 + d);
            }
            var go = m.Make(parent, "Ice bridge", ice);
            go.transform.position = at + Vector3.down * 0.12f;
            go.transform.rotation = Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0);
            return go;
        }

        static float Arch(float t) => 0.12f * (1 - 4 * t * t);

        // Prayer-flag pennants by a kicker so you can read it in the fog.
        public override GameObject MakeKickerFlags(Transform parent, Vector3 a, Vector3 b)
        {
            Materials();
            var poles = new PaleMesh().Paint(Stone);
            foreach (var p in new[] { a, b }) { poles.At(p); poles.Column(0.05f, 0.05f, 3.2f, 4); }
            var g = poles.Make(parent, "Kicker flags", solid);
            var flags = new PaleMesh();
            const int n = 9;
            for (int i = 1; i < n; i++)
            {
                float t = i / (float)n;
                var p = Vector3.Lerp(a, b, t); p.y += 3.1f - Mathf.Sin(t * Mathf.PI) * 0.7f;
                flags.Paint(Flags[i % Flags.Length]).At(p, Quaternion.Euler(180, 0, 0), Vector3.one);
                flags.Cone(0.2f, 0.55f, 3);
            }
            flags.Make(g.transform, "Pennants", glow);
            return g;
        }

        // Scenery shards up the valley walls (no collision): bigger and paler.
        public override void AddWallShard(PaleMesh into, Vector3 at, float r, float h, int seed)
        {
            into.Paint(seed % 3 != 0 ? Stone : Color.Lerp(Ice, Stone, 0.3f)).At(at, Quaternion.Euler(0, seed * 0.71f * Mathf.Rad2Deg, 0), Vector3.one);
            into.Shard(r, h, seed, 5);
            into.M = Matrix4x4.identity;
        }

        // ---- Places --------------------------------------------------------------------------------

        // The warlock's quarters: a slim gothic tower on a rock spire, with a landing ledge.
        public override GameObject MakeQuarters(Transform parent, Vector3 q)
        {
            Materials();
            var g = new GameObject("Quarters");
            g.transform.SetParent(parent, false);
            float ground = PaleLand.H(q.x, q.z) - 6;
            var m = new PaleMesh().Paint(Stone);
            m.At(new Vector3(0, ground - q.y, 0)); m.Shard(9, q.y - ground + 2, 4242, 7);
            m.At(new Vector3(0, -0.2f, 0)); m.Column(7.5f, 9, 1.2f, 9, true, true);
            m.At(new Vector3(-4, 0.9f, 0)); m.Column(3.0f, 2.6f, 11, 8, false);
            m.Paint(HatC).At(new Vector3(-4, 11.9f, 0)); m.Cone(3.4f, 7, 8);
            m.Make(g.transform, "Spire and tower", solid);
            var win = new PaleMesh().Paint(Windows);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 2;
                win.At(new Vector3(-4 + Mathf.Cos(a) * 2.75f, 4.3f + (i % 2) * 3.5f, Mathf.Sin(a) * 2.75f)); win.Cone(0.4f, 1.4f, 3);
            }
            // The door the warlock steps out of.
            win.At(new Vector3(-1.4f, 0.8f, 0)); win.Cone(0.9f, 3.2f, 4);
            win.Make(g.transform, "Windows", glow);
            var lg = new GameObject("Lamp"); lg.transform.SetParent(g.transform, false); lg.transform.localPosition = new Vector3(-1, 4, 0);
            var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.color = Windows; l.range = 30; l.intensity = 3; l.shadows = LightShadows.None;
            g.transform.position = q;
            return g;
        }

        // The Turn: a ring of pale monoliths in the hollow and a column of light.
        public override GameObject MakeTurnMarker(Transform parent, Vector3 at)
        {
            Materials();
            var m = new PaleMesh().Paint(Monolith);
            for (int i = 0; i < 9; i++)
            {
                float a = i / 9f * Mathf.PI * 2;
                m.At(new Vector3(Mathf.Cos(a) * 34, -1, Mathf.Sin(a) * 34)); m.Shard(1.4f, 9 + (i % 3) * 3, 900 + i, 4);
            }
            var g = m.Make(parent, "The Turn", iceSolid);
            var col = new PaleMesh().Paint(TurnLight);
            col.Lathe(new[] { new Vector2(5, 0), new Vector2(5, 600) }, 12);
            col.Make(g.transform, "Column of light", MakeColumnMat());
            g.transform.position = at;
            return g;
        }

        Material columnMat;
        Material MakeColumnMat()
        {
            if (columnMat) return columnMat;
            columnMat = Atlas("turn light", 0);
            columnMat.SetColor("_BaseColor", new Color(1, 1, 1, 0.12f));
            Emit(columnMat, TurnLight * 0.5f, false);
            Transparent(columnMat, 0.12f, true);
            return columnMat;
        }

        // ---- Creative extras -------------------------------------------------------------------------

        // Rime wisps: little frost spirits strung along good lines. Collect them.
        public override GameObject MakeWisp(Transform parent)
        {
            Materials();
            var m = new PaleMesh().Paint(Beam);
            m.Octa(0.32f);
            var go = m.Make(parent, "Rime wisp", glow);
            var halo = new PaleMesh().Paint(Eyes);
            halo.Rock(0.75f, 1, 0, 0);
            halo.Make(go.transform, "Halo", beamHalo ?? (beamHalo = MakeHalo()));
            return go;
        }
        Material beamHalo;
        Material MakeHalo()
        {
            var h = Atlas("wisp halo", 0);
            h.SetColor("_BaseColor", new Color(Eyes.r, Eyes.g, Eyes.b, 0.25f));
            Emit(h, Eyes * 0.5f, false);
            Transparent(h, 0.25f, true);
            return h;
        }

        // The Hoarwalker: a colossal horned figure that sometimes walks the ridges, only ever seen
        // as a shape in the fog. Harmless. Probably.
        public override GameObject MakeColossus(Transform parent)
        {
            Materials();
            var g = new GameObject("Hoarwalker");
            g.transform.SetParent(parent, false);
            var c = Hex(0x5a5274);
            var m = new PaleMesh().Paint(c);
            m.At(new Vector3(0, 1, 0)); m.Shard(9, 34, 77, 7);
            m.At(new Vector3(0, 55, 0)); m.Rock(6, 3, 0.2f, 0);
            foreach (int s in new[] { -1, 1 }) { m.At(new Vector3(s * 6, 56, 0), Quaternion.Euler(0, 0, s * 34), Vector3.one); m.Cone(1.6f, 16, 5); }
            m.Make(g.transform, "Body", solid);
            var eyes = new PaleMesh().Paint(Eyes);
            foreach (int s in new[] { -1, 1 }) { eyes.At(new Vector3(s * 2.4f, 56, 5.2f)); eyes.Octa(1.1f); }
            eyes.Make(g.transform, "Eyes", glow);
            foreach (int s in new[] { -1, 1 })
            {
                var leg = new PaleMesh().Paint(c).At(new Vector3(0, -22, 0)); leg.Column(2.2f, 3.2f, 22, 6);
                var lt = leg.Make(g.transform, s < 0 ? "Leg L" : "Leg R", solid).transform; lt.localPosition = new Vector3(s * 4.5f, 19, 0);
                var arm = new PaleMesh().Paint(c).At(new Vector3(0, -30, 0)); arm.Column(1.4f, 2.0f, 30, 6);
                var at = arm.Make(g.transform, s < 0 ? "Arm L" : "Arm R", solid).transform; at.localPosition = new Vector3(s * 11, 49, 0);
            }
            return g;
        }

        // ---- The floating pad on Haven Isle (the saucer parks here) ------------------------------------
        public override GameObject MakePad(Transform parent)
        {
            Materials();
            var g = new GameObject("Saucer pad");
            g.transform.SetParent(parent, false);
            var m = new PaleMesh().Paint(Stone);
            // A floating octagonal deck on an inverted crystal keel, so it reads as magic, not a jetty.
            m.Column(7.2f, 7.6f, 0.6f, 8, true, true);
            m.Paint(Color.Lerp(Stone, Color.black, 0.3f)).At(Vector3.zero, Quaternion.Euler(180, 0, 0), Vector3.one); m.Shard(5.5f, 7, 31, 8);
            m.Make(g.transform, "Deck", solid);
            var runes = new PaleMesh();
            for (int i = 0; i < 8; i++)
            {
                float a = (i + 0.5f) / 8 * Mathf.PI * 2;
                runes.Paint(RimLights[i % 3]).At(new Vector3(Mathf.Cos(a) * 6.6f, 0.62f, Mathf.Sin(a) * 6.6f)); runes.Octa(0.3f);
            }
            runes.Paint(Beam).At(new Vector3(0, 0.6f, 0)); runes.Ring(4.2f, 0.12f, 24, 3);
            runes.Make(g.transform, "Landing ring", glow);
            var keel = new PaleMesh().Paint(Ice).At(new Vector3(0, -6.5f, 0), Quaternion.Euler(180, 0, 0), Vector3.one);
            keel.Shard(1.2f, 3, 55, 5);
            keel.Make(g.transform, "Keel crystal", iceSolid);
            var lg = new GameObject("Pad glow"); lg.transform.SetParent(g.transform, false); lg.transform.localPosition = new Vector3(0, -2, 0);
            var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.color = IceGlow; l.range = 18; l.intensity = 2; l.shadows = LightShadows.None;
            return g;
        }
    }
}
