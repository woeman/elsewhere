using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// Marks an object that is meant to have no collider: crops, leaves, water, light glows,
    /// cloth, cobwebs and things that move. The collider check skips these and nothing else.
    /// </summary>
    public class Passable : MonoBehaviour
    {
        public string why = "";
    }

    /// <summary>Small helpers that turn a MeshBuilder into a GameObject.</summary>
    public static class Build
    {
        /// <summary>Converts a point from the island file's coordinates (north is -z) to Unity's.</summary>
        public static Vector3 U(float x, float y, float z3) => new Vector3(x, y, -z3);

        public static Transform Group(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        public static MeshBuilder Three() => new MeshBuilder { ThreeCoords = true };

        /// <summary>
        /// Adds the mesh as a solid object: renderer plus a MeshCollider made from the same mesh,
        /// so what you see is exactly what you bump into.
        /// </summary>
        public static GameObject Solid(Transform parent, string name, MeshBuilder mb, string mat)
        {
            var go = Visual(parent, name, mb, mat);
            if (go == null) return null;
            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
            return go;
        }

        /// <summary>Adds the mesh with no collider, marked Passable with the reason.</summary>
        public static GameObject Soft(Transform parent, string name, MeshBuilder mb, string mat, string why)
        {
            var go = Visual(parent, name, mb, mat);
            if (go == null) return null;
            go.AddComponent<Passable>().why = why;
            return go;
        }

        static GameObject Visual(Transform parent, string name, MeshBuilder mb, string mat)
        {
            if (mb == null || mb.IsEmpty) return null;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh(name);
            go.AddComponent<MeshRenderer>().sharedMaterial = Mats.Get(mat);
            return go;
        }

        /// <summary>
        /// A piece built round its own centre in Unity's coordinates (plain MeshBuilder), placed at
        /// <paramref name="pos"/>. Used for things that move: doors, sails, rings, crows, rats.
        /// With why == null it is solid (MeshCollider), otherwise Passable for that reason.
        /// </summary>
        public static GameObject Piece(Transform parent, string name, MeshBuilder mb, string mat, Vector3 pos, Quaternion rot, string why)
        {
            var go = Visual(parent, name, mb, mat);
            if (go == null) return null;
            go.transform.position = pos;
            go.transform.rotation = rot;
            if (why == null) go.AddComponent<MeshCollider>().sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
            else go.AddComponent<Passable>().why = why;
            return go;
        }

        /// <summary>A point light that belongs to the scene (no collider needed, not a renderer).</summary>
        /// <summary>A TextMesh made at runtime has no font, so it draws nothing: give it Unity's built-in one.</summary>
        public static TextMesh Font(TextMesh tm)
        {
            if (!tm || tm.font) return tm;
            var f = Resources.GetBuiltinResource<UnityEngine.Font>("LegacyRuntime.ttf");
            if (!f) return tm;
            tm.font = f;
            var r = tm.GetComponent<MeshRenderer>();
            if (r) r.sharedMaterial = f.material;
            return tm;
        }

        public static Light PointLight(Transform parent, string name, Vector3 pos, Color colour, float range, float intensity, bool flicker)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = colour;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            if (flicker) go.AddComponent<Flicker>();
            return l;
        }
    }
}
