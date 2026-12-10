using System;
using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Weapons
{
    /// <summary>
    /// Lands a move's hits: once per target via its Hurtbox, energy for unguarded fighter hits (not world objects),
    /// one freeze per move. Applies the weapon's tier multiplier and element (read when the move starts, so an
    /// arrow keeps what it was fired with). Moves say where; this does the rest.
    /// </summary>
    public class MoveHits
    {
        private readonly AttackContext context;
        private readonly AttackMoveSettings settings;
        private readonly HashSet<Hurtbox> hit = new HashSet<Hurtbox>();
        private WeaponHitBonus bonus;
        private bool froze;

        /// <summary>An element hit landed unguarded: (attacker, element, where). Views burst.</summary>
        public static event Action<GameObject, ElementDefinition, Vector2> AnyElementHit;

        // Domain reload may be off: forget old listeners each Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticEvents() => AnyElementHit = null;

        public MoveHits(AttackContext context, AttackMoveSettings settings)
        {
            this.context = context;
            this.settings = settings;
            bonus = context.Bonus;
        }

        /// <summary>Targets hit so far this move.</summary>
        public int Count => hit.Count;

        /// <summary>The move's charge 0..1 (lights 0): sets guard damage and guard breaking.</summary>
        public float Power { get; set; }

        /// <summary>Element these hits carry. Null = plain.</summary>
        public ElementDefinition Element => bonus.Element;

        /// <summary>New swing: forget who was hit, read the weapon's bonus again.</summary>
        public void Reset()
        {
            hit.Clear();
            froze = false;
            bonus = context.Bonus;
        }

        /// <summary>Hit `target` once per move. True if landed or blocked; false if ally, already hit, or ignored.</summary>
        public bool TryHit(Hurtbox target, float damage, Vector2 knockbackDirection, float knockback, Vector2 origin)
        {
            if (target == null || target.Team == context.Team || hit.Contains(target)) return false;

            var info = new HitInfo
            {
                Damage = damage * Mathf.Max(0f, bonus.DamageMultiplier), // tier: damage only
                KnockbackDirection = knockbackDirection,
                KnockbackSpeed = knockback,
                AttackerTeam = context.Team,
                Source = context.Owner,
                Origin = origin,
                BreaksGuard = settings.BreaksGuardAt(Power),
                GuardDamage = settings.GuardDamageFor(Power),
                Type = WeaponElementRules.TypeFor(settings, bonus.Element),
                ApplyDamageOverTime = WeaponElementRules.StatusFor(settings, bonus.Element),
                Tag = settings.AttackTag,
                Heavy = settings is ChargedMoveSettings,
            };
            HitOutcome outcome = target.TryReceiveHit(info);
            if (outcome == HitOutcome.Ignored) return false;

            hit.Add(target);
            if (outcome == HitOutcome.Hit && context.Energy != null && target.Team != Team.World)
                context.Energy.Gain(settings.EnergyOnHit);
            if (outcome == HitOutcome.Hit && bonus.Element != null)
                SafeEvent.Raise(AnyElementHit, context.Owner, bonus.Element, HitPoint(target));
            if (!froze)
            {
                froze = true;
                HitStop.RequestForHit(settings.Hitstop, damage); // authored damage: tiers don't lengthen the freeze
            }
            return true;
        }

        /// <summary>Knockback direction: along the attack vs away from `from`, per Knockback Away From Attacker.</summary>
        public Vector2 KnockbackDirection(Vector2 attackDirection, Vector2 from, Vector2 targetPosition)
        {
            Vector2 away = targetPosition - from;
            if (away.sqrMagnitude < 0.0001f) return attackDirection;
            Vector2 dir = Vector2.Lerp(attackDirection, away.normalized, settings.KnockbackAwayFromAttacker);
            return dir.sqrMagnitude > 0.0001f ? dir.normalized : attackDirection;
        }

        private static Vector2 HitPoint(Hurtbox target) =>
            target.Collider != null ? (Vector2)target.Collider.bounds.center : (Vector2)target.transform.position;
    }
}
