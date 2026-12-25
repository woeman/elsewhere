#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace Elsewhere.EditorTools
{
    /// <summary>
    /// Makes test builds quick (ElsewhereBuild.MacCheck). URP's Lit shaders are on the always-included list, because
    /// the island's materials are made in code, so Unity compiles every combination of their options: thousands of
    /// them, which took hours on Will's MacBook. This drops the options nothing in the game switches on. The list
    /// was checked against every material and script on 25 Dec 2026: if a material starts using one of these
    /// (a detail map, alpha clipping, a metallic map), take it off, or the material will look plain in a test build.
    /// Ordinary builds are left alone.
    /// </summary>
    class QuickBuildStripper : IPreprocessShaders
    {
        public static bool On;
        public static int Dropped, Kept;

        static readonly HashSet<string> Unused = new HashSet<string>
        {
            "_PARALLAXMAP", "_DETAIL_MULX2", "_DETAIL_SCALED", "_ALPHATEST_ON", "_ALPHAMODULATE_ON", "_METALLICSPECGLOSSMAP", "_SPECGLOSSMAP",
            "_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A", "_GLOSSINESS_FROM_BASE_ALPHA", "_OCCLUSIONMAP", "_SPECULARHIGHLIGHTS_OFF", "_ENVIRONMENTREFLECTIONS_OFF",
            "_SPECULAR_SETUP", "_RECEIVE_SHADOWS_OFF", "_FLIPBOOKBLENDING_ON", "_SOFTPARTICLES_ON", "_FADING_ON", "_DISTORTION_ON",
            "DIRLIGHTMAP_COMBINED", "DYNAMICLIGHTMAP_ON", "SHADOWS_SHADOWMASK", "LIGHTMAP_SHADOW_MIXING", "LOD_FADE_CROSSFADE", "DOTS_INSTANCING_ON",
            "_LIGHT_COOKIES", "_LIGHT_LAYERS", "_WRITE_RENDERING_LAYERS", "_DBUFFER_MRT1", "_DBUFFER_MRT2", "_DBUFFER_MRT3", "FOG_EXP", "DEBUG_DISPLAY", "EDITOR_VISUALIZATION",
        };

        public int callbackOrder => 0;

        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> data)
        {
            if (!On || !shader.name.StartsWith("Universal Render Pipeline/")) return;
            for (int i = data.Count - 1; i >= 0; i--)
            {
                bool drop = snippet.passType == PassType.Meta;
                if (!drop)
                    foreach (var k in data[i].shaderKeywordSet.GetShaderKeywords())
                        if (Unused.Contains(k.name)) { drop = true; break; }
                if (drop) { data.RemoveAt(i); Dropped++; } else Kept++;
            }
        }
    }
}
#endif
