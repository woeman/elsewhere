using UnityEngine;

namespace Elsewhere.FuneralExpress
{
    /// <summary>
    /// Quiet idle life for the Silent Ebony Knight in the Vigil Gallery: subtle breathing
    /// and a dignified, slow turn of his 100% sealed armet helm as the warlock passes.
    /// Canon rule: his face is never revealed.
    /// </summary>
    public class FuneralKnightWatcher : MonoBehaviour
    {
        public Transform chestPivot;
        public Transform helmPivot;
        public float noticeRange = 8.5f;

        Vector3 chestBaseLocalPos;
        Quaternion helmBaseLocalRot;
        Transform playerTransform;

        void Start()
        {
            if (chestPivot != null) chestBaseLocalPos = chestPivot.localPosition;
            if (helmPivot != null) helmBaseLocalRot = helmPivot.localRotation;
        }

        void Update()
        {
            float t = Time.time;
            float dt = Time.deltaTime;

            if (chestPivot != null)
            {
                Vector3 p = chestBaseLocalPos;
                p.y += Mathf.Sin(t * 1.35f) * 0.012f;
                chestPivot.localPosition = p;
            }

            if (helmPivot == null) return;

            if (playerTransform == null)
            {
                var ctl = FindAnyObjectByType<WarlockController>();
                if (ctl != null) playerTransform = ctl.transform;
            }

            float targetYaw = Mathf.Sin(t * 0.32f) * 8f;
            float targetPitch = 3f;

            if (playerTransform != null)
            {
                Vector3 toPlayer = (playerTransform.position + Vector3.up * 1.4f) - helmPivot.position;
                if (toPlayer.sqrMagnitude < noticeRange * noticeRange)
                {
                    Vector3 localDir = transform.InverseTransformDirection(toPlayer.normalized);
                    targetYaw = Mathf.Clamp(Mathf.Atan2(localDir.x, localDir.z) * Mathf.Rad2Deg, -38f, 38f);
                    targetPitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(localDir.y, -0.6f, 0.6f)) * Mathf.Rad2Deg, -18f, 16f);
                }
            }

            Quaternion target = helmBaseLocalRot * Quaternion.Euler(targetPitch, targetYaw, 0f);
            helmPivot.localRotation = Quaternion.Slerp(helmPivot.localRotation, target, Mathf.Clamp01(dt * 2.2f));
        }
    }
}
