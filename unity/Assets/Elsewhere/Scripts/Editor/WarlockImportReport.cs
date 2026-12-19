#if UNITY_EDITOR
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Elsewhere.EditorTools
{
    /// <summary>
    /// Checks the two playable warlocks (The Commuter and The Committee) after glTFast imports them:
    /// bones, clips, how the clips are set up, renderers, materials, shaders and textures.
    /// Menu: Elsewhere > Check warlock models. Batch mode:
    /// Unity -batchmode -projectPath unity -executeMethod Elsewhere.EditorTools.WarlockImportReport.Run -quit
    /// </summary>
    public static class WarlockImportReport
    {
        [MenuItem("Elsewhere/Check warlock models")]
        public static void Run()
        {
            var sb = new StringBuilder("Elsewhere warlock import report\n");
            int problems = 0;
            foreach (var path in new[] { "Models/Commuter/Commuter", "Models/Committee/Committee",
                                         "Models/Commuter/CommuterDetailed", "Models/Committee/CommitteeDetailed" })
            {
                var prefab = Resources.Load<GameObject>(path);
                sb.Append("\n== ").Append(path).Append('\n');
                if (!prefab) { sb.Append("  MISSING: Resources.Load returned null\n"); problems++; continue; }
                var asset = AssetDatabase.GetAssetPath(prefab);
                var importer = AssetImporter.GetAtPath(asset);
                sb.Append("  importer: ").Append(importer ? importer.GetType().FullName : "none").Append('\n');
                var skins = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                var meshes = prefab.GetComponentsInChildren<MeshRenderer>(true);
                sb.Append("  skinned renderers ").Append(skins.Length).Append(", static renderers ").Append(meshes.Length).Append('\n');
                var bones = skins.SelectMany(s => s.bones).Where(b => b).Distinct().ToList();
                sb.Append("  bones used ").Append(bones.Count).Append('\n');
                int nullBones = skins.Sum(s => s.bones.Count(b => b == null));
                if (nullBones > 0) { sb.Append("  BROKEN: ").Append(nullBones).Append(" null bone slots\n"); problems++; }
                var anim = prefab.GetComponent<Animation>();
                var animator = prefab.GetComponent<Animator>();
                sb.Append("  Animation component: ").Append(anim ? "yes" : "no").Append(", Animator: ").Append(animator ? "yes" : "no").Append('\n');
                if (animator) sb.Append("  Animator controller: ").Append(animator.runtimeAnimatorController ? animator.runtimeAnimatorController.name : "none").Append(", avatar: ").Append(animator.avatar ? animator.avatar.name : "none").Append('\n');
                var clips = AssetDatabase.LoadAllAssetsAtPath(asset).OfType<AnimationClip>().ToList();
                foreach (var c in clips)
                    sb.Append("  clip ").Append(c.name).Append(" length ").Append(c.length.ToString("0.000")).Append(" legacy ").Append(c.legacy)
                      .Append(" fps ").Append(c.frameRate).Append(" wrap ").Append(c.wrapMode).Append('\n');
                if (clips.Count < 4) { sb.Append("  PROBLEM: fewer than four clips\n"); problems++; }
                var mats = skins.Cast<Renderer>().Concat(meshes).SelectMany(r => r.sharedMaterials).ToList();
                int nullMats = mats.Count(m => m == null);
                if (nullMats > 0) { sb.Append("  MISSING: ").Append(nullMats).Append(" null material slots\n"); problems++; }
                foreach (var g in mats.Where(m => m).GroupBy(m => m.shader ? m.shader.name : "no shader"))
                    sb.Append("  shader ").Append(g.Key).Append(" x").Append(g.Count()).Append('\n');
                int texCount = AssetDatabase.LoadAllAssetsAtPath(asset).OfType<Texture2D>().Count();
                sb.Append("  textures ").Append(texCount).Append('\n');
                var b = new Bounds(prefab.transform.position, Vector3.zero);
                foreach (var r in skins) b.Encapsulate(r.bounds);
                sb.Append("  bounds ").Append(b.size.ToString("0.00")).Append(" centre ").Append(b.center.ToString("0.00")).Append('\n');
                sb.Append("  children of root: ").Append(string.Join(", ", prefab.transform.Cast<Transform>().Take(8).Select(t => t.name))).Append('\n');
            }
            sb.Append("\nProblems: ").Append(problems).Append('\n');
            Debug.Log(sb.ToString());
            System.IO.Directory.CreateDirectory("Logs");
            System.IO.File.WriteAllText("Logs/warlock-import-report.txt", sb.ToString());
        }
    }
}
#endif
