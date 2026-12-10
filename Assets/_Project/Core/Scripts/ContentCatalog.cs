using System.Collections.Generic;
using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// Every item, quest and Speaker, for save lookups and dialogue portraits.
    /// In Resources for runtime loading. Auto-refreshed by ContentCatalogBuilder; never edit.
    /// </summary>
    [CreateAssetMenu(fileName = "ContentCatalog", menuName = "GarlicGame/Content Catalog")]
    public class ContentCatalog : ScriptableObject
    {
        public const string ResourceName = "ContentCatalog";

        [SerializeField] private List<ItemDefinition> items = new List<ItemDefinition>();
        [SerializeField] private List<QuestDefinition> quests = new List<QuestDefinition>();
        [SerializeField] private List<SpeakerDefinition> speakers = new List<SpeakerDefinition>();
        [SerializeField] private List<BuffDefinition> buffs = new List<BuffDefinition>();

        public IReadOnlyList<ItemDefinition> Items => items;
        public IReadOnlyList<QuestDefinition> Quests => quests;
        public IReadOnlyList<SpeakerDefinition> Speakers => speakers;
        public IReadOnlyList<BuffDefinition> Buffs => buffs;

        /// <summary>Speaker for a dialogue [Name] tag, or null.</summary>
        public SpeakerDefinition FindSpeaker(string tag)
        {
            foreach (SpeakerDefinition s in speakers)
                if (s != null && s.Matches(tag)) return s;
            return null;
        }

        /// <summary>By Id, or file name (old saves).</summary>
        public ItemDefinition FindItem(string key) => Find(items, key);

        /// <summary>By Id, or file name (old saves).</summary>
        public QuestDefinition FindQuest(string key) => Find(quests, key);

        /// <summary>By Id, or file name.</summary>
        public BuffDefinition FindBuff(string key) => Find(buffs, key);

        private static T Find<T>(List<T> list, string key) where T : ContentAsset
        {
            if (string.IsNullOrEmpty(key)) return null;
            foreach (T asset in list)
                if (asset != null && asset.Id == key) return asset;
            foreach (T asset in list)
                if (asset != null && asset.name == key) return asset;
            return null;
        }

        private static ContentCatalog cached;

        // Clear static caches each Play (domain reload may be off).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => cached = null;

        /// <summary>Catalog from Resources, or null with a warning.</summary>
        public static ContentCatalog Load()
        {
            if (cached == null)
            {
                cached = Resources.Load<ContentCatalog>(ResourceName);
                if (cached == null)
                    Debug.LogWarning("No ContentCatalog in a Resources folder: items and quests can't be saved or loaded. " +
                                     "Run GarlicGame > Refresh Content Catalog.");
            }
            return cached;
        }

#if UNITY_EDITOR
        /// <summary>Fill from all item / quest / speaker / buff assets. True if changed.</summary>
        public bool RefreshFromProject()
        {
            List<ItemDefinition> foundItems = LoadAllInProject<ItemDefinition>();
            List<QuestDefinition> foundQuests = LoadAllInProject<QuestDefinition>();
            List<SpeakerDefinition> foundSpeakers = LoadAllInProject<SpeakerDefinition>();
            List<BuffDefinition> foundBuffs = LoadAllInProject<BuffDefinition>();
            if (SameContents(items, foundItems) && SameContents(quests, foundQuests) && SameContents(speakers, foundSpeakers) &&
                SameContents(buffs, foundBuffs))
                return false;

            items = foundItems;
            quests = foundQuests;
            speakers = foundSpeakers;
            buffs = foundBuffs;
            UnityEditor.EditorUtility.SetDirty(this);
            return true;
        }

        private static List<T> LoadAllInProject<T>() where T : Object
        {
            var list = new List<T>();
            foreach (string guid in UnityEditor.AssetDatabase.FindAssets($"t:{typeof(T).Name}"))
            {
                var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<T>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null && !list.Contains(asset)) list.Add(asset);
            }
            list.Sort((a, b) => string.CompareOrdinal(a.name, b.name)); // stable order = clean diffs in git
            return list;
        }

        private static bool SameContents<T>(List<T> a, List<T> b) where T : Object
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++)
                if (a[i] != b[i]) return false;
            return true;
        }
#endif
    }
}
