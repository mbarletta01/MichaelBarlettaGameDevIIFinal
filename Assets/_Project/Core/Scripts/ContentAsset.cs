using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// Base for saved-by-reference assets (items, quests). Permanent Id = asset GUID, survives renames.
    /// Stamped by the editor (ContentCatalogBuilder); file name until then.
    /// </summary>
    public abstract class ContentAsset : ScriptableObject
    {
        [Tooltip("Automatic, never edit. Save id; survives renames.")]
        [SerializeField, ReadOnly] private string id = "";

        /// <summary>Save id: stamped GUID, else file name.</summary>
        public string Id => string.IsNullOrEmpty(id) ? name : id;

#if UNITY_EDITOR
        /// <summary>Editor only: copy GUID into Id. True if changed.</summary>
        public bool StampId()
        {
            string path = UnityEditor.AssetDatabase.GetAssetPath(this);
            if (string.IsNullOrEmpty(path)) return false;
            string guid = UnityEditor.AssetDatabase.AssetPathToGUID(path);
            if (string.IsNullOrEmpty(guid) || guid == id) return false;
            id = guid;
            UnityEditor.EditorUtility.SetDirty(this);
            return true;
        }
#endif
    }
}
