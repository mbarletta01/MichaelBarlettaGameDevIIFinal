using System.Collections.Generic;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>
    /// Runs the DoT effects on one character. Added by Hurtbox on first DoT hit, never by hand.
    /// Each tick is a real Hurtbox hit, flagged: no stun, knockback or re-apply. Rules: DamageOverTimeConfig.
    /// </summary>
    public class DamageOverTimeReceiver : MonoBehaviour
    {
        private class ActiveEffect
        {
            public DamageOverTimeConfig Config;
            public int Stacks;
            public int TicksLeft;
            public float UntilNextTick;
            public Team AttackerTeam;
        }

        private readonly List<ActiveEffect> active = new List<ActiveEffect>();
        private Hurtbox hurtbox;
        private Health health;

        /// <summary>Stacks of an effect on this target (0 = none).</summary>
        public int StacksOf(DamageOverTimeConfig config)
        {
            foreach (ActiveEffect e in active) if (e.Config == config) return e.Stacks;
            return 0;
        }

        /// <summary>The effect closest to its max stacks (0..1 = stacks / max). False = none running.</summary>
        public bool TryGetStrongest(out DamageOverTimeConfig config, out float fullness)
        {
            config = null;
            fullness = 0f;
            foreach (ActiveEffect e in active)
            {
                float f = (float)e.Stacks / Mathf.Max(1, e.Config.MaxStacks);
                if (config != null && f <= fullness) continue;
                config = e.Config;
                fullness = f;
            }
            return config != null;
        }

        private void Awake()
        {
            hurtbox = GetComponent<Hurtbox>();
            health = GetComponentInParent<Health>();
        }

        public void Apply(DamageOverTimeConfig config, Team attackerTeam)
        {
            if (config == null) return;
            foreach (ActiveEffect e in active)
            {
                if (e.Config != config) continue;
                e.Stacks = Mathf.Min(e.Stacks + 1, config.MaxStacks);
                e.TicksLeft = config.TickCount; // count starts over; UntilNextTick is left alone on purpose
                e.AttackerTeam = attackerTeam;
                return;
            }
            active.Add(new ActiveEffect
            {
                Config = config,
                Stacks = 1,
                TicksLeft = config.TickCount,
                UntilNextTick = config.TickInterval,
                AttackerTeam = attackerTeam,
            });
        }

        public void ClearAll() => active.Clear();

        // Scaled time, like everything else.
        private void Update()
        {
            if (hurtbox == null || (health != null && health.IsDead)) { active.Clear(); return; }

            float dt = Time.deltaTime;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                ActiveEffect e = active[i];
                e.UntilNextTick -= dt;

                // Loop, not if: every due tick lands after a long frame.
                while (e.UntilNextTick <= 0f && e.TicksLeft > 0)
                {
                    e.UntilNextTick += e.Config.TickInterval;
                    e.TicksLeft--;
                    Tick(e);
                    if (active.Count == 0) return; // the tick killed the target, and the list was cleared
                }

                if (e.TicksLeft <= 0) active.RemoveAt(i);
            }
        }

        private void Tick(ActiveEffect e)
        {
            hurtbox.TryReceiveHit(new HitInfo
            {
                Damage = e.Config.TickDamage * e.Stacks,
                Type = e.Config.DamageType,
                IsDamageOverTime = true,
                ArmorAppliesToDot = e.Config.ArmorApplies,
                IgnoresInvulnerability = e.Config.TicksThroughInvulnerability,
                KnockbackSpeed = 0f,
                AttackerTeam = e.AttackerTeam,
                HitsAllies = true, // it's already on you: team doesn't matter any more
                Source = null,     // attacker may be gone; never "own attack"
                Origin = transform.position,
                Unblockable = true,
                NotParryable = true,
                NoHitstun = true,
            });
        }
    }
}
