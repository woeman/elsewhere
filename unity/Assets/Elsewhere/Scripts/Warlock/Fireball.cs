using UnityEngine;

namespace Elsewhere
{
    /// <summary>A placeholder fireball: flies straight, stops at the first collider, bursts and fades.</summary>
    public class Fireball : MonoBehaviour
    {
        Vector3 dir;
        float life = 3f, speed = 30f, burst = -1f;
        Light glow;
        /// <summary>Raised where a fireball bursts on something (the practice range listens).</summary>
        public static event System.Action<RaycastHit> Hit;

        public static void Cast(Vector3 start, Vector3 dir)
        {
            var mb = new MeshBuilder();
            mb.Sphere(Vector3.zero, 0.22f, 8, 5);
            var go = Build.Piece(null, "Fireball", mb, "fireball", start, Quaternion.identity, "spell");
            if (!go) return;
            go.layer = 2;
            Sfx.Play("fire-cast", start, 0.55f);
            var f = go.AddComponent<Fireball>();
            f.dir = dir.normalized;
            f.glow = go.AddComponent<Light>();
            f.glow.type = LightType.Point; f.glow.color = new Color(1f, 0.5f, 0.15f); f.glow.range = 6f; f.glow.intensity = 2f;
        }

        void Update()
        {
            if (burst >= 0f)
            {
                burst += Time.deltaTime;
                transform.localScale = Vector3.one * (1f + burst * 10f);
                if (glow) glow.intensity = Mathf.Max(0f, 4f - burst * 12f);
                if (burst > 0.35f) Destroy(gameObject);
                return;
            }
            float step = speed * Time.deltaTime;
            if (Physics.SphereCast(transform.position, 0.2f, dir, out var hit, step, ~(1 << 2), QueryTriggerInteraction.Ignore))
            {
                transform.position = hit.point;
                burst = 0f;
                Sfx.Play("fire-burst", hit.point, 0.75f);
                Hit?.Invoke(hit);
                // Small, but enough to send hens flapping and knock a bucket over.
                FarmReactions.Impact(hit.point, 3f, 0.4f, FarmReactions.Kind.Fire);
                foreach (var c in Physics.OverlapSphere(hit.point, 2.5f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                    if (c.attachedRigidbody && !c.attachedRigidbody.isKinematic)
                        c.attachedRigidbody.AddExplosionForce(7f, hit.point, 2.5f, 1f, ForceMode.VelocityChange);
                return;
            }
            transform.position += dir * step;
            life -= Time.deltaTime;
            if (life <= 0f) burst = 0f;
        }
    }
}
