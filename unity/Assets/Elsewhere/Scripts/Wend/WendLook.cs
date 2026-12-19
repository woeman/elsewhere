using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// Materials for the Wend, made from the colours in WendArt (shader Resources/ElsewhereWendLit).
    /// If that shader can't load, falls back to a tinted copy of the island's stone material.
    /// </summary>
    public static class WendLook
    {
        static Shader shader;
        static bool tried;
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

        static Shader Sh()
        {
            if (!tried)
            {
                tried = true;
                shader = Resources.Load<Shader>("ElsewhereWendLit");
                if (shader != null && !shader.isSupported) shader = null;
                if (shader == null) Debug.LogWarning("Wend: ElsewhereWendLit shader unavailable, using the island's materials.");
            }
            return shader;
        }

        /// <summary>A lit, fogged colour. glow adds light of its own (eyes, runes, mushroom caps).</summary>
        public static Material Lit(Color colour, Color glow = default, bool twoSided = false, bool vertexColour = false, float selfLight = -1f)
        {
            if (selfLight < 0f) selfLight = WendArt.D.look.selfLight;
            string key = ColorUtility.ToHtmlStringRGB(colour) + ColorUtility.ToHtmlStringRGB(glow) + twoSided + vertexColour + selfLight.ToString("0.00");
            if (cache.TryGetValue(key, out var m) && m) return m;
            var sh = Sh();
            if (sh != null)
            {
                m = new Material(sh) { name = "Wend " + key };
                m.SetColor("_BaseColor", colour);
                m.SetColor("_EmissionColor", glow);
                m.SetFloat("_SelfLight", selfLight);
                m.SetFloat("_UseVertexColor", vertexColour ? 1f : 0f);
                m.SetFloat("_Cull", twoSided ? 0f : 2f);
            }
            else
            {
                m = new Material(Mats.Get("stone")) { name = "Wend " + key };
                m.SetColor("_BaseColor", colour);
                m.SetColor("_Color", colour);
                if (glow.maxColorComponent > 0.001f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", glow); }
                if (twoSided && m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
            }
            cache[key] = m;
            return m;
        }

        public static Material Lit(string hex) => Lit(WendArt.C(hex));
        /// <summary>Something that shines in its own colour (glows at full strength).</summary>
        public static Material Glow(string hex, float strength = 1.6f) { var c = WendArt.C(hex); return Lit(c, c * strength); }

        /// <summary>Destroys an object and the meshes made for it (chunks and creatures come and go all the time).</summary>
        public static void Kill(GameObject go)
        {
            if (!go) return;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh) Object.Destroy(mf.sharedMesh);
            Object.Destroy(go);
        }

        /// <summary>A mesh object with no collider (everything in the Wend is passable; the ship and board use circles).</summary>
        public static GameObject Piece(Transform parent, string name, MeshBuilder mb, Material mat)
        {
            if (mb == null || mb.IsEmpty) return null;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.layer = 2;
            go.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh(name);
            var rd = go.AddComponent<MeshRenderer>();
            rd.sharedMaterial = mat;
            rd.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<Passable>().why = "the Wend (sea props use circles, not colliders)";
            return go;
        }
    }
}
