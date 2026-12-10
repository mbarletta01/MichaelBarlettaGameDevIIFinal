using System;
using System.Collections.Generic;
using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// The body of anything hittable: size, health, defenses, hit reactions. One per character type.
    /// Stats = body, Config = brain. Applied by Health.
    /// </summary>
    [CreateAssetMenu(fileName = "CombatantStats", menuName = "GarlicGame/Combatant Stats")]
    public class CombatantStats : ScriptableObject
    {
        /// <summary>How this body takes one damage type.</summary>
        [Serializable]
        public struct Resistance
        {
            public DamageType Type;
            // Modifier, not multiplier: a new row (0) = normal, not immune.
            [Tooltip("0 = normal. -0.5 = half. +1 = double. -1 = immune.")]
            [Range(-1f, 3f)] public float Modifier;
        }

        [Tooltip("Height in tiles (root scale). Player = 1.2. 0 = keep scene scale.")]
        [SerializeField, Min(0f)] private float size;

        [SerializeField, Min(1f)] private float maxHealth = 100f;

        [Header("Defense")]
        [Tooltip("Hit size halved by armor (after resistances). 3x loses 1/4, 10x ~9%; Armor/3 loses 3/4. 0 = none.")]
        [SerializeField, Min(0f)] private float armor;
        [Tooltip("Min share of a hit kept through armor. 0.2 = armor removes at most 80%. 0 = no cap.")]
        [SerializeField, Range(0f, 1f)] private float armorMinDamageFraction = 0.2f;
        [Tooltip("Per-type multipliers. Unlisted = normal. Rows for the same type add.")]
        [SerializeField] private List<Resistance> resistances = new List<Resistance>();

        [Header("Knockback")]
        [Tooltip("Knockback multiplier. 0 = immovable, 1 = normal, 2 = floaty.")]
        [SerializeField, Min(0f)] private float knockbackMultiplier = 1f;

        [Tooltip("Knockback deceleration (tiles/s²). Higher = shorter slide.")]
        [SerializeField, Min(0f)] private float knockbackDeceleration = 40f;

        [Header("Hit Reaction")]
        [Tooltip("Hitstun (s). 0 = never staggered.")]
        [SerializeField, Min(0f)] private float hitstunDuration = 0.25f;

        [Tooltip("Stun immunity after a stun (s); stops stun-lock. 0 = every hit stuns.")]
        [SerializeField, Min(0f)] private float stunImmunityAfterStun = 0.6f;

        [Header("Guard (enemies that block, GuardMeter)")]
        [Tooltip("Guard number. Blocked hits wear it by their Guard Damage. 0 = no meter: only BreaksGuard breaks it.")]
        [SerializeField, Min(0f)] private float maxGuard;
        [Tooltip("Guard regrown per second once Guard Regen Delay has passed.")]
        [SerializeField, Min(0f)] private float guardRegen = 10f;
        [Tooltip("Seconds without a blocked hit before the guard regrows.")]
        [SerializeField, Min(0f)] private float guardRegenDelay = 2f;
        [Tooltip("Stagger when the guard breaks (s). Then the guard refills to full.")]
        [SerializeField, Min(0f)] private float guardBreakStagger = 1.5f;

        /// <summary>Edited in the Inspector (Editor only). For values copied out once, like size.</summary>
        public event Action Changed;

        private void OnValidate() => Changed?.Invoke();

        public float Size => size;
        public float MaxHealth => maxHealth;
        public float Armor => armor;
        public float ArmorMinDamageFraction => armorMinDamageFraction;
        public float KnockbackMultiplier => knockbackMultiplier;
        public float KnockbackDeceleration => knockbackDeceleration;
        public float HitstunDuration => hitstunDuration;
        public float StunImmunityAfterStun => stunImmunityAfterStun;
        public float MaxGuard => maxGuard;
        public float GuardRegen => guardRegen;
        public float GuardRegenDelay => guardRegenDelay;
        public float GuardBreakStagger => guardBreakStagger;

        /// <summary>Type multiplier: 1 + sum of row modifiers, min 0. Untyped / unlisted = 1.</summary>
        public float ResistanceTo(DamageType type)
        {
            if (type == null) return 1f;
            float modifier = 0f;
            foreach (Resistance r in resistances)
                if (r.Type == type) modifier += r.Modifier;
            return Mathf.Max(0f, 1f + modifier);
        }

        /// <summary>Immune to this type (resistance -1 or lower).</summary>
        public bool IsImmuneTo(DamageType type) => ResistanceTo(type) <= 0f;
    }
}
