using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Elsewhere
{
    /// <summary>
    /// Turns on post-processing for the game camera with a gentle bloom, so emissive things glow:
    /// the Commuter's ankle portals and tea, the Committee's planet, both signature spells, fireballs,
    /// fairies and lanterns. Only bright, emissive pixels bloom (threshold above 1), so ordinary
    /// stone, grass and skin look as before. Motion blur and film grain are pinned off.
    /// </summary>
    public static class Glow
    {
        public static void Setup(Camera cam)
        {
            if (!cam) return;
            var data = cam.GetUniversalAdditionalCameraData();
            if (data == null) return;
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            var go = new GameObject("Glow (bloom)");
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "Elsewhere glow";
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.75f);
            bloom.scatter.Override(0.68f);
            var blur = profile.Add<MotionBlur>(true);
            blur.intensity.Override(0f);
            var grain = profile.Add<FilmGrain>(true);
            grain.intensity.Override(0f);
            vol.sharedProfile = profile;
        }
    }
}
