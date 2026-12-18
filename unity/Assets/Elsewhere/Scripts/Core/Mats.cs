using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Elsewhere
{
    public enum Theme { GothicNight = 0, SunnyFarm = 1, Psychedelic = 2 }

    /// <summary>
    /// Shared materials by name. Each name has a colour per theme, so switching theme
    /// recolours the whole island without rebuilding it. Every number here is a first guess
    /// for a block-out: ChatGPT's look for the game replaces it later.
    /// </summary>
    public static class Mats
    {
        struct Swatch
        {
            public Color[] col;      // per theme
            public Color[] emit;     // per theme (black = none)
            public float smooth;
        }

        static readonly Dictionary<string, Swatch> swatches = new Dictionary<string, Swatch>();
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        public static Theme Current { get; private set; } = Theme.GothicNight;
        public static int ThemeCount => 3;

        static Color C(float r, float g, float b) => new Color(r, g, b);
        static void D(string key, Color gothic, Color sunny, Color psy, float smooth = 0.15f)
            => swatches[key] = new Swatch { col = new[] { gothic, sunny, psy }, emit = new[] { Color.black, Color.black, Color.black }, smooth = smooth };
        static void E(string key, Color gothic, Color sunny, Color psy, Color eG, Color eS, Color eP, float smooth = 0.3f)
            => swatches[key] = new Swatch { col = new[] { gothic, sunny, psy }, emit = new[] { eG, eS, eP }, smooth = smooth };

        static Mats()
        {
            // Farm and homestead
            D("stone", C(.47f, .45f, .44f), C(.80f, .70f, .55f), C(.55f, .40f, .70f));
            D("slate", C(.16f, .15f, .20f), C(.42f, .28f, .22f), C(.20f, .10f, .35f));
            D("trim", C(.70f, .68f, .66f), C(.95f, .93f, .88f), C(.95f, .80f, 1f));
            D("wood", C(.30f, .21f, .15f), C(.52f, .36f, .22f), C(.40f, .18f, .30f));
            D("darkwood", C(.17f, .12f, .09f), C(.33f, .22f, .14f), C(.20f, .08f, .20f));
            D("barnred", C(.38f, .10f, .10f), C(.66f, .18f, .12f), C(.85f, .10f, .40f));
            E("glass", C(.35f, .48f, .50f), C(.70f, .88f, .85f), C(.40f, .95f, .90f), C(.02f, .05f, .06f), C(0, 0, 0), C(.05f, .30f, .30f), .8f);
            D("soil", C(.20f, .15f, .12f), C(.36f, .25f, .17f), C(.25f, .10f, .25f));
            D("leaf", C(.13f, .24f, .17f), C(.30f, .55f, .22f), C(.10f, .70f, .55f));
            D("pine", C(.07f, .14f, .13f), C(.16f, .36f, .22f), C(.05f, .35f, .45f));
            D("bark", C(.20f, .15f, .13f), C(.38f, .27f, .18f), C(.30f, .15f, .25f));
            D("wheat", C(.55f, .46f, .26f), C(.92f, .76f, .35f), C(1f, .55f, .20f));
            D("corn", C(.25f, .33f, .16f), C(.45f, .62f, .22f), C(.15f, .85f, .40f));
            D("sunhead", C(.60f, .45f, .10f), C(1f, .80f, .10f), C(1f, .20f, .60f));
            D("pumpkin", C(.55f, .25f, .08f), C(.95f, .50f, .10f), C(1f, .45f, 0f));
            D("vine", C(.15f, .24f, .13f), C(.28f, .45f, .18f), C(.45f, .15f, .65f));
            D("lavender", C(.35f, .28f, .48f), C(.62f, .50f, .82f), C(.80f, .30f, 1f));
            D("wool", C(.70f, .70f, .70f), C(.95f, .94f, .90f), C(.95f, .85f, 1f));
            D("hide", C(.25f, .16f, .12f), C(.48f, .30f, .20f), C(.30f, .15f, .45f));
            D("rope", C(.38f, .32f, .22f), C(.62f, .52f, .36f), C(.70f, .45f, .30f));
            D("iron", C(.10f, .10f, .11f), C(.20f, .20f, .22f), C(.15f, .10f, .20f), .5f);

            // Water
            D("sea", C(.03f, .09f, .12f), C(.10f, .38f, .52f), C(.10f, .05f, .30f), .92f);
            D("lagoon", C(.05f, .16f, .18f), C(.20f, .55f, .58f), C(.30f, .10f, .55f), .92f);
            E("falls", C(.55f, .65f, .72f), C(.85f, .95f, 1f), C(.80f, .50f, 1f), C(.10f, .14f, .18f), C(.20f, .25f, .30f), C(.40f, .10f, .60f), .7f);

            // Castle and cliff
            // Pristine white castle (Will, 18 Dec 2026): pale limestone, ivory dressings, blue-grey lead roofs.
            D("castle", C(.80f, .80f, .78f), C(.97f, .96f, .93f), C(.95f, .92f, 1f), .25f);
            D("castledark", C(.66f, .65f, .62f), C(.86f, .84f, .78f), C(.85f, .78f, .98f), .3f);
            D("castleroof", C(.22f, .26f, .33f), C(.46f, .53f, .62f), C(.42f, .34f, .78f), .45f);
            // The old dark stone, kept for the dungeon and ruins.
            // Tree pass and fairies.
            D("birch", C(.62f, .62f, .60f), C(.90f, .89f, .85f), C(.85f, .85f, 1f), .2f);
            D("birchleaf", C(.20f, .30f, .16f), C(.52f, .70f, .30f), C(.30f, .90f, .60f));
            D("blossom", C(.50f, .30f, .38f), C(.98f, .72f, .80f), C(1f, .45f, .85f), .1f);
            D("faeleaf", C(.16f, .10f, .26f), C(.36f, .55f, .52f), C(.55f, .20f, .80f));
            D("fern", C(.10f, .20f, .12f), C(.25f, .48f, .20f), C(.10f, .55f, .40f));
            E("glowcap", C(.20f, .70f, .70f), C(.50f, .90f, .80f), C(.90f, .40f, 1f), C(.3f, 1.4f, 1.5f), C(.2f, .7f, .6f), C(1.5f, .5f, 2.0f), .5f);
            E("fairygold", C(1f, .90f, .55f), C(1f, .92f, .60f), C(1f, .85f, .40f), C(4f, 3.2f, 1.4f), C(3f, 2.5f, 1.1f), C(4f, 3f, 1f), .2f);
            E("fairyteal", C(.55f, 1f, .95f), C(.60f, 1f, .95f), C(.50f, 1f, 1f), C(1.2f, 3.8f, 3.6f), C(1f, 2.8f, 2.7f), C(1f, 4f, 4f), .2f);
            E("fairyrose", C(1f, .60f, .85f), C(1f, .65f, .85f), C(1f, .50f, 1f), C(3.8f, 1.4f, 3f), C(2.8f, 1.1f, 2.2f), C(4f, 1f, 4f), .2f);
            E("fairylime", C(.80f, 1f, .55f), C(.85f, 1f, .60f), C(.70f, 1f, .40f), C(2.6f, 4f, 1.2f), C(2f, 3f, .9f), C(2.5f, 4f, 1f), .2f);
            // The Garden of Sleeping Gods (a realm, so the same in every theme): moss, slate-teal stone, honey and crimson.
            void Same(string k, Color c, float sm = .15f) => D(k, c, c, c, sm);
            void Glow(string k, Color c, Color e, float sm = .3f) => E(k, c, c, c, e, e, e, sm);
            Same("gmoss", C(.16f, .22f, .15f), .05f);
            Same("gearth", C(.13f, .15f, .13f), .05f);
            Same("godstone", C(.38f, .42f, .41f), .08f);
            Same("godmoss", C(.20f, .28f, .19f), .05f);
            Same("stalk", C(.72f, .64f, .50f), .2f);
            Same("cap", C(.42f, .24f, .17f), .35f);
            Glow("gills", C(.85f, .72f, .50f), C(.55f, .40f, .18f), .3f);
            Same("gmirror", C(.10f, .14f, .15f), .97f);
            Glow("dew", C(.75f, .90f, .95f), C(.4f, .6f, .7f), .95f);
            Same("ebony", C(.05f, .05f, .06f), .75f);
            Glow("crimson", C(.78f, .09f, .24f), C(2.4f, .25f, .55f), .4f);
            Same("crimsondim", C(.30f, .06f, .10f), .3f);
            Same("reed", C(.48f, .45f, .30f), .1f);
            Same("rotwood", C(.24f, .20f, .16f), .05f);
            Same("bonewhite", C(.78f, .76f, .70f), .25f);
            Same("featherstone", C(.62f, .64f, .62f), .15f);
            // Book bindings and pages for the castle library.
            D("tomered", C(.30f, .05f, .06f), C(.55f, .10f, .10f), C(.70f, .05f, .35f), .35f);
            D("tomegreen", C(.06f, .18f, .10f), C(.14f, .36f, .20f), C(.10f, .55f, .40f), .35f);
            D("tomeblue", C(.06f, .09f, .22f), C(.14f, .20f, .45f), C(.25f, .15f, .70f), .35f);
            D("tomeplum", C(.18f, .06f, .20f), C(.36f, .12f, .38f), C(.55f, .10f, .65f), .4f);
            D("parchment", C(.70f, .64f, .50f), C(.94f, .88f, .72f), C(1f, .92f, .85f), .1f);
            D("dungeonstone", C(.13f, .13f, .16f), C(.40f, .38f, .36f), C(.18f, .10f, .30f));
            D("flagstone", C(.20f, .20f, .22f), C(.55f, .52f, .48f), C(.28f, .18f, .40f));
            D("snowstone", C(.62f, .66f, .70f), C(.78f, .75f, .70f), C(.75f, .70f, .95f));
            D("cliff", C(.20f, .19f, .22f), C(.48f, .42f, .38f), C(.30f, .15f, .40f));
            D("basalt", C(.11f, .11f, .13f), C(.25f, .23f, .24f), C(.15f, .08f, .22f));
            D("obsidian", C(.03f, .02f, .05f), C(.08f, .07f, .10f), C(.05f, .02f, .10f), .9f);
            D("banner", C(.30f, .04f, .07f), C(.55f, .10f, .12f), C(.70f, .05f, .55f));
            D("gold", C(.45f, .34f, .12f), C(.85f, .66f, .25f), C(1f, .80f, .30f), .6f);
            D("cobweb", C(.55f, .57f, .60f), C(.80f, .80f, .80f), C(.80f, .70f, .95f));
            D("bone", C(.62f, .58f, .50f), C(.85f, .80f, .70f), C(.90f, .85f, 1f));
            D("damp", C(.10f, .12f, .12f), C(.26f, .26f, .25f), C(.12f, .10f, .18f), .65f);
            E("lancet", C(.12f, .20f, .26f), C(.50f, .60f, .70f), C(.30f, .10f, .40f), C(.20f, .45f, .55f), C(.10f, .12f, .15f), C(.70f, .20f, .90f), .6f);
            E("rose", C(.30f, .08f, .12f), C(.60f, .30f, .30f), C(.60f, .10f, .50f), C(.60f, .12f, .25f), C(.20f, .08f, .10f), C(.90f, .20f, .80f), .6f);
            E("flame", C(1f, .55f, .20f), C(1f, .60f, .25f), C(.40f, 1f, .60f), C(2.4f, 1.1f, .35f), C(2.2f, 1.0f, .30f), C(.6f, 2.4f, 1.2f), .2f);
            E("arcane", C(.20f, .80f, .85f), C(.30f, .80f, .90f), C(1f, .30f, .90f), C(.6f, 2.2f, 2.4f), C(.4f, 1.4f, 1.6f), C(2.4f, .6f, 2.2f), .6f);
            E("runes", C(.10f, .25f, .15f), C(.15f, .30f, .20f), C(.30f, .10f, .30f), C(.25f, 1.1f, .45f), C(.10f, .40f, .20f), C(1.2f, .25f, 1.0f), .4f);
            E("eyes", C(.80f, .10f, .10f), C(.40f, .10f, .10f), C(.20f, 1f, .40f), C(2.5f, .2f, .2f), C(.6f, .1f, .1f), C(.4f, 2.5f, .8f), .5f);
            E("altar", C(.30f, .04f, .07f), C(.40f, .12f, .12f), C(.50f, .05f, .40f), C(.35f, .02f, .05f), C(.05f, 0, 0), C(.6f, .05f, .5f), .5f);
            E("lantern", C(1f, .85f, .55f), C(1f, .90f, .60f), C(.70f, 1f, .90f), C(2.0f, 1.6f, .9f), C(.8f, .7f, .4f), C(1.2f, 2.2f, 1.8f), .3f);
            E("window", C(.90f, .60f, .30f), C(.80f, .85f, .90f), C(1f, .50f, .90f), C(1.5f, .8f, .3f), C(.05f, .05f, .06f), C(1.6f, .5f, 1.4f), .5f);

            // The warlock placeholder
            D("robe", C(.17f, .09f, .25f), C(.30f, .16f, .42f), C(.12f, .05f, .30f), .2f);
            D("hood", C(.09f, .06f, .12f), C(.18f, .10f, .25f), C(.06f, .02f, .15f), .2f);
            D("skin", C(.70f, .62f, .58f), C(.85f, .72f, .62f), C(.65f, .80f, .90f), .3f);
            // The mushroom warlock (Will, 18 Dec 2026: cone body, bulbous head, mushroom hat, huge grin).
            D("capred", C(.45f, .06f, .08f), C(.85f, .14f, .12f), C(.95f, .10f, .75f), .45f);
            D("capspot", C(.78f, .74f, .66f), C(.98f, .95f, .86f), C(1f, .95f, .55f), .3f);
            D("gills", C(.42f, .36f, .30f), C(.80f, .72f, .58f), C(.55f, .35f, .75f));
            D("mouth", C(.10f, .02f, .04f), C(.30f, .05f, .08f), C(.20f, .02f, .25f));
            D("teeth", C(.85f, .84f, .78f), C(1f, 1f, .96f), C(1f, 1f, 1f), .6f);
            D("blush", C(.70f, .30f, .32f), C(1f, .52f, .55f), C(1f, .40f, .85f), .2f);
            D("nose", C(.72f, .42f, .40f), C(.98f, .58f, .52f), C(1f, .55f, .30f), .5f);
            // The frog warlock (Will, 18 Dec 2026: a frog in a wizard's cloak, bloodshot drooping eyes).
            D("beard", C(.62f,.62f,.60f), C(.95f,.95f,.92f), C(.85f,.95f,1f), .2f);
            D("mug", C(.60f,.30f,.22f), C(.86f,.38f,.26f), C(1f,.45f,.30f), .6f);
            D("tea", C(.22f,.12f,.05f), C(.42f,.24f,.10f), C(.50f,.30f,.10f), .8f);
            D("frog", C(.24f, .34f, .14f), C(.52f, .66f, .28f), C(.30f, .88f, .40f), .35f);
            D("froglight", C(.55f, .55f, .40f), C(.93f, .90f, .66f), C(.95f, .95f, .60f), .3f);
            D("frogdark", C(.10f, .16f, .07f), C(.24f, .32f, .13f), C(.10f, .40f, .20f), .3f);
            D("bloodshot", C(.70f, .34f, .34f), C(.96f, .58f, .56f), C(1f, .52f, .66f), .7f);
            D("vein", C(.45f, .03f, .05f), C(.82f, .07f, .09f), C(1f, .10f, .30f), .5f);
            D("cloak", C(.24f, .07f, .27f), C(.48f, .17f, .47f), C(.55f, .10f, .75f), .25f);
            D("cloakin", C(.12f, .03f, .14f), C(.28f, .09f, .28f), C(.30f, .05f, .45f), .2f);
            D("stargold", C(.62f, .48f, .12f), C(1f, .82f, .22f), C(1f, .90f, .30f), .5f);
            // The dragon that circles the island (Will, 18 Dec 2026).
            D("dragon", C(.12f, .30f, .14f), C(.20f, .48f, .20f), C(.20f, .62f, .25f), .45f);
            D("dragonbelly", C(.40f, .32f, .20f), C(.80f, .66f, .40f), C(.95f, .55f, .20f), .3f);
            D("wing", C(.08f, .20f, .10f), C(.30f, .52f, .22f), C(.15f, .45f, .20f), .25f);
            D("pupil", C(.02f, .02f, .03f), C(.04f, .04f, .05f), C(.05f, .02f, .10f), .8f);
            E("orb", C(.30f, 1f, .55f), C(.30f, 1f, .55f), C(1f, .40f, .95f), C(.6f, 2.4f, 1.1f), C(.5f, 2.0f, .9f), C(2.4f, .7f, 2.2f), .7f);
            D("plumage", C(.03f, .04f, .04f), C(.06f, .07f, .07f), C(.08f, .04f, .14f), .65f);
            D("plumagesheen", C(.03f, .08f, .07f), C(.05f, .16f, .14f), C(.20f, .05f, .30f), .75f);
            D("comb", C(.45f, .04f, .05f), C(.85f, .10f, .08f), C(1f, .10f, .40f), .35f);
            D("beak", C(.55f, .42f, .12f), C(.95f, .74f, .24f), C(1f, .70f, .20f), .5f);
            D("cowpatch", C(.04f, .04f, .05f), C(.10f, .09f, .09f), C(.20f, .05f, .30f), .2f);
            D("cowwhite", C(.62f, .60f, .58f), C(.96f, .94f, .90f), C(.95f, .85f, 1f), .2f);
            D("dress", C(.10f, .14f, .20f), C(.20f, .34f, .50f), C(.30f, .10f, .55f), .2f);
            D("apron", C(.62f, .60f, .55f), C(.95f, .92f, .84f), C(.95f, .90f, 1f), .2f);
            D("hair", C(.30f, .12f, .06f), C(.62f, .28f, .12f), C(.95f, .30f, .20f), .35f);
            D("foam", C(.80f, .78f, .72f), C(1f, .98f, .92f), C(1f, .95f, 1f), .3f);
            D("ale", C(.45f, .26f, .06f), C(.80f, .52f, .14f), C(.95f, .60f, .10f), .6f);
            E("angryeye", C(1f, .10f, .05f), C(1f, .10f, .05f), C(1f, .10f, .05f), C(4f, .3f, .15f), C(4f, .3f, .15f), C(4f, .3f, .15f), .8f);
            E("fireball", C(1f, .50f, .15f), C(1f, .50f, .15f), C(.70f, .30f, 1f), C(4f, 1.6f, .4f), C(4f, 1.6f, .4f), C(2.5f, .8f, 4f), .2f);
            // The playable warlocks' signature spells (glow the same in every theme).
            E("teawater", C(.20f, .85f, .85f), C(.20f, .85f, .85f), C(.20f, .85f, .85f), C(.6f, 2.6f, 2.6f), C(.5f, 2.2f, 2.2f), C(.6f, 2.6f, 2.6f), .9f);
            E("koigold", C(1f, .70f, .20f), C(1f, .70f, .20f), C(1f, .70f, .20f), C(3.2f, 2f, .5f), C(2.6f, 1.6f, .4f), C(3.2f, 2f, .5f), .8f);
            E("koiscale", C(1f, .52f, .12f), C(1f, .52f, .12f), C(1f, .52f, .12f), C(.9f, .42f, .06f), C(.7f, .32f, .05f), C(.9f, .42f, .06f), .85f);
            E("koifin", C(1f, .93f, .82f), C(1f, .93f, .82f), C(1f, .93f, .82f), C(.7f, .55f, .3f), C(.5f, .4f, .2f), C(.7f, .55f, .3f), .6f);
            E("nova", C(.70f, .35f, 1f), C(.70f, .35f, 1f), C(.70f, .35f, 1f), C(2.6f, 1.1f, 4f), C(2.2f, .9f, 3.4f), C(2.6f, 1.1f, 4f), .7f);
            E("starlight", C(1f, .85f, .45f), C(1f, .85f, .45f), C(1f, .85f, .45f), C(4f, 3.2f, 1.4f), C(3.4f, 2.6f, 1.1f), C(4f, 3.2f, 1.4f), .6f);
            D("voidwell", C(.03f, .01f, .06f), C(.05f, .02f, .09f), C(.05f, .02f, .09f), .95f);
        }

        static Shader litShader;
        static Shader Lit()
        {
            if (litShader != null) return litShader;
            bool urp = GraphicsSettings.currentRenderPipeline != null;
            litShader = Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard");
            if (litShader == null) litShader = Shader.Find("Standard");
            return litShader;
        }

        public static Material Get(string key)
        {
            if (cache.TryGetValue(key, out var m)) return m;
            m = new Material(Lit()) { name = "Elsewhere " + key };
            if (!swatches.ContainsKey(key))
            {
                Debug.LogWarning("Elsewhere: no swatch called " + key + ", using magenta.");
                D(key, Color.magenta, Color.magenta, Color.magenta);
            }
            cache[key] = m;
            Paint(key, m, Current);
            return m;
        }

        /// <summary>A textured material that keeps its texture (the terrain).</summary>
        public static Material Textured(string name, Texture2D tex, float smooth = 0.05f)
        {
            var m = new Material(Lit()) { name = name, mainTexture = tex };
            m.SetColor("_BaseColor", Color.white);
            m.SetColor("_Color", Color.white);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Glossiness", smooth);
            return m;
        }

        static void Paint(string key, Material m, Theme t)
        {
            var s = swatches[key];
            int i = (int)t;
            m.SetColor("_BaseColor", s.col[i]);
            m.SetColor("_Color", s.col[i]);
            m.SetFloat("_Smoothness", s.smooth);
            m.SetFloat("_Glossiness", s.smooth);
            Color e = s.emit[i];
            if (e.maxColorComponent > 0.001f)
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else m.DisableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", e);
        }

        public static void SetTheme(Theme t)
        {
            Current = t;
            foreach (var kv in cache) Paint(kv.Key, kv.Value, t);
        }

        public static Color Base(string key) => swatches[key].col[(int)Current];
    }
}
