using System;
using System.Collections.Generic;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>
    /// An enemy's guard number. Rules: GuardPool (tested). Numbers: Max Guard and friends on the CombatantStats.
    ///   The guarding enemy (its IHitInterceptor) calls Block for every hit it blocks.
    ///   Chip: guard -= Guard Damage. Break (0 left, or BreaksGuard): stagger through KnockbackReceiver, then full again.
    ///   DoT ticks never touch it. Enemies only: the player's guard doesn't use it.
    /// Announces Chipped / Broke / Refilled; views draw (ShieldView), CombatFeedback and CombatSoundsView react.
    /// </summary>
    [DisallowMultipleComponent]
    public class GuardMeter : MonoBehaviour, IDebugInfo
    {
        private readonly GuardPool pool = new GuardPool();
        private Health health;
        private KnockbackReceiver knockback;
        private CombatantStats stats;

        private static readonly List<GuardMeter> active = new List<GuardMeter>();

        /// <summary>Every enabled meter (F1 overlay).</summary>
        public static IReadOnlyList<GuardMeter> Active => active;

        /// <summary>A blocked hit wore the guard down (amount taken).</summary>
        public event Action<float> Chipped;
        /// <summary>The guard broke: stagger starts.</summary>
        public event Action<GuardBreak> Broke;
        /// <summary>Stagger over: guard full again.</summary>
        public event Action Refilled;
        /// <summary>Any guard broke, with the hit that broke it. Feedback and sounds.</summary>
        public static event Action<GuardMeter, GuardBreak, HitInfo> AnyBroke;

        public float Current => pool.Current;
        public float Max => pool.Max;
        /// <summary>Has a guard number (Max Guard above 0).</summary>
        public bool HasMeter => pool.HasMeter;
        public bool IsBroken => pool.Broken;
        /// <summary>Guard left, 0..1. 0 while broken.</summary>
        public float Fraction => pool.HasMeter ? pool.Current / pool.Max : 0f;
        /// <summary>Stagger left (s) while broken.</summary>
        public float StaggerLeft => pool.StaggerLeft;

        private void Awake()
        {
            health = GetComponentInParent<Health>();
            knockback = GetComponentInParent<KnockbackReceiver>();
            stats = health != null ? health.Stats : null;
            ApplyStats();
        }

        private void OnEnable()
        {
            active.Add(this);
            if (stats != null) stats.Changed += ApplyStats; // Inspector edits apply live
        }

        private void OnDisable()
        {
            active.Remove(this);
            if (stats != null) stats.Changed -= ApplyStats;
        }

        private void ApplyStats()
        {
            if (stats == null) pool.Configure(0f, 0f, 0f, 0f);
            else pool.Configure(stats.MaxGuard, stats.GuardRegen, stats.GuardRegenDelay, stats.GuardBreakStagger);
        }

        private void Update()
        {
            if (!pool.Tick(Time.deltaTime)) return;
            if (pool.HasMeter)
                GameLog.Write(LogCategory.Hits, $"{name} guard back up: {pool.Current:0}/{pool.Max:0}", this);
            SafeEvent.Raise(Refilled, this);
        }

        /// <summary>A hit was blocked (call from the guarding IHitInterceptor). Returns how the guard broke, or None.</summary>
        public GuardBreak Block(HitInfo hit)
        {
            if (hit.IsDamageOverTime) return GuardBreak.None; // DoT never touches guard
            float guardDamage = Mathf.Max(0f, hit.GuardDamage ?? hit.Damage);
            float before = pool.Current;
            GuardBreak result = pool.Block(guardDamage, hit.BreaksGuard);
            string by = hit.Source != null ? hit.Source.name : hit.AttackerTeam.ToString();

            if (result == GuardBreak.None)
            {
                if (!pool.HasMeter || pool.Broken) return result;
                GameLog.Write(LogCategory.Hits, $"{name} guard chipped by {by}: -{guardDamage:0.#} -> " +
                    $"{pool.Current:0.#}/{pool.Max:0}, regrows {pool.RegenPerSecond:0.#}/s after {pool.RegenDelay:0.#}s", this);
                SafeEvent.Raise(Chipped, guardDamage, this);
                return result;
            }

            if (knockback != null) knockback.Stun(pool.BreakStagger, ignoreImmunity: true); // a break always staggers
            string how = result == GuardBreak.Flag
                ? $"BreaksGuard flag, {before:0.#}/{pool.Max:0} left" + (pool.HasMeter ? "" : ", no meter")
                : $"worn down, last hit -{guardDamage:0.#}";
            GameLog.Write(LogCategory.Hits, $"{name} guard BROKEN by {by} ({how}): staggered {pool.BreakStagger:0.##}s, " +
                "then full again", this);
            SafeEvent.Raise(Broke, result, this);
            SafeEvent.Raise(AnyBroke, this, result, hit, this);
            return result;
        }

        // ---------- F1 ----------

        public string DebugTitle => $"Guard ({name})";

        public void AppendDebugInfo(System.Text.StringBuilder into) => into.AppendLine(Summary());

        /// <summary>"guard 28/40, regrows in 1.2s". One line.</summary>
        public string Summary()
        {
            if (!pool.HasMeter) return pool.Broken ? $"no meter, broken {pool.StaggerLeft:0.0}s" : "no meter (BreaksGuard only)";
            if (pool.Broken) return $"guard BROKEN, staggered {pool.StaggerLeft:0.0}s more";
            string regen = pool.Current >= pool.Max ? "" : pool.RegenIn > 0f ? $", regrows in {pool.RegenIn:0.0}s" : ", regrowing";
            return $"guard {pool.Current:0.#}/{pool.Max:0}{regen}";
        }
    }
}
