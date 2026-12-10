using System.Collections.Generic;
using UnityEngine;

namespace GarlicGame.Weapons
{
    /// <summary>Upgrade rules: current tier, cost, can upgrade, tier after. Tiers are 1-based. Plain, tested.</summary>
    public static class WeaponUpgradeRules
    {
        public enum Check { Ready, MaxTier, NotEnoughMaterial }

        /// <summary>`tier` kept inside 1..tierCount.</summary>
        public static int Clamp(int tier, int tierCount) => Mathf.Clamp(tier, 1, Mathf.Max(1, tierCount));

        public static bool IsMax(int tier, int tierCount) => Clamp(tier, tierCount) >= Mathf.Max(1, tierCount);

        /// <summary>Tier after one upgrade; stays at max.</summary>
        public static int TierAfter(int tier, int tierCount) => Clamp(Clamp(tier, tierCount) + 1, tierCount);

        /// <summary>
        /// Material to go from `tier` to the next. costPerStep[0] = 1 -> 2. Short list: last entry repeats.
        /// Empty list = free.
        /// </summary>
        public static int CostToNext(IReadOnlyList<int> costPerStep, int tier)
        {
            if (costPerStep == null || costPerStep.Count == 0) return 0;
            int step = Mathf.Clamp(tier - 1, 0, costPerStep.Count - 1);
            return Mathf.Max(0, costPerStep[step]);
        }

        /// <summary>Can it be upgraded now, and if not, why.</summary>
        public static Check CanUpgrade(int tier, int tierCount, int materialOwned, IReadOnlyList<int> costPerStep)
        {
            if (IsMax(tier, tierCount)) return Check.MaxTier;
            return materialOwned >= CostToNext(costPerStep, Clamp(tier, tierCount)) ? Check.Ready : Check.NotEnoughMaterial;
        }

        /// <summary>A move's damage at `power` (0..1) with a tier multiplier. Before the target's defenses.</summary>
        public static float MoveDamage(AttackMoveSettings move, float power, float tierMultiplier) =>
            move != null ? move.DamageFor(power) * Mathf.Max(0f, tierMultiplier) : 0f;
    }
}
