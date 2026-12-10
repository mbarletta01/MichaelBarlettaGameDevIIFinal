using System;
using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>Which hits a world object reacts to. Puzzle design, set per object. Plain class, tested.</summary>
    [Serializable]
    public class HitFilter
    {
        [Tooltip("Only these Attack Tags count. Empty = any player attack.")]
        [SerializeField] private List<AttackTag> onlyAttacks = new List<AttackTag>();

        [Tooltip("Only these damage types. Empty = any, untyped included.")]
        [SerializeField] private List<DamageType> onlyDamageTypes = new List<DamageType>();

        [Tooltip("Enemy attacks count too.")]
        [SerializeField] private bool enemyAttacksCount;

        [Tooltip("DoT ticks count. Off: only the hit.")]
        [SerializeField] private bool damageOverTimeCounts;

        [Tooltip("Min damage to count. 0 = any.")]
        [SerializeField, Min(0f)] private float minimumDamage;

        public HitFilter() { }

        /// <summary>For tests and code-built objects.</summary>
        public HitFilter(IEnumerable<AttackTag> attacks = null, IEnumerable<DamageType> damageTypes = null,
            bool enemyAttacks = false, bool damageOverTime = false, float minDamage = 0f)
        {
            if (attacks != null) onlyAttacks.AddRange(attacks);
            if (damageTypes != null) onlyDamageTypes.AddRange(damageTypes);
            enemyAttacksCount = enemyAttacks;
            damageOverTimeCounts = damageOverTime;
            minimumDamage = minDamage;
        }

        /// <summary>Does this hit count? `reason` says why not.</summary>
        public bool Accepts(in HitInfo hit, out string reason)
        {
            if (hit.AttackerTeam == Team.Enemy && !enemyAttacksCount) { reason = "enemy attacks don't count"; return false; }
            if (hit.AttackerTeam == Team.World) { reason = "world objects don't hit switches"; return false; }
            if (hit.IsDamageOverTime && !damageOverTimeCounts) { reason = "damage over time doesn't count"; return false; }
            if (hit.Damage < minimumDamage) { reason = $"too weak ({hit.Damage:0.#} < {minimumDamage:0.#})"; return false; }

            // Enemy attacks are untagged: the tag list filters player attacks only.
            if (onlyAttacks.Count > 0 && hit.AttackerTeam == Team.Player && !ContainsAsset(onlyAttacks, hit.Tag))
            {
                reason = $"needs {NamesOf(onlyAttacks)}";
                return false;
            }
            if (onlyDamageTypes.Count > 0 && !ContainsAsset(onlyDamageTypes, hit.Type))
            {
                reason = $"needs {NamesOf(onlyDamageTypes)} damage";
                return false;
            }
            reason = "";
            return true;
        }

        /// <summary>F1 overlay line ("Pinball only, min 10 dmg").</summary>
        public string Describe()
        {
            string text = onlyAttacks.Count > 0 ? $"{NamesOf(onlyAttacks)} only" : "any attack";
            if (onlyDamageTypes.Count > 0) text += $", {NamesOf(onlyDamageTypes)} damage";
            if (minimumDamage > 0f) text += $", min {minimumDamage:0.#} dmg";
            if (enemyAttacksCount) text += ", enemies too";
            return text;
        }

        // Skip None entries rather than matching untagged hits.
        private static bool ContainsAsset<T>(List<T> list, T asset) where T : UnityEngine.Object =>
            asset != null && list.Contains(asset);

        private static string NamesOf<T>(List<T> list) where T : UnityEngine.Object
        {
            var names = new List<string>();
            foreach (T entry in list) if (entry != null) names.Add(entry.name);
            return names.Count > 0 ? string.Join(" / ", names) : "(empty slot)";
        }
    }
}
