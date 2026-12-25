using UnityEngine;

namespace Elsewhere
{
    /// <summary>The rook from the Fray: once he has it, it flies at the warlock's shoulder all over Haven Isle.
    /// In a battle it answers "Call a friend" like any other creature he has befriended.</summary>
    public class FrayRook : MonoBehaviour
    {
        HavenFigure fig;
        Vector3 vel;

        public static void Make(Transform parent)
        {
            var c = HavenData.FindFriend(Embers.Rook);
            if (c == null) return;
            var go = new GameObject("The Fray rook");
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<FrayRook>();
            r.fig = HavenFigure.Make(go.transform, c.Id, c.Art);
            r.fig.gameObject.AddComponent<Passable>().why = "a bird: it keeps out of your way";
        }

        void LateUpdate()
        {
            var w = WarlockController.Current;
            bool show = w && w.Riding == null && !WarlockInput.Modal;
            if (fig.gameObject.activeSelf != show) fig.gameObject.SetActive(show);
            if (!w) return;
            float t = Time.time;
            Vector3 at = w.transform.position + w.transform.right * (0.9f + Mathf.Sin(t * 0.7f) * 0.3f) - w.transform.forward * 0.7f + Vector3.up * (1.9f + Mathf.Sin(t * 1.3f) * 0.15f);
            if (!show || Vector3.Distance(transform.position, at) > 25f) { transform.position = at; vel = Vector3.zero; }
            else transform.position = Vector3.SmoothDamp(transform.position, at, ref vel, 0.35f, 80f);
            var ahead = new Vector3(vel.x, 0f, vel.z);
            if (ahead.sqrMagnitude < 1f) ahead = w.transform.forward;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(ahead), Time.deltaTime * 6f);
        }
    }
}
