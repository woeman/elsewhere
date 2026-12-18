using UnityEngine;

namespace Elsewhere.FuneralExpress
{
    /// <summary>
    /// Streams the entire dark otherworld smoothly backwards (-Z) in seamless lockstep with
    /// the scrolling GPU terrain shader so the train hurtles endlessly across the misty gorge.
    /// </summary>
    public class FuneralWorldScroller : MonoBehaviour
    {
        public FuneralTrainMotion trainMotion;
        public Material terrainMaterial;
        public Material waterMaterial;

        [Header("Endless Viaduct Bands")]
        public Transform[] viaductArches;
        public float viaductStep = 24f;
        public float viaductStartZ = -180f;

        public Transform[] sleepers;
        public float sleeperStep = 2.5f;
        public float sleeperStartZ = -110f;

        [Header("Ghostly Forest & Monolith Bands")]
        public Transform[] forestBands;
        public float forestStep = 26f;
        public float forestStartZ = -160f;

        [Header("Far Horizon Parallax Ridges")]
        public Transform[] horizonRidges;
        public float horizonStep = 64f;
        public float horizonStartZ = -260f;
        public float horizonParallax = 0.06f;

        static readonly int ScrollZId = Shader.PropertyToID("_ScrollZ");
        static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");

        void Update()
        {
            float scroll = trainMotion != null ? trainMotion.TrackScroll : Time.time * 38f;

            // GPU terrain & dark river surface scroll seamlessly with exact train speed
            if (terrainMaterial != null)
                terrainMaterial.SetFloat(ScrollZId, scroll);

            if (waterMaterial != null)
                waterMaterial.SetTextureOffset(BaseMapId, new Vector2(0f, Mathf.Repeat(scroll * 0.025f, 1f)));

            ScrollArray(viaductArches, viaductStep, viaductStartZ, scroll);
            ScrollArray(sleepers, sleeperStep, sleeperStartZ, scroll);
            ScrollArray(forestBands, forestStep, forestStartZ, scroll);
            ScrollArray(horizonRidges, horizonStep, horizonStartZ, scroll * horizonParallax);
        }

        static void ScrollArray(Transform[] items, float step, float startZ, float scroll)
        {
            if (items == null || items.Length == 0 || step <= 0.001f) return;
            float offset = Mathf.Repeat(scroll, step);
            for (int i = 0; i < items.Length; i++)
            {
                Transform tr = items[i];
                if (tr == null) continue;
                Vector3 p = tr.localPosition;
                p.z = startZ + (i + 1) * step - offset;
                tr.localPosition = p;
            }
        }
    }
}
