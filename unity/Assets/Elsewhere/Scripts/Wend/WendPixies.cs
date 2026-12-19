using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// Will: "pixies joining us when we're surfing, so that the pixies are like flying behind us as a
    /// trail". While the warlock surfs they stream behind the board along the path he took, weaving,
    /// trailing sparkles; more join as the trick combo grows. Back aboard, they circle the masthead.
    /// </summary>
    public class WendPixies : MonoBehaviour
    {
        class Pixie { public Transform t, wl, wr; public float phase; public Color colour; }
        readonly List<Pixie> pixies = new List<Pixie>();
        readonly List<Vector3> trail = new List<Vector3>();
        Vector3 lastTrail; float trailDist; bool hadTrail;

        public static WendPixies Make(Transform parent)
        {
            var go = new GameObject("Wend pixies");
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<WendPixies>();
            p.Build();
            return p;
        }

        void Build()
        {
            var P = WendArt.D.pixies;
            for (int i = 0; i < P.count; i++)
            {
                var c = WendArt.C(P.colours[i % P.colours.Length]);
                var root = new GameObject("Pixie " + i).transform;
                root.SetParent(transform, false);
                var body = new MeshBuilder();
                body.Sphere(Vector3.zero, new Vector3(0.11f, 0.16f, 0.11f), 4, 2);
                WendLook.Piece(root, "Pixie body", body, WendLook.Lit(c, c * 2.5f));
                Transform Wing(float s)
                {
                    var w = new GameObject(s < 0 ? "Wing L" : "Wing R").transform;
                    w.SetParent(root, false);
                    var mb = new MeshBuilder();
                    mb.TriBoth(Vector3.zero, new Vector3(s * 0.34f, 0.24f, 0f), new Vector3(s * 0.3f, -0.1f, 0f));
                    WendLook.Piece(w, "Wing", mb, WendLook.Lit(c, c * 1.2f, true));
                    return w;
                }
                var px = new Pixie { t = root, wl = Wing(-1f), wr = Wing(1f), phase = Random.value * 10f, colour = c };
                // A soft glowing sparkle trail behind each one.
                MagicFx.Trail(root, c, Color.white, 14f, P.size * 0.5f, 0.9f, -0.05f, true, 0.2f);
                pixies.Add(px);
            }
        }

        /// <summary>surfer: where the warlock is (null when aboard). mast: the masthead to circle when aboard.</summary>
        public void Run(Vector3? surfer, Vector3 mast, int combo, Camera cam)
        {
            float dt = Time.deltaTime, t = Time.time;
            float spacing = WendArt.D.pixies.trailSpacing;
            if (surfer.HasValue)
            {
                Vector3 here = surfer.Value + Vector3.up * 1.1f;
                if (!hadTrail) { lastTrail = here; hadTrail = true; }
                trailDist += Vector3.Distance(here, lastTrail); lastTrail = here;
                if (trailDist > spacing || trail.Count == 0) { trail.Insert(0, here); trailDist = 0f; if (trail.Count > 80) trail.RemoveAt(trail.Count - 1); }
            }
            else { trail.Clear(); hadTrail = false; }
            int active = surfer.HasValue ? Mathf.Min(pixies.Count, 6 + combo * 2) : pixies.Count;
            for (int i = 0; i < pixies.Count; i++)
            {
                var p = pixies[i];
                float ph = p.phase + t;
                Vector3 target;
                if (surfer.HasValue && i < active && trail.Count > 2)
                {
                    target = trail[Mathf.Min(trail.Count - 1, 2 + i * 2)];
                    target += new Vector3(Mathf.Sin(ph * 2.3f + i) * (0.6f + i * 0.08f), Mathf.Sin(ph * 3.1f) * 0.5f + i * 0.07f, Mathf.Cos(ph * 2.1f + i) * (0.6f + i * 0.08f));
                }
                else
                {
                    float a = ph * 0.7f + i * (Mathf.PI * 2f / pixies.Count);
                    target = mast + new Vector3(Mathf.Cos(a) * (3f + i % 3), Mathf.Sin(ph * 1.7f) * 1.5f - i % 4, Mathf.Sin(a) * (3f + i % 3));
                }
                p.t.position = Vector3.Lerp(p.t.position, target, 1f - Mathf.Exp(-dt * (surfer.HasValue ? 7f : 2.5f)));
                if (cam) p.t.rotation = Quaternion.LookRotation(p.t.position - cam.transform.position);
                float flap = Mathf.Sin(t * 38f + i) * 50f;
                p.wl.localRotation = Quaternion.Euler(0f, flap, 0f);
                p.wr.localRotation = Quaternion.Euler(0f, -flap, 0f);
            }
        }

        /// <summary>A little cheer: every pixie bursts with sparkles (a trick landed).</summary>
        public void Cheer()
        {
            foreach (var p in pixies)
                MagicFx.Emit(p.t.position, new MagicFx.Burst { count = 8, speed = 3f, speedJitter = 1.5f, size = 0.35f, life = 0.9f, gravity = -0.1f, a = p.colour, b = Color.white, glow = true });
        }

        public Vector3 Gather() => pixies.Count > 0 ? pixies[0].t.position : transform.position;
    }
}
