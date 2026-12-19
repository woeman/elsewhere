using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// PLACEHOLDER for the drunk Norse seafarer (Will has a Meshy model hearted for him; it goes under
    /// "Model" when it arrives). He stands on the longship's deck swaying, tankard in hand, and talks
    /// in a sea-tongue nobody else has heard (lines in Resources/Wend/wend-lines.json).
    /// </summary>
    public class WendSeafarer : MonoBehaviour
    {
        Transform arm, model;

        public static WendSeafarer Make(Transform ship, Vector3 localPos)
        {
            var go = new GameObject("Wend seafarer (placeholder)");
            go.transform.SetParent(ship, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, -35f, 0f);
            go.layer = 2;
            var s = go.AddComponent<WendSeafarer>();
            s.Build();
            return s;
        }

        void Build()
        {
            var A = WendArt.D.seafarer;
            model = new GameObject("Model").transform; model.SetParent(transform, false);
            var coat = new MeshBuilder();
            coat.Lathe(Vector3.zero, new[] { new Vector2(0f, 0f), new Vector2(0.42f, 0.05f), new Vector2(0.6f, 0.45f), new Vector2(0.62f, 0.8f), new Vector2(0.5f, 1.2f), new Vector2(0.3f, 1.38f), new Vector2(0f, 1.42f) }, 8);
            coat.Cylinder(new Vector3(0.2f, -0.2f, 0f), 0.11f, 0.3f, 5); coat.Cylinder(new Vector3(-0.2f, -0.2f, 0f), 0.11f, 0.3f, 5);
            WendLook.Piece(model, "Coat", coat, WendLook.Lit(A.coat));
            var head = new MeshBuilder(); head.Sphere(new Vector3(0f, 1.66f, 0.02f), 0.3f, 6, 4);
            WendLook.Piece(model, "Head", head, WendLook.Lit(A.skin));
            var beard = new MeshBuilder(); beard.Lathe(new Vector3(0f, 1.6f, 0.2f), Quaternion.Euler(180f, 0f, 0f), new Vector3(1f, 1f, 0.7f), new[] { new Vector2(0f, 0f), new Vector2(0.3f, 0f), new Vector2(0f, 0.75f) }, 6);
            WendLook.Piece(model, "Beard", beard, WendLook.Lit(A.beard));
            var helm = new MeshBuilder();
            helm.Lathe(new Vector3(0f, 1.72f, 0f), new[] { new Vector2(0.34f, 0f), new Vector2(0.3f, 0.18f), new Vector2(0.18f, 0.3f), new Vector2(0f, 0.34f) }, 8);
            helm.Beam(new Vector3(0.3f, 1.85f, 0f), new Vector3(0.62f, 2.3f, -0.05f), 0.09f, 0.09f);
            helm.Beam(new Vector3(-0.3f, 1.85f, 0f), new Vector3(-0.62f, 2.3f, -0.05f), 0.09f, 0.09f);
            WendLook.Piece(model, "Helm", helm, WendLook.Lit(A.helm));
            var nose = new MeshBuilder(); nose.Sphere(new Vector3(0f, 1.62f, 0.3f), 0.08f, 5, 3);
            WendLook.Piece(model, "Nose", nose, WendLook.Lit(WendArt.C(A.nose), WendArt.C(A.nose) * 0.3f));
            arm = new GameObject("Arm").transform; arm.SetParent(model, false); arm.localPosition = new Vector3(0.55f, 1.05f, 0.05f);
            var am = new MeshBuilder(); am.Tapered(Vector3.zero, 0.13f, 0.09f, 0.6f, 5);
            WendLook.Piece(arm, "Sleeve", am, WendLook.Lit(A.coat));
            var tk = new MeshBuilder(); tk.Cylinder(new Vector3(0f, 0.58f, 0.05f), 0.14f, 0.3f, 7);
            WendLook.Piece(arm, "Tankard", tk, WendLook.Lit(A.tankard));
        }

        void Update()
        {
            float t = Time.time;
            // He sways. He'd sway on dry land too.
            float k = 1f + WendRove.Drunk * 2f;
            model.localRotation = Quaternion.Euler(Mathf.Sin(t * 0.9f) * 3.5f * k, 0f, Mathf.Sin(t * 1.3f) * 7f * k);
            arm.localRotation = Quaternion.Euler(-35f + Mathf.Sin(t * 0.7f) * 30f, 0f, 0f);
        }
    }
}
