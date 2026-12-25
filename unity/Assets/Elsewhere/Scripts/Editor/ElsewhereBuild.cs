#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Elsewhere.EditorTools
{
    /// <summary>
    /// Builds a Windows version that runs without Unity installed (Will, 18 Dec 2026: he wants to play
    /// Elsewhere on his Windows PC). Needs the editor's "Windows Build Support (Mono)" module.
    /// From the menu: Elsewhere > Build for Windows. From a terminal (batch mode):
    ///   Unity -batchmode -quit -projectPath unity -executeMethod Elsewhere.EditorTools.ElsewhereBuild.Windows
    /// The game lands in unity/Builds/Windows/ (ignored by git); zip that whole folder and
    /// double-click Elsewhere.exe after unzipping.
    /// </summary>
    public static class ElsewhereBuild
    {
        const string ScenePath = "Assets/Elsewhere/Scenes/Island.unity";

        [MenuItem("Elsewhere/Build for Windows")]
        public static void Windows() => Make(BuildTarget.StandaloneWindows64, "Builds/Windows", "Elsewhere.exe");

        /// <summary>A Mac version (Apple silicon and Intel), for playing on Will's MacBook:
        /// Unity -batchmode -quit -projectPath unity -executeMethod Elsewhere.EditorTools.ElsewhereBuild.Mac
        /// It lands in unity/Builds/Mac/Elsewhere.app.</summary>
        [MenuItem("Elsewhere/Build for Mac")]
        public static void Mac() => Make(BuildTarget.StandaloneOSX, "Builds/Mac", "Elsewhere.app");

        /// <summary>The same Mac version for play-tests, built much faster: it skips shader options nothing in the game uses
        /// (QuickBuildStripper). Unity -batchmode -quit -projectPath unity -executeMethod Elsewhere.EditorTools.ElsewhereBuild.MacCheck</summary>
        [MenuItem("Elsewhere/Build for Mac (quick test build)")]
        public static void MacCheck()
        {
            QuickBuildStripper.On = true;
            QuickBuildStripper.Dropped = QuickBuildStripper.Kept = 0;
            try { Make(BuildTarget.StandaloneOSX, "Builds/Mac", "Elsewhere.app"); }
            finally { QuickBuildStripper.On = false; }
        }

        static void Make(BuildTarget target, string folder, string file)
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                new GameObject("Haven Isle bootstrap").AddComponent<IslandBootstrap>();
                EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.Refresh();
            }
            ElsewhereSetup.AddRealmScenes();
            WanderSetup.Ensure();   // the title screen and Wander cards open first
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled && File.Exists(s.path)).Select(s => s.path).ToList();
            if (!scenes.Contains(ScenePath)) scenes.Insert(0, ScenePath);

            // The island's materials are made in code with Shader.Find, so the build must keep those
            // shaders even though no saved material uses them.
            IncludeShaders("Universal Render Pipeline/Lit", "Universal Render Pipeline/Simple Lit",
                           "Universal Render Pipeline/Unlit", "Universal Render Pipeline/Particles/Unlit");

            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../" + folder));
            Directory.CreateDirectory(outDir);
            PlayerSettings.productName = "Elsewhere";
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = Path.Combine(outDir, file),
                target = target,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            });
            var s = report.summary;
            Debug.Log($"Elsewhere: {target} build {s.result}, {s.totalErrors} errors, {s.totalSize / (1024 * 1024)} MB, in {outDir}");
            if (QuickBuildStripper.On) Debug.Log($"Elsewhere: quick build kept {QuickBuildStripper.Kept} URP shader variants and skipped {QuickBuildStripper.Dropped}");
            if (Application.isBatchMode) EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
        }

        static void IncludeShaders(params string[] names)
        {
            var so = new SerializedObject(UnityEngine.Rendering.GraphicsSettings.GetGraphicsSettings());
            var list = so.FindProperty("m_AlwaysIncludedShaders");
            foreach (var n in names)
            {
                var sh = Shader.Find(n);
                if (sh == null) continue;
                bool have = false;
                for (int i = 0; i < list.arraySize; i++)
                    if (list.GetArrayElementAtIndex(i).objectReferenceValue == sh) { have = true; break; }
                if (have) continue;
                list.InsertArrayElementAtIndex(list.arraySize);
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = sh;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }
    }
}
#endif
