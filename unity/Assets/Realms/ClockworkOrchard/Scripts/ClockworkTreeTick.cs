using UnityEngine;

namespace Elsewhere.Realms.ClockworkOrchard
{
    /// <summary>
    /// Animates a brass clockwork tree so its embedded trunk gears, crown escapement wheel,
    /// and hanging brass pendulum visibly tick in rhythm across the orchard.
    /// </summary>
    public class ClockworkTreeTick : MonoBehaviour
    {
        public Transform primaryGear;
        public Transform secondaryGear;
        public Transform crownWheel;
        public Transform pendulumArm;

        public float ticksPerSecond = 1.0f;
        public float degreesPerTick = 15f;
        public float pendulumArcDeg = 14f;

        float phaseOffset;
        Quaternion primaryBase, secondaryBase, crownBase, pendulumBase;

        void Awake()
        {
            Vector3 p = transform.position;
            // Deterministic offset from world coordinates (never GetInstanceID in Unity 6000.7)
            phaseOffset = (Mathf.Abs(p.x * 0.37f + p.z * 0.23f)) % 1.0f;

            if (primaryGear != null) primaryBase = primaryGear.localRotation;
            if (secondaryGear != null) secondaryBase = secondaryGear.localRotation;
            if (crownWheel != null) crownBase = crownWheel.localRotation;
            if (pendulumArm != null) pendulumBase = pendulumArm.localRotation;
        }

        void Update()
        {
            float t = Time.time * ticksPerSecond + phaseOffset;
            float whole = Mathf.Floor(t);
            float frac = t - whole;

            // Classic mechanical escapement impulse: snap swiftly then settle with slight brass spring tremor
            float snap = Mathf.Clamp01(frac * 5.2f);
            float smoothSnap = snap * snap * (3f - 2f * snap);
            float settle = Mathf.Sin(frac * Mathf.PI * 6f) * Mathf.Exp(-frac * 10f) * 0.07f;
            float stepped = whole + Mathf.Clamp01(smoothSnap + settle);

            float angle = stepped * degreesPerTick;

            if (primaryGear != null)
                primaryGear.localRotation = primaryBase * Quaternion.Euler(0f, 0f, angle);
            if (secondaryGear != null)
                secondaryGear.localRotation = secondaryBase * Quaternion.Euler(0f, 0f, -angle * 1.5f);
            if (crownWheel != null)
                crownWheel.localRotation = crownBase * Quaternion.Euler(0f, angle * 0.5f, 0f);
            if (pendulumArm != null)
            {
                float swing = Mathf.Sin(t * Mathf.PI) * pendulumArcDeg;
                pendulumArm.localRotation = pendulumBase * Quaternion.Euler(0f, 0f, swing);
            }
        }
    }
}
