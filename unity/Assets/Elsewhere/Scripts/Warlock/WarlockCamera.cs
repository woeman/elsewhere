using UnityEngine;

namespace Elsewhere
{
    public enum View { ThirdPerson, FirstPerson, OverShoulder, TopDown, Isometric }

    /// <summary>
    /// Follows the warlock and cycles through five perspectives with one button.
    /// Third and over-the-shoulder views pull in when a wall is behind the warlock.
    /// </summary>
    public class WarlockCamera : MonoBehaviour
    {
        public Transform target;
        public WarlockController body;
        public View view = View.ThirdPerson;
        public float yaw, pitch = 12f;
        float distance = 6f, zoom = 1f, headHeight = 1.6f;

        /// <summary>Follow something else (the spaceship) from further back, or the warlock again.</summary>
        public void Follow(Transform t, float dist, float head) { target = t; distance = dist; headHeight = head; }

        public static readonly string[] Names = { "Third person", "First person", "Over the shoulder", "Top down", "Isometric" };
        public string ViewName => Names[(int)view];

        Camera cam;

        void Awake() { cam = GetComponent<Camera>(); }

        public void Cycle()
        {
            view = (View)(((int)view + 1) % 5);
            if (body && body.Riding == null) body.SetFirstPerson(view == View.FirstPerson);
        }

        void LateUpdate()
        {
            if (!target) return;
            if (WarlockInput.CycleView) Cycle();
            zoom = Mathf.Clamp(zoom + WarlockInput.Zoom * 0.12f, 0.5f, 2.2f);

            bool fixedAngle = view == View.TopDown || view == View.Isometric;
            yaw += WarlockInput.Look.x;
            if (!fixedAngle) pitch = Mathf.Clamp(pitch - WarlockInput.Look.y, -60f, 80f);

            Vector3 head = target.position + Vector3.up * headHeight;
            float fov = 60f;
            Quaternion rot;
            Vector3 pos;
            switch (view)
            {
                case View.FirstPerson:
                    rot = Quaternion.Euler(pitch, yaw, 0);
                    pos = target.position + Vector3.up * 1.62f + rot * Vector3.forward * 0.15f;
                    fov = 70f;
                    break;
                case View.OverShoulder:
                    rot = Quaternion.Euler(pitch, yaw, 0);
                    pos = Pull(head + rot * new Vector3(0.75f, 0.05f, 0), rot * Vector3.back, 2.6f * zoom);
                    fov = 55f;
                    break;
                case View.TopDown:
                    rot = Quaternion.Euler(80f, yaw, 0);
                    pos = head + rot * Vector3.back * 26f * zoom;
                    break;
                case View.Isometric:
                    rot = Quaternion.Euler(35f, yaw + 45f, 0);
                    pos = head + rot * Vector3.back * 30f * zoom;
                    fov = 20f;
                    break;
                default:
                    rot = Quaternion.Euler(pitch, yaw, 0);
                    pos = Pull(head, rot * Vector3.back, distance * zoom);
                    break;
            }
            transform.SetPositionAndRotation(pos, rot);
            if (cam) cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, 0.2f);
        }

        Vector3 Pull(Vector3 from, Vector3 dir, float dist)
        {
            if (Physics.SphereCast(from, 0.25f, dir, out var hit, dist, ~(1 << 2), QueryTriggerInteraction.Ignore))
                dist = Mathf.Max(0.4f, hit.distance - 0.1f);
            return from + dir * dist;
        }
    }
}
