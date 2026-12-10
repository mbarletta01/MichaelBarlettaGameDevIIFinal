using System.Collections.Generic;
using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>Weapon tiers and elements in and out of the save (v9). Older saves = tier 1, no elements. Plain, tested.</summary>
    public static class WeaponSaveRules
    {
        /// <summary>Weapon Id -> tier. v8 and older: empty (every weapon tier 1). Tier below 1 = 1.</summary>
        public static Dictionary<string, int> ImportTiers(SaveData data)
        {
            var tiers = new Dictionary<string, int>();
            if (data == null || data.Version < 9 || data.WeaponTiers == null) return tiers;
            foreach (WeaponTierEntry entry in data.WeaponTiers)
                if (!string.IsNullOrEmpty(entry.WeaponId)) tiers[entry.WeaponId] = Mathf.Max(1, entry.Tier);
            return tiers;
        }

        /// <summary>Weapon Id -> element Id (lead player). v8 and older: empty (plain).</summary>
        public static Dictionary<string, string> ImportElements(SaveData data)
        {
            var elements = new Dictionary<string, string>();
            if (data == null || data.Version < 9 || data.WeaponElements == null) return elements;
            foreach (WeaponElementEntry entry in data.WeaponElements)
                if (!string.IsNullOrEmpty(entry.WeaponId) && !string.IsNullOrEmpty(entry.ElementId))
                    elements[entry.WeaponId] = entry.ElementId;
            return elements;
        }

        /// <summary>Tiers above 1 as save entries (tier 1 is the default, not written).</summary>
        public static List<WeaponTierEntry> ExportTiers(IReadOnlyDictionary<string, int> tiers)
        {
            var entries = new List<WeaponTierEntry>();
            if (tiers == null) return entries;
            foreach (KeyValuePair<string, int> pair in tiers)
                if (pair.Value > 1) entries.Add(new WeaponTierEntry { WeaponId = pair.Key, Tier = pair.Value });
            return entries;
        }

        public static List<WeaponElementEntry> ExportElements(IReadOnlyDictionary<string, string> elements)
        {
            var entries = new List<WeaponElementEntry>();
            if (elements == null) return entries;
            foreach (KeyValuePair<string, string> pair in elements)
                if (!string.IsNullOrEmpty(pair.Value)) entries.Add(new WeaponElementEntry { WeaponId = pair.Key, ElementId = pair.Value });
            return entries;
        }
    }
}
