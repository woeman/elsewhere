#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Elsewhere.EditorTools
{
    /// <summary>
    /// Makes the Title scene (the title screen and the Wander cards) and keeps the build's scene list
    /// in order: Title first, so a build opens on the menu, then Haven Isle, then everything else.
    /// Runs by itself when the editor loads; also on the menu at Elsewhere > Wander > Make title scene.
    /// To try it in the editor: open Assets/Elsewhere/Scenes/Title.unity and press Play.
    /// Pressing Play in the Island scene still starts on the island; M jumps to the menu from there.
    /// </summary>
    [InitializeOnLoad]
    public static class WanderSetup
    {
        public const string TitlePath = "Assets/Elsewhere/Scenes/Title.unity";
        const string IslandPath = "Assets/Elsewhere/Scenes/Island.unity";

        static WanderSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                Ensure();
            };
        }

        [MenuItem("Elsewhere/Wander/Make title scene")]
        public static void MakeFromMenu() { Ensure(); Debug.Log("Elsewhere: title scene ready at " + TitlePath); }

        [MenuItem("Elsewhere/Wander/Open title scene")]
        public static void Open()
        {
            Ensure();
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(TitlePath);
        }

        /// <summary>Safe to call any time outside Play mode, including from the build scripts.</summary>
        public static void Ensure()
        {
            if (!File.Exists(TitlePath)) MakeScene();
            Order();
        }

        static void MakeScene()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(TitlePath));
            // Make it alongside whatever is open, so unsaved work in the open scene is never touched.
            // Unity can't add a scene beside an untitled one, so then use Single (only if nothing would be lost).
            var active = SceneManager.GetActiveScene();
            bool untitled = string.IsNullOrEmpty(active.path);
            if (untitled && active.isDirty) { Debug.LogWarning("Elsewhere: save or close the untitled scene, then Elsewhere > Wander > Make title scene."); return; }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, untitled ? NewSceneMode.Single : NewSceneMode.Additive);
            var go = new GameObject("Wander menu");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<WanderMenu>();
            EditorSceneManager.SaveScene(scene, TitlePath);
            if (SceneManager.sceneCount > 1) EditorSceneManager.CloseScene(scene, true);
            AssetDatabase.Refresh();
        }

        static void Order()
        {
            var list = EditorBuildSettings.scenes.ToList();
            var before = string.Join("|", list.Select(s => s.path + s.enabled));
            list.RemoveAll(s => s.path == TitlePath);
            list.Insert(0, new EditorBuildSettingsScene(TitlePath, true));
            if (File.Exists(IslandPath) && !list.Any(s => s.path == IslandPath))
                list.Insert(1, new EditorBuildSettingsScene(IslandPath, true));
            if (string.Join("|", list.Select(s => s.path + s.enabled)) != before)
                EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
#endif
