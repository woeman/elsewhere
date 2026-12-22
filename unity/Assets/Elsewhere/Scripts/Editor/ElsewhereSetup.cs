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
    /// Makes sure the Haven Isle scene exists, is in Build Settings, and is open, so pressing
    /// Play is all it takes. Also adds menu items for the scene and the collider check.
    /// </summary>
    [InitializeOnLoad]
    public static class ElsewhereSetup
    {
        const string ScenePath = "Assets/Elsewhere/Scenes/Island.unity";

        static ElsewhereSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (!File.Exists(ScenePath)) CreateScene();
                else if (SceneManager.GetActiveScene().path != ScenePath && !AnyDirty()
                         && string.IsNullOrEmpty(SceneManager.GetActiveScene().path))
                    EditorSceneManager.OpenScene(ScenePath);
                AddToBuild();
            };
        }

        static bool AnyDirty()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) return true;
            return false;
        }

        [MenuItem("Elsewhere/Create or open Haven Isle scene")]
        public static void CreateOrOpen()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!File.Exists(ScenePath)) CreateScene();
            else EditorSceneManager.OpenScene(ScenePath);
            AddToBuild();
        }

        static void CreateScene()
        {
            if (AnyDirty()) return; // never throw away unsaved work
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Haven Isle bootstrap").AddComponent<IslandBootstrap>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            Debug.Log("Elsewhere: made " + ScenePath + ". Press Play to build Haven Isle.");
        }

        static void AddToBuild()
        {
            var list = EditorBuildSettings.scenes.ToList();
            if (!list.Any(s => s.path == ScenePath))
            {
                list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = list.ToArray();
            }
            AddRealmScenes();
        }

        /// <summary>
        /// Puts every built realm scene in the build list after Haven Isle, so the castle gateway can load it.
        /// A realm's scene lives at Assets/Realms/&lt;Scene&gt;/&lt;Scene&gt;.unity (docs/realms/REALM-SPEC.md).
        /// </summary>
        public static void AddRealmScenes()
        {
            var list = EditorBuildSettings.scenes.ToList();
            bool changed = false;
            foreach (var realm in RealmGate.All)
            {
                if (string.IsNullOrEmpty(realm.Scene)) continue;
                string path = "Assets/Realms/" + realm.Scene + "/" + realm.Scene + ".unity";
                if (!File.Exists(path) || list.Any(s => s.path == path)) continue;
                list.Add(new EditorBuildSettingsScene(path, true));
                changed = true;
            }
            if (changed) EditorBuildSettings.scenes = list.ToArray();
        }

        [MenuItem("Elsewhere/Check colliders (in Play mode)")]
        public static void CheckColliders()
        {
            var root = GameObject.Find("Haven Isle");
            if (!Application.isPlaying || root == null)
            {
                Debug.Log("Elsewhere: press Play first; the island is built when Play starts.");
                return;
            }
            ColliderAudit.Run(root.transform);
        }
    }
}
#endif
