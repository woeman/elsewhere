using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// A green ring of magic under the warlock's feet on each jump in the air. It spreads and fades
    /// in under half a second; each jump in a row makes a slightly bigger ring.
    /// </summary>
    public class AirJumpPuff : MonoBehaviour
    {
        float t, size;
        const float Life = 0.45f;

        public static void Make(Vector3 feet, int jumpNumber)
        {
            var mb = new MeshBuilder();
            mb.Torus(Vector3.zero, 0.5f, 0.05f, 20, 4);
            var go = Build.Piece(null, "Air jump ring", mb, "orb", feet + Vector3.up * 0.05f, Quaternion.identity, "spell");
            if (!go) return;
            go.layer = 2;
            var p = go.AddComponent<AirJumpPuff>();
            p.size = 0.8f + 0.15f * jumpNumber;
        }

        void Update()
        {
            t += Time.deltaTime;
            float k = t / Life;
            transform.localScale = new Vector3(1f, 1f - k * 0.8f, 1f) * (size * (1f + k * 1.6f));
            transform.position += Vector3.down * Time.deltaTime * 1.5f;
            if (k >= 1f) Destroy(gameObject);
        }
    }
}
