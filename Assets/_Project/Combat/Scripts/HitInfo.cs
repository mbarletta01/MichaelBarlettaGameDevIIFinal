using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Combat
{
    public enum Team
    {
        Player,
        Enemy,
        /// <summary>World objects: hit by both sides, attack no one. Each filters its own hits.</summary>
        World,
    }

    /// <summary>Hit result, returned to the attacker.</summary>
    public enum HitOutcome
    {
        Ignored,        // ignored: same team, own attack, invulnerable or dead
        Hit,            // full hit landed
        Blocked,        // guarded: reduced damage/knockback
        PerfectBlocked, // perfect guard: no damage; attacker should be punished
    }

    /// <summary>
    /// Everything a hit carries to a Hurtbox. Fresh struct per hit.
    /// All flags false = normal hit.
    /// </summary>
    public struct HitInfo
    {
        public float Damage;
        public Vector2 KnockbackDirection; // unit vector
        public float KnockbackSpeed;       // tiles/sec at the moment of impact (before target resistance)
        public Team AttackerTeam;

        /// <summary>Attacker (stunned by perfect guard). Never hit by its own attack.</summary>
        public GameObject Source;

        /// <summary>Where the hit comes from, for guard front/back. Impact point for projectiles / hazards.</summary>
        public Vector2 Origin;

        /// <summary>Unblockable (e.g. hazard ticks).</summary>
        public bool Unblockable;

        /// <summary>Blockable, but perfect guard doesn't stun the Source (e.g. projectiles).</summary>
        public bool NotParryable;

        /// <summary>Damage without stun or post-hit i-frames (e.g. DoT ticks).</summary>
        public bool NoHitstun;

        /// <summary>Friendly fire. Still never hits the Source.</summary>
        public bool HitsAllies;

        /// <summary>Breaks guards that respect it (enemy shields): empties the guard at once.</summary>
        public bool BreaksGuard;

        /// <summary>Guard worn off a guarding enemy when blocked (GuardMeter). Null = same as Damage.</summary>
        public float? GuardDamage;

        /// <summary>Attack tag from its config. World objects filter on it. Null = untagged.</summary>
        public AttackTag Tag;

        /// <summary>A charged heavy attack. World objects may react more (a push block slides instead of stepping).</summary>
        public bool Heavy;

        // ---------- Damage model (see DamageCalculator) ----------

        /// <summary>Damage type for resistances. Null = untyped (armor still applies).</summary>
        public DamageType Type;

        /// <summary>Skip armor and resistances (self-destruct, scripted kills).</summary>
        public bool IgnoresDefenses;

        /// <summary>DoT tick. Skips armor unless its config says otherwise.</summary>
        public bool IsDamageOverTime;

        /// <summary>DoT only: armor applies anyway.</summary>
        public bool ArmorAppliesToDot;

        /// <summary>Lands through invulnerability. For DoT ticks.</summary>
        public bool IgnoresInvulnerability;

        /// <summary>DoT left on an unguarded hit. Null = none.</summary>
        public DamageOverTimeConfig ApplyDamageOverTime;
    }

    // Interfaces: Hurtbox only needs something that provides IsInvulnerable / Intercept.

    /// <summary>Can ignore hits for a while (dodge i-frames).</summary>
    public interface IInvulnerable
    {
        bool IsInvulnerable { get; }
    }

    /// <summary>First look at a hit (guard, shield). May reduce it; returns Hit, Blocked or PerfectBlocked.</summary>
    public interface IHitInterceptor
    {
        HitOutcome Intercept(ref HitInfo hit);
    }
}
