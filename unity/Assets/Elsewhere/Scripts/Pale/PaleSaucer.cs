using UnityEngine;

namespace Elsewhere.Pale
{
    /// <summary>
    /// The one-person flying saucer: fly anywhere over the Pale, drop out at any point, and call it back
    /// to beam you up. Mechanics only (the look is the art pack's SaucerLook). Same numbers as saucer.js.
    /// </summary>
    public class PaleSaucer
    {
        public const float MinClear = 14, MaxAlt = 260;
        public Vector3 pos, vel;
        public float yaw, bank, pitch, hoverAlt = 55;   // yaw 0 = looking down the mountain (+z)

        public Vector3 Forward => new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw));

        /// <summary>throttle, turn (+ = right), lift: -1..1; boost doubles the top speed.</summary>
        public void Fly(float dt, float throttle, float turn, float lift, bool boost)
        {
            yaw += turn * 1.5f * dt;
            float top = boost ? 85 : 42;
            Vector3 want = Forward * (throttle * top);
            float k = Mathf.Min(1, dt * 1.6f);
            vel.x += (want.x - vel.x) * k;
            vel.z += (want.z - vel.z) * k;
            hoverAlt = Mathf.Clamp(hoverAlt + lift * 30 * dt, MinClear, MaxAlt);
            // Look ahead so it rises before ridges, not into them.
            Vector3 ahead = pos + vel * 1.2f;
            float g = Mathf.Max(PaleLand.H(pos.x, pos.z), PaleLand.H(ahead.x, ahead.z));
            vel.y += ((g + hoverAlt - pos.y) * 1.6f - vel.y) * Mathf.Min(1, dt * 2.5f);
            pos += vel * dt;
            float floor = PaleLand.H(pos.x, pos.z) + MinClear * 0.6f;
            if (pos.y < floor) { pos.y = floor; vel.y = Mathf.Max(0, vel.y); }
            bank += (turn * 0.35f - bank) * Mathf.Min(1, dt * 3);
            pitch += (throttle * 0.12f - pitch) * Mathf.Min(1, dt * 3);
        }

        /// <summary>Shadow a rider from above and behind, ready for a pickup.</summary>
        public void Follow(float dt, Vector3 target, Vector3 targetVel)
        {
            Vector3 back = new Vector3(targetVel.x, 0, targetVel.z);
            if (back.sqrMagnitude < 1) back = Vector3.forward;
            back.Normalize();
            Vector3 want = target - back * 22;
            want.y = Mathf.Max(target.y + 32, PaleLand.H(want.x, want.z) + MinClear);
            pos = Vector3.Lerp(pos, want, Mathf.Min(1, dt * 1.2f));
            yaw = Mathf.Atan2(back.x, back.z);
            vel = targetVel;
            bank *= 0.95f;
        }

        /// <summary>Swoop to just above a point (pickup). True when there.</summary>
        public bool Swoop(float dt, Vector3 target)
        {
            Vector3 want = target + Vector3.up * 9;
            pos = Vector3.Lerp(pos, want, Mathf.Min(1, dt * 3));
            return Vector3.Distance(pos, want) < 1.5f;
        }

        public void Apply(Transform t)
        {
            t.position = pos;
            t.rotation = Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0) * Quaternion.Euler(pitch * Mathf.Rad2Deg, 0, 0) * Quaternion.Euler(0, 0, -bank * Mathf.Rad2Deg);
        }
    }
}
