using System;
using GarlicGame.Data;
using UnityEditor;
using UnityEngine;

namespace GarlicGame.EditorTools
{
    /// <summary>
    /// Keeps Resources/ContentCatalog in sync and stamps content save Ids.
    /// Runs after compiles and on content asset changes; also GarlicGame > Refresh Content Catalog.
    /// </summary>
    public static class ContentCatalogBuilder
    {
        private const string CatalogPath = "Assets/_Project/Core/Resources/" + ContentCatalog.ResourceName + ".asset";

        [MenuItem("GarlicGame/Refresh Content Catalog", priority = 20)]
        public static void RefreshFromMenu() => Refresh(logSummary: true);

        public static void Refresh(bool logSummary = false)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ContentCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<ContentCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath); // Resources folder is part of the project
            }
            bool listChanged = catalog.RefreshFromProject();

            bool stamped = false;
            foreach (ItemDefinition item in catalog.Items) stamped |= item.StampId();
            foreach (QuestDefinition quest in catalog.Quests) stamped |= quest.StampId();
            foreach (SpeakerDefinition speaker in catalog.Speakers) stamped |= speaker.StampId();
            foreach (BuffDefinition buff in catalog.Buffs) stamped |= buff.StampId();

            // Write only on change.
            if (listChanged || stamped) AssetDatabase.SaveAssets();
            if (logSummary || listChanged)
                Debug.Log($"Content catalog: {catalog.Items.Count} items, {catalog.Quests.Count} quests, " +
                          $"{catalog.Speakers.Count} speakers, {catalog.Buffs.Count} buffs ({CatalogPath}).");
        }

        // ---------- Automatic refresh ----------

        private static bool scheduled;

        /// <summary>Refresh when idle; AssetDatabase can't change mid-import.</summary>
        internal static void ScheduleRefresh()
        {
            if (scheduled) return;
            scheduled = true;
            EditorApplication.delayCall += () =>
            {
                scheduled = false;
                Refresh();
            };
        }

        // After every compile (and project open).
        [InitializeOnLoadMethod]
        private static void RefreshAfterCompile() => ScheduleRefresh();
    }

    /// <summary>Post-import hook: refresh if content changed.</summary>
    internal class ContentCatalogPostprocessor : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            // Deleted files can't be inspected: any deleted .asset counts.
            if (ContainsContent(imported) || ContainsContent(moved) || ContainsAssetFile(deleted))
                ContentCatalogBuilder.ScheduleRefresh();
        }

        private static bool ContainsContent(string[] paths)
        {
            foreach (string path in paths)
            {
                if (!path.EndsWith(".asset", StringComparison.OrdinalIgnoreCase)) continue;
                Type type = AssetDatabase.GetMainAssetTypeAtPath(path);
                if (type != null && typeof(ContentAsset).IsAssignableFrom(type)) return true;
            }
            return false;
        }

        private static bool ContainsAssetFile(string[] paths)
        {
            foreach (string path in paths)
                if (path.EndsWith(".asset", StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }
    }
}
