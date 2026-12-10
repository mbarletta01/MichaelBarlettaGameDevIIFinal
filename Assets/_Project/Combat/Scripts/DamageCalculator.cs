using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>
    /// The one place final damage is computed (called by Health.ApplyDamage).
    /// Order per hit / DoT tick:
    ///   0. Guards already ran (Hurtbox). Nothing left = 0.
    ///   1. Buffs: x attacker's damage dealt x target's damage taken (BuffMultiplier). Before defenses, so a
    ///      damage buff also pushes through armor. Applies to DoT ticks too (taken only: ticks have no attacker).
    ///   2. Ignores Defenses? skip to 5.
    ///   3. Resistance: x multiplier for the Damage Type. Untyped = x1, immune = 0.
    ///   4. Armor: hit-size based (ApplyArmor). DoT ticks skip unless configured.
    ///   5. Rules: round, then Minimum Damage (DamageRules).
    /// Resistance = matchups (%). Armor = hit size: shrug off weak hits, still fear big ones.
    /// </summary>
    public static class DamageCalculator
    {
        /// <summary>Final damage to `target` (null stats = no defenses), with project DamageRules.</summary>
        public static float Calculate(in HitInfo hit, CombatantStats target) => Calculate(hit, target, DamageRules.Current);

        /// <summary>Same, explicit rules. Null = no rounding / minimum (tests).</summary>
        public static float Calculate(in HitInfo hit, CombatantStats target, DamageRules rules) =>
            Calculate(hit, target, rules, 1f);

        /// <summary>Same, with a buff multiplier (BuffMultiplier). 1 = no buffs.</summary>
        public static float Calculate(in HitInfo hit, CombatantStats target, DamageRules rules, float buffMultiplier)
        {
            float damage = Mathf.Max(0f, hit.Damage) * Mathf.Max(0f, buffMultiplier);
            if (damage <= 0f) return 0f; // guarded down to nothing stays nothing: no minimum damage

            if (!hit.IgnoresDefenses && target != null)
            {
                float resistance = target.ResistanceTo(hit.Type);
                if (resistance <= 0f) return 0f; // immune: no minimum damage either
                damage *= resistance;

                bool armorApplies = !hit.IsDamageOverTime || hit.ArmorAppliesToDot;
                if (armorApplies) damage = ApplyArmor(damage, target.Armor, target.ArmorMinDamageFraction);
            }

            return ApplyRules(damage, rules);
        }

        /// <summary>Buff step: attacker's damage dealt x target's damage taken. Negative counts as 0.</summary>
        public static float BuffMultiplier(float dealtByAttacker, float takenByTarget) =>
            Mathf.Max(0f, dealtByAttacker) * Mathf.Max(0f, takenByTarget);

        /// <summary>
        /// Armor: after = damage² / (damage + armor).
        ///   hit = armor      -> loses half
        ///   hit = 3x armor   -> loses 1/4     hit = armor/3  -> loses 3/4
        ///   hit = 10x armor  -> loses ~9%     hit = armor/10 -> loses ~91%
        /// "Armor 20" = a 20-damage hit is halved. Never 0; `minFraction` caps the reduction.
        /// </summary>
        public static float ApplyArmor(float damage, float armor, float minFraction)
        {
            if (armor <= 0f || damage <= 0f) return damage;
            float reduced = damage * damage / (damage + armor);
            return Mathf.Max(reduced, damage * Mathf.Clamp01(minFraction));
        }

        private static float ApplyRules(float damage, DamageRules rules)
        {
            if (rules == null) return damage;
            // Floor(x + 0.5): Mathf.Round rounds 0.5 / 2.5 to even.
            if (rules.WholeNumberDamage) damage = Mathf.Floor(damage + 0.5f);
            return Mathf.Max(damage, rules.MinimumDamage);
        }
    }
}
