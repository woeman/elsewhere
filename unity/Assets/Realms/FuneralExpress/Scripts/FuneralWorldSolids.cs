using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere.FuneralExpress
{
    /// <summary>
    /// Makes the world outside the train solid (Will, 18 Dec 2026: colliders on the trees, viaduct and ground).
    ///
    /// - Trees, monoliths, viaduct piers and bollards, horizon ridges and the sister train get mesh colliders,
    ///   and each moving group gets one kinematic Rigidbody so moving it every frame stays cheap.
    /// - The valley floor is drawn by a shader (FuneralTerrainScroll), so it has no mesh to collide with.
    ///   A small collider patch follows the warlock whenever he is off the train, shaped by the same height
    ///   formula as the shader, so he can land and walk on the banks.
    /// - The world scrolls past a train that stays put. When the warlock stands on scenery outside the train,
    ///   it carries him backwards with it, so trees don't slide through him. He is left behind, and the
    ///   realm controller's mist brings him back aboard once he is far enough back.
    ///
    /// Ghosts stay passable on purpose: the mourners and the trailing ghost coaches.
    /// </summary>
    public class FuneralWorldSolids : MonoBehaviour
    {
        /// <summary>Scenery parts that are solid, by the names the prefab factory gives them.</summary>
        static readonly HashSet<string> SolidParts = new HashSet<string>
        {
            "Trunk", "Canopy", "Boughs", "MonolithBody", "StonePiers", "ParapetBollard", "RidgeDome", "SisterIron", "SisterGlass"
        };

        [Header("Ground patch")]
        public float patchSize = 64f;
        public int patchCells = 32;
        [Tooltip("Inside this box the warlock is on or in the train, so the ground patch sleeps.")]
        public float trainHalfWidth = 4.6f, trainMinZ = -62f, trainMaxZ = 130f, trainMinY = 0.5f;

        FuneralWorldScroller scroller;
        WarlockController warlock;
        CharacterController body;
        readonly HashSet<Collider> moving = new HashSet<Collider>();

        Mesh groundMesh;
        MeshCollider groundCollider;
        Vector3[] groundVerts;
        float lastScroll;
        bool haveScroll;

        public void Setup(FuneralWorldScroller s, WarlockController w)
        {
            scroller = s;
            warlock = w;
            MakeGroupSolid(s.forestBands);
            MakeGroupSolid(s.viaductArches);
            MakeGroupSolid(s.horizonRidges);
            var sister = FindAnyObjectByType<FuneralSisterExpress>();
            if (sister != null) MakeGroupSolid(new[] { sister.transform });
            MakeGround();
        }

        void MakeGroupSolid(Transform[] roots)
        {
            if (roots == null) return;
            foreach (var root in roots)
            {
                if (root == null) continue;
                bool any = false;
                foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (!SolidParts.Contains(mf.name) || mf.sharedMesh == null) continue;
                    var go = mf.gameObject;
                    var fp = go.GetComponent<FuneralPassable>();
                    if (fp != null) Destroy(fp);
                    var p = go.GetComponent<Passable>();
                    if (p != null) Destroy(p);
                    var col = go.GetComponent<Collider>();
                    if (col == null)
                    {
                        var mc = go.AddComponent<MeshCollider>();
                        mc.sharedMesh = mf.sharedMesh;
                        col = mc;
                    }
                    moving.Add(col);
                    any = true;
                }
                if (any && root.GetComponent<Rigidbody>() == null)
                {
                    var rb = root.gameObject.AddComponent<Rigidbody>();
                    rb.isKinematic = true;
                    rb.useGravity = false;
                    rb.interpolation = RigidbodyInterpolation.None;
                }
            }
        }

        void MakeGround()
        {
            var go = new GameObject("ValleyGroundCollider");
            go.transform.SetParent(transform, false);
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            groundMesh = new Mesh { name = "Valley ground patch" };
            groundMesh.MarkDynamic();
            int n = patchCells + 1;
            groundVerts = new Vector3[n * n];
            var tris = new int[patchCells * patchCells * 6];
            int t = 0;
            for (int z = 0; z < patchCells; z++)
                for (int x = 0; x < patchCells; x++)
                {
                    int i = z * n + x;
                    tris[t++] = i; tris[t++] = i + n; tris[t++] = i + 1;
                    tris[t++] = i + 1; tris[t++] = i + n; tris[t++] = i + n + 1;
                }
            groundMesh.vertices = groundVerts;
            groundMesh.triangles = tris;
            groundCollider = go.AddComponent<MeshCollider>();
            groundCollider.cookingOptions = MeshColliderCookingOptions.None;
            groundCollider.enabled = false;
            moving.Add(groundCollider);
        }

        void Update()
        {
            if (scroller == null) return;
            if (warlock == null) warlock = WarlockController.Current;
            if (warlock == null) return;
            if (body == null) body = warlock.GetComponent<CharacterController>();

            float scroll = scroller.trainMotion != null ? scroller.trainMotion.TrackScroll : Time.time * 38f;
            float delta = haveScroll ? scroll - lastScroll : 0f;
            lastScroll = scroll;
            haveScroll = true;

            Vector3 p = warlock.transform.position;
            bool onTrain = Mathf.Abs(p.x) < trainHalfWidth && p.z > trainMinZ && p.z < trainMaxZ && p.y > trainMinY;

            // Standing on scenery: it carries him backwards with it.
            if (!onTrain && delta > 0f && body != null && body.enabled && warlock.Riding == null && StandingOnScenery(p))
                body.Move(new Vector3(0f, -0.05f, -delta)); // a touch down keeps him grounded for his own controller

            UpdateGround(onTrain ? (Vector3?)null : warlock.transform.position, scroll);
        }

        bool StandingOnScenery(Vector3 feet)
        {
            if (!body.isGrounded) return false;
            if (Physics.SphereCast(feet + Vector3.up * 0.5f, 0.3f, Vector3.down, out var hit, 0.8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return moving.Contains(hit.collider);
            return false;
        }

        void UpdateGround(Vector3? around, float scroll)
        {
            if (around == null)
            {
                if (groundCollider.enabled) groundCollider.enabled = false;
                return;
            }
            Vector3 c = around.Value;
            // Only worth shaping when he is near the valley floor (it lies between about -15 m and +17 m).
            if (c.y > 40f) { if (groundCollider.enabled) groundCollider.enabled = false; return; }

            int n = patchCells + 1;
            float step = patchSize / patchCells;
            float x0 = Mathf.Round(c.x / step) * step - patchSize * 0.5f;
            float z0 = c.z - patchSize * 0.5f;
            for (int iz = 0; iz < n; iz++)
                for (int ix = 0; ix < n; ix++)
                {
                    float x = x0 + ix * step, z = z0 + iz * step;
                    groundVerts[iz * n + ix] = new Vector3(x, TerrainHeight(x, z + scroll), z);
                }
            groundMesh.vertices = groundVerts;
            groundMesh.RecalculateBounds();
            groundCollider.sharedMesh = null;
            groundCollider.sharedMesh = groundMesh;
            if (!groundCollider.enabled) groundCollider.enabled = true;
        }

        // ---- The same height formula as FuneralTerrainScroll.shader (keep the two in step) ----

        static float Frac(float v) => v - Mathf.Floor(v);

        static float Hash21(float px, float py)
        {
            float ax = Frac(px * 0.1031f), ay = Frac(py * 0.1031f), az = Frac(px * 0.1031f);
            float d = ax * (ay + 33.33f) + ay * (az + 33.33f) + az * (ax + 33.33f);
            ax += d; ay += d; az += d;
            return Frac((ax + ay) * az);
        }

        static float Noise2D(float px, float py)
        {
            float ix = Mathf.Floor(px), iy = Mathf.Floor(py);
            float fx = px - ix, fy = py - iy;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            float a = Hash21(ix, iy), b = Hash21(ix + 1f, iy), c = Hash21(ix, iy + 1f), d = Hash21(ix + 1f, iy + 1f);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        static float SmoothStep(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        static float BankProfile(float x)
        {
            float leftBank = SmoothStep(8f, 20f, -x);
            float rightBank = SmoothStep(23.5f, 36f, x);
            float outerDist = x < 0f ? -x : Mathf.Max(0f, x - 16.5f);
            float outerRise = SmoothStep(26f, 115f, outerDist);
            float bank = Mathf.Max(leftBank, rightBank);
            return -12.4f + bank * 11.2f + outerRise * 14.5f;
        }

        /// <summary>Ground height at a world x and a scrolled z (world z plus the track scroll), as the shader draws it.</summary>
        public static float TerrainHeight(float x, float sz)
        {
            float n1 = (Noise2D(x * 0.032f, sz * 0.032f) - 0.5f) * 3.6f;
            float n2 = (Noise2D(x * 0.095f + 17.3f, sz * 0.095f + 17.3f) - 0.5f) * 1.1f;
            return BankProfile(x) + n1 + n2;
        }
    }
}
