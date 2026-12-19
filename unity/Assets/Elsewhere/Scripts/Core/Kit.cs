using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// Collects geometry by material while an area is built, then turns each pile into one object:
    /// solid piles get a MeshCollider made from the same mesh, soft piles are marked Passable.
    /// All points are in the island file's coordinates (Build.Three).
    /// </summary>
    public class Kit
    {
        readonly Dictionary<string, MeshBuilder> solid = new Dictionary<string, MeshBuilder>();
        readonly Dictionary<string, (MeshBuilder mb, string why)> soft = new Dictionary<string, (MeshBuilder, string)>();
        readonly Transform root;
        readonly string area;

        public Kit(Transform parent, string area)
        {
            this.area = area;
            root = Build.Group(parent, area);
        }

        public Transform Root => root;

        /// <summary>A pile of solid geometry in one material.</summary>
        public MeshBuilder S(string mat)
        {
            if (!solid.TryGetValue(mat, out var mb)) { mb = Build.Three(); solid[mat] = mb; }
            return mb;
        }

        /// <summary>A pile of geometry you can walk through, with the reason.</summary>
        public MeshBuilder P(string mat, string why)
        {
            string key = mat + "|" + why;
            if (!soft.TryGetValue(key, out var e)) { e = (Build.Three(), why); soft[key] = e; }
            return e.mb;
        }

        public void Finish()
        {
            foreach (var kv in solid) Build.Solid(root, area + " " + kv.Key, kv.Value, kv.Key);
            foreach (var kv in soft)
            {
                string mat = kv.Key.Substring(0, kv.Key.IndexOf('|'));
                Build.Soft(root, area + " " + mat + " (" + kv.Value.why + ")", kv.Value.mb, mat, kv.Value.why);
            }
            solid.Clear();
            soft.Clear();
        }
    }
}
