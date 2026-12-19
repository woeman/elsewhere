using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// Copies of the palette's materials that the fog doesn't touch (shader Resources/ElsewhereNoFog),
    /// for things high in the sky. They follow the theme like the ordinary ones. If the shader can't
    /// load, the ordinary fogged material is used instead.
    /// </summary>
    public static class NoFog
    {
        static Shader shader;
        static bool tried;
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

        public static Material Get(string key)
        {
            if (!tried)
            {
                tried = true;
                shader = Resources.Load<Shader>("ElsewhereNoFog");
                if (shader != null && !shader.isSupported) shader = null;
                Look.Changed += _ => Refresh();
            }
            if (shader == null) return Mats.Get(key);
            if (cache.TryGetValue(key, out var m)) return m;
            m = new Material(shader) { name = key + " (no fog)" };
            cache[key] = m;
            Copy(key, m);
            return m;
        }

        /// <summary>A plain colour with its own glow, no palette key (stars, far planets).</summary>
        public static Material Plain(Color colour, Color glow)
        {
            if (!tried) Get("stone");
            Material m = shader != null ? new Material(shader) : new Material(Mats.Get("stone"));
            m.SetColor("_BaseColor", colour);
            m.SetColor("_EmissionColor", glow);
            if (shader == null) m.EnableKeyword("_EMISSION");
            return m;
        }

        static void Copy(string key, Material m)
        {
            var src = Mats.Get(key);
            m.SetColor("_BaseColor", src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : Color.white);
            m.SetColor("_EmissionColor", src.HasProperty("_EmissionColor") && src.IsKeywordEnabled("_EMISSION") ? src.GetColor("_EmissionColor") : Color.black);
        }

        static void Refresh() { foreach (var kv in cache) Copy(kv.Key, kv.Value); }
    }
}
