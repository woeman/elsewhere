using UnityEngine;

namespace Elsewhere.Realms.GardenOfSleepingGods
{
    /// <summary>
    /// Gently drifts glowing pollen emitter volumes on slow curling dusk currents
    /// over the black lake and between the mossy garden paths.
    /// </summary>
    public class GardenPollenDrift : MonoBehaviour
    {
        public float driftRadiusX = 3.5f;
        public float driftRadiusZ = 3.0f;
        public float driftHeight = 0.7f;
        public float speed = 0.14f;
        public float phaseOffset = 0f;

        Vector3 baseLocalPos;

        void Awake()
        {
            baseLocalPos = transform.localPosition;
        }

        void Update()
        {
            float t = Time.time * speed + phaseOffset;
            float x = Mathf.Sin(t) * driftRadiusX;
            float z = Mathf.Sin(t * 0.73f + 1.1f) * driftRadiusZ;
            float y = Mathf.Cos(t * 1.18f + 0.4f) * driftHeight;
            transform.localPosition = baseLocalPos + new Vector3(x, y, z);
        }
    }
}
