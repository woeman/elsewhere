using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// A stand-in warlock until the real look is chosen: a hooded robe, a pale face in shadow
    /// with green eyes, sleeves, and a staff with a glowing orb. Built in code, no colliders
    /// (the CharacterController is the body).
    /// </summary>
    public static class PlaceholderWarlock
    {
        public static GameObject Make(Transform parent)
        {
            var root = new GameObject("Placeholder warlock");
            root.transform.SetParent(parent, false);
            root.AddComponent<Passable>().why = "the warlock (CharacterController is the body)";

            var robe = new MeshBuilder();
            robe.Lathe(Vector3.zero, new[] { new Vector2(0.48f, 0f), new Vector2(0.42f, 0.5f), new Vector2(0.3f, 1.1f), new Vector2(0.24f, 1.4f), new Vector2(0.12f, 1.5f), new Vector2(0f, 1.5f) }, 10);
            robe.Beam(new Vector3(-0.22f, 1.32f, 0), new Vector3(-0.42f, 0.85f, 0.18f), 0.2f, 0.2f);
            robe.Beam(new Vector3(0.22f, 1.32f, 0), new Vector3(0.42f, 0.9f, 0.22f), 0.2f, 0.2f);
            Part(root, "Robe", robe, "robe");

            var hood = new MeshBuilder();
            hood.Lathe(new Vector3(0, 1.42f, -0.03f), new[] { new Vector2(0.2f, 0f), new Vector2(0.24f, 0.18f), new Vector2(0.2f, 0.36f), new Vector2(0.08f, 0.5f), new Vector2(0f, 0.56f) }, 9);
            Part(root, "Hood", hood, "hood");

            var face = new MeshBuilder();
            face.Sphere(new Vector3(0, 1.6f, 0.08f), new Vector3(0.13f, 0.15f, 0.1f), 7, 5);
            Part(root, "Face", face, "skin");

            var eyes = new MeshBuilder();
            eyes.Sphere(new Vector3(-0.05f, 1.62f, 0.17f), 0.025f, 5, 3);
            eyes.Sphere(new Vector3(0.05f, 1.62f, 0.17f), 0.025f, 5, 3);
            Part(root, "Eyes", eyes, "eyes");

            var staff = new MeshBuilder();
            staff.Beam(new Vector3(0.5f, 0.0f, 0.3f), new Vector3(0.5f, 1.9f, 0.3f), 0.05f, 0.05f);
            Part(root, "Staff", staff, "darkwood");
            var orb = new MeshBuilder();
            orb.Sphere(new Vector3(0.5f, 1.98f, 0.3f), 0.1f, 7, 5);
            Part(root, "Orb", orb, "orb");
            var light = new GameObject("Orb light");
            light.transform.SetParent(root.transform, false);
            light.transform.localPosition = new Vector3(0.5f, 2f, 0.3f);
            var l = light.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(0.35f, 1f, 0.6f); l.range = 5f; l.intensity = 1.2f;

            root.AddComponent<WarlockBob>();
            return root;
        }

        static void Part(GameObject root, string name, MeshBuilder mb, string mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh(name);
            go.AddComponent<MeshRenderer>().sharedMaterial = Mats.Get(mat);
            go.layer = 2;
        }
    }

    /// <summary>A gentle hover so the placeholder doesn't look frozen.</summary>
    public class WarlockBob : MonoBehaviour
    {
        void Update() => transform.localPosition = new Vector3(0, Mathf.Sin(Time.time * 2f) * 0.02f, 0);
    }
}
