using System;
using UnityEngine;
using Object = UnityEngine.Object;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace GarlicGame.Data
{
    /// <summary>
    /// Fills empty config / stats slots. Call from OnValidate (saves it) and Awake (safety net).
    /// Empty slot:
    ///   - one asset of the type -> use it
    ///   - several -> shortest name containing the object's first word ("Charger" -> ChargerStats)
    ///   - else leave empty, warn once
    /// Editor only. Assigned assets are never replaced. Assign shipped content by hand.
    /// </summary>
    public static class ConfigAutoAssign
    {
        // Generic, writes into the caller's field.
        public static void Fill<T>(ref T slot, Component owner) where T : ScriptableObject
        {
            // Editor only: AssetDatabase doesn't exist in builds.
#if UNITY_EDITOR
            if (slot != null || owner == null) return;
            T found = FindBest<T>(owner.gameObject.name, owner);
            if (found == null) return;
            slot = found;

            if (!Application.isPlaying)
            {
                // Deferred: dirtying inside OnValidate is unreliable.
                EditorApplication.delayCall += () =>
                {
                    if (owner == null) return;
                    EditorUtility.SetDirty(owner);
                    if (owner.gameObject.scene.IsValid()) EditorSceneManager.MarkSceneDirty(owner.gameObject.scene);
                };
            }
#endif
        }

#if UNITY_EDITOR
        private static T FindBest<T>(string objectName, Object context) where T : ScriptableObject
        {
            string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}");
            if (guids.Length == 0)
            {
                Debug.LogWarning($"{objectName}: no {typeof(T).Name} asset exists. Create one via Assets > Create > GarlicGame.", context);
                return null;
            }

            T[] assets = new T[guids.Length];
            int count = 0;
            foreach (string guid in guids)
            {
                // FindAssets also returns subclasses; keep ones that load as T.
                var asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null) assets[count++] = asset;
            }
            if (count == 1) return assets[0];

            // Shortest name wins: ChargerConfig beats ChargerEliteConfig.
            string hint = objectName.Split(new[] { '_', ' ', '(' }, StringSplitOptions.RemoveEmptyEntries)[0];
            T best = null;
            for (int i = 0; i < count; i++)
                if (assets[i].name.IndexOf(hint, StringComparison.OrdinalIgnoreCase) >= 0 &&
                    (best == null || assets[i].name.Length < best.name.Length))
                    best = assets[i];
            if (best != null) return best;

            var nameList = new string[count];
            for (int i = 0; i < count; i++) nameList[i] = assets[i].name;
            string names = string.Join(", ", nameList);
            Debug.LogWarning($"{objectName}: several {typeof(T).Name} assets ({names}) and none contains \"{hint}\". " +
                             "Assign one in the Inspector, or rename the asset/GameObject so they match.", context);
            return null;
        }
#endif
    }
}
