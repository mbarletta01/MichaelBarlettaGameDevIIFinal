using GarlicGame.Data;
using GarlicGame.Systems;
using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>
    /// Permanent id for a placed object, for remembered / saved state. Every WorldSignal has one.
    /// Auto-filled in the editor, renewed on duplicate. Never edit. Runtime objects and prefab assets have none.
    /// </summary>
    [DisallowMultipleComponent]
    public class WorldId : MonoBehaviour
    {
        [Tooltip("Automatic, never edit. Empty = this object isn't remembered.")]
        [SerializeField, ReadOnly] private string id = "";

        public bool HasId => !string.IsNullOrEmpty(id);

        /// <summary>State key: "SceneName/id". Empty without an id.</summary>
        public string Key => HasId ? $"{gameObject.scene.name}/{id}" : "";

        /// <summary>Remembered state, or `fallback`.</summary>
        public int Load(int fallback = 0) => HasId ? GameSession.Instance.GetWorldState(Key, fallback) : fallback;

        public void Save(int value)
        {
            if (HasId) GameSession.Instance.SetWorldState(Key, value);
        }

#if UNITY_EDITOR
        // Same as ItemPickup: fill / renew ids for placed objects. Not prefabs or Play mode.
        private void OnValidate()
        {
            if (Application.isPlaying || UnityEditor.EditorUtility.IsPersistent(this) || !gameObject.scene.IsValid()) return;
            if (UnityEditor.SceneManagement.PrefabStageUtility.GetPrefabStage(gameObject) != null) return;
            if (HasId && !HasDuplicateId()) return;

            id = System.Guid.NewGuid().ToString("N").Substring(0, 12);
            // Deferred: dirtying inside OnValidate is unreliable.
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (this == null) return;
                UnityEditor.EditorUtility.SetDirty(this);
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
            };
        }

        private bool HasDuplicateId()
        {
            foreach (WorldId other in FindObjectsByType<WorldId>(FindObjectsInactive.Include))
                if (other != this && other.gameObject.scene == gameObject.scene && other.id == id)
                    return true;
            return false;
        }
#endif
    }
}
