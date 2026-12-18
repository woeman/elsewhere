using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// Will's rule: nothing that looks solid can be walked through. This check runs after the
    /// island is built and lists every visible mesh that has no collider on itself or a parent
    /// and is not marked Passable. The result shows on the HUD and in the Console.
    /// </summary>
    public static class ColliderAudit
    {
        public static int LastMissing = -1;
        public static int LastChecked;
        public static readonly List<string> Missing = new List<string>();

        public static int Run(Transform root)
        {
            Missing.Clear();
            LastChecked = 0;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                LastChecked++;
                if (r.GetComponentInParent<Passable>() != null) continue;
                if (r.GetComponent<Collider>() != null) continue;
                if (HasColliderAbove(r.transform)) continue;
                Missing.Add(Path(r.transform));
            }
            LastMissing = Missing.Count;
            if (LastMissing == 0)
                Debug.Log($"Elsewhere collider check: all {LastChecked} solid-looking meshes have colliders.");
            else
            {
                var sb = new StringBuilder($"Elsewhere collider check: {LastMissing} of {LastChecked} meshes have no collider:\n");
                foreach (var m in Missing) sb.AppendLine("  " + m);
                Debug.LogWarning(sb.ToString());
            }
            return LastMissing;
        }

        static bool HasColliderAbove(Transform t)
        {
            for (var p = t.parent; p != null; p = p.parent)
                if (p.GetComponent<Collider>() != null) return true;
            return false;
        }

        static string Path(Transform t)
        {
            var s = t.name;
            for (var p = t.parent; p != null; p = p.parent) s = p.name + "/" + s;
            return s;
        }
    }
}
