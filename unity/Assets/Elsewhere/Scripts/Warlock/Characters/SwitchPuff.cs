using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// The swap between warlocks: a cork-pop, a cloud of coloured smoke, sparkles, a spreading ring,
    /// and a shower of nonsense from whoever has just arrived (newspaper pages and sugar lumps for
    /// The Commuter; tiny pointed hats and spinning planets for The Committee) that tumbles, bounces
    /// once and shrinks away. Under a second and a half, and nothing stops moving while it plays.
    /// </summary>
    public static class SwitchPuff
    {
        public static void Play(Vector3 feet, WarlockAppearance.Slot slot)
        {
            Vector3 mid = feet + Vector3.up * 1.0f;
            Sfx.Play("pop", mid, 0.9f);
            MagicFx.Emit(mid, new MagicFx.Burst
            {
                count = 40, speed = 3.2f, speedJitter = 1.6f, size = 1.3f, life = 0.9f, gravity = -0.12f, drag = 3f,
                a = new Color(slot.Puff1.r, slot.Puff1.g, slot.Puff1.b, 0.55f), b = new Color(0.95f, 0.92f, 1f, 0.45f), radius = 0.5f
            });
            MagicFx.Emit(mid, new MagicFx.Burst
            {
                count = 60, speed = 6f, speedJitter = 3f, size = 0.16f, life = 0.8f, gravity = 0.4f, drag = 1.5f, glow = true,
                a = slot.Puff1 * 2.5f, b = slot.Puff2 * 2.5f, radius = 0.3f
            });
            MagicFx.Ring(feet + Vector3.up * 0.06f, Quaternion.identity, "orb", 0.4f, 3.2f, 0.45f, 0.05f);
            MagicFx.Flash(mid, slot.Puff1, 7f, 3f, 0.35f);

            // The nonsense.
            for (int i = 0; i < 9; i++)
            {
                var mb = new MeshBuilder();
                string mat;
                if (slot.Kind == WarlockKind.Commuter)
                {
                    if (i % 3 == 2) { mb.Slab(-0.045f, 0.045f, -0.045f, 0.045f, -0.045f, 0.045f); mat = "bonewhite"; }   // a sugar lump
                    else { mb.TriBoth(new Vector3(-0.18f, 0, -0.13f), new Vector3(0.18f, 0, -0.13f), new Vector3(0.18f, 0, 0.13f));
                           mb.TriBoth(new Vector3(-0.18f, 0, -0.13f), new Vector3(0.18f, 0, 0.13f), new Vector3(-0.18f, 0, 0.13f)); mat = "parchment"; }
                }
                else
                {
                    if (i % 2 == 0) { mb.Cone(Vector3.zero, 0.07f, 0.22f, 7); mat = "tomeplum"; }   // a gnome hat
                    else { mb.Sphere(Vector3.zero, 0.07f, 8, 5); mb.Torus(Vector3.zero, 0.12f, 0.012f, 14, 3); mat = "gold"; }   // a planet
                }
                var go = Build.Piece(null, "Switch nonsense", mb, mat, mid + Random.insideUnitSphere * 0.3f, Random.rotation, "a moment of nonsense");
                if (!go) continue;
                go.layer = 2;
                var bit = go.AddComponent<GagBit>();
                Vector3 dir = Quaternion.Euler(0f, i * 40f + Random.Range(-15f, 15f), 0f) * Vector3.forward;
                bit.vel = dir * Random.Range(2.5f, 4.5f) + Vector3.up * Random.Range(4f, 7f);
                bit.spin = Random.onUnitSphere * Random.Range(300f, 720f);
                bit.flutter = slot.Kind == WarlockKind.Commuter && i % 3 != 2;
            }
        }
    }

    /// <summary>A bit of nonsense flung out by the switching puff: tumbles, bounces once, shrinks away.</summary>
    public class GagBit : MonoBehaviour
    {
        public Vector3 vel, spin;
        public bool flutter;
        float t; bool bounced; Vector3 scale0;

        void Start() { scale0 = transform.localScale; }

        void Update()
        {
            float dt = Time.deltaTime;
            t += dt;
            vel += Vector3.up * (flutter ? -4f : -16f) * dt;
            if (flutter) vel = Vector3.Lerp(vel, new Vector3(Mathf.Sin(t * 7f) * 1.5f, vel.y, Mathf.Cos(t * 5f) * 1.5f), dt * 2f);
            Vector3 p = transform.position + vel * dt;
            float g = HavenIsle.HeightUnity(p.x, p.z);
            if (!bounced && p.y < g + 0.05f && vel.y < 0f && Mathf.Abs(p.y - g) < 2f) { vel.y = -vel.y * 0.45f; vel.x *= 0.6f; vel.z *= 0.6f; bounced = true; p.y = g + 0.05f; }
            transform.position = p;
            transform.rotation = Quaternion.Euler(spin * dt) * transform.rotation;
            if (t > 0.9f) transform.localScale = scale0 * Mathf.Clamp01(1f - (t - 0.9f) / 0.5f);
            if (t > 1.4f) Destroy(gameObject);
        }
    }
}
