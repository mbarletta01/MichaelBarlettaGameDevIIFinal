using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GarlicGame.EditorTools
{
    /// <summary>
    /// Validate Content, layers part: colliders on physics layer Default, renderers on sorting layer Default
    /// (draws under the floor). Prefabs under _Project, then each build scene under _Project.
    /// </summary>
    public static partial class ContentValidator
    {
        private const string ProjectFolder = "Assets/_Project";

        private static void CheckLayers(Action<Object, string> warn)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { ProjectFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.Contains("/Palettes/")) continue; // tile palettes: editor-only, never in a room
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                CheckLayersUnder(prefab, prefab, warn);
            }
            CheckSceneLayers(warn);
        }

        // Opens each scene on its own (never additively), then puts the open scenes back.
        private static void CheckSceneLayers(Action<Object, string> warn)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[Content] Scene layers not checked: leave Play mode first.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.LogWarning("[Content] Scene layers not checked: open scenes have unsaved changes.");
                return;
            }

            SceneSetup[] openScenes = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                foreach (EditorBuildSettingsScene buildScene in EditorBuildSettings.scenes)
                {
                    if (!buildScene.path.StartsWith(ProjectFolder)) continue;
                    var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(buildScene.path);
                    if (sceneAsset == null) continue;
                    var scene = EditorSceneManager.OpenScene(buildScene.path, OpenSceneMode.Single);
                    foreach (GameObject root in scene.GetRootGameObjects())
                        CheckLayersUnder(root, sceneAsset, warn);
                }
            }
            finally
            {
                if (openScenes.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(openScenes);
            }
        }

        // `owner` = what a click selects (the prefab, or the scene asset once it's closed).
        private static void CheckLayersUnder(GameObject root, Object owner, Action<Object, string> warn)
        {
            foreach (Collider2D collider in root.GetComponentsInChildren<Collider2D>(true))
            {
                GameObject go = collider.gameObject;
                if (go.layer != 0) continue;
                GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(go);
                if (source != null && source.layer == 0) continue; // the prefab's own warning covers it
                warn(owner, $"'{PathOf(go.transform)}' has a {collider.GetType().Name} on physics layer Default. " +
                            "Pick a layer by role (Docs/SYSTEMS_GUIDE.md, Layers).");
            }
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.sortingLayerID != 0) continue;
                Renderer source = PrefabUtility.GetCorrespondingObjectFromSource(renderer);
                if (source != null && source.sortingLayerID == 0) continue; // the prefab's own warning covers it
                warn(owner, $"'{PathOf(renderer.transform)}' has a {renderer.GetType().Name} on sorting layer Default, " +
                            "which draws under the floor. Pick Ground / Ground Detail / World / Overhead / Effects.");
            }
        }

        private static string PathOf(Transform t)
        {
            string path = t.name;
            for (Transform p = t.parent; p != null; p = p.parent) path = p.name + "/" + path;
            return path;
        }
    }
}
