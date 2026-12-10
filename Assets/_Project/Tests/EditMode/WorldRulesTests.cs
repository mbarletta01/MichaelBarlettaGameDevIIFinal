using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.World;
using NUnit.Framework;
using UnityEngine;

namespace GarlicGame.Tests
{
    /// <summary>World rules: signal combining, switches, hit filters.</summary>
    public class WorldRulesTests
    {
        // ---------- SignalRules ----------

        [Test]
        public void All_NeedsEverySource()
        {
            Assert.IsFalse(SignalRules.IsSatisfied(2, 3, SignalMode.All, 1, false));
            Assert.IsTrue(SignalRules.IsSatisfied(3, 3, SignalMode.All, 1, false));
        }

        [Test]
        public void All_WithNoSources_IsNotMet()
        {
            // Unwired gates stay shut.
            Assert.IsFalse(SignalRules.IsSatisfied(0, 0, SignalMode.All, 1, false));
        }

        [Test]
        public void Any_And_AtLeast()
        {
            Assert.IsFalse(SignalRules.IsSatisfied(0, 3, SignalMode.Any, 1, false));
            Assert.IsTrue(SignalRules.IsSatisfied(1, 3, SignalMode.Any, 1, false));
            Assert.IsFalse(SignalRules.IsSatisfied(1, 4, SignalMode.AtLeast, 2, false));
            Assert.IsTrue(SignalRules.IsSatisfied(2, 4, SignalMode.AtLeast, 2, false));
        }

        [Test]
        public void Invert_FlipsTheAnswer()
        {
            Assert.IsTrue(SignalRules.IsSatisfied(0, 1, SignalMode.Any, 1, true));
            Assert.IsFalse(SignalRules.IsSatisfied(1, 1, SignalMode.Any, 1, true));
        }

        // ---------- SwitchState ----------

        [Test]
        public void Toggle_FlipsOnEachHit_ButNotWithinTheCooldown()
        {
            var state = new SwitchState();
            Assert.IsTrue(state.Hit(0f, SwitchMode.Toggle, 0.3f, 4f));
            Assert.IsTrue(state.IsOn);
            Assert.IsFalse(state.Hit(0.1f, SwitchMode.Toggle, 0.3f, 4f), "second touch of the same swing counts once");
            Assert.IsTrue(state.IsOn);
            Assert.IsTrue(state.Hit(0.5f, SwitchMode.Toggle, 0.3f, 4f));
            Assert.IsFalse(state.IsOn);
        }

        [Test]
        public void StayOn_LatchesOnTheFirstHit()
        {
            var state = new SwitchState();
            Assert.IsTrue(state.Hit(0f, SwitchMode.StayOn, 0f, 4f));
            Assert.IsFalse(state.Hit(1f, SwitchMode.StayOn, 0f, 4f));
            Assert.IsFalse(state.Tick(100f));
            Assert.IsTrue(state.IsOn);
        }

        [Test]
        public void Timed_RunsOut_AndReHitRestartsTheTimer()
        {
            var state = new SwitchState();
            state.Hit(0f, SwitchMode.Timed, 0f, 4f);
            Assert.IsFalse(state.Tick(3f));
            Assert.AreEqual(1f, state.TimeLeft(3f), 0.0001f);

            Assert.IsFalse(state.Hit(3f, SwitchMode.Timed, 0f, 4f), "already on: no change, timer restarts");
            Assert.IsFalse(state.Tick(6.5f));
            Assert.IsTrue(state.Tick(7f));
            Assert.IsFalse(state.IsOn);
        }

        // ---------- HitFilter ----------

        [Test]
        public void EmptyFilter_TakesPlayerHits_NotEnemyHitsOrDamageOverTime()
        {
            var filter = new HitFilter();
            Assert.IsTrue(filter.Accepts(PlayerHit(null), out _));
            Assert.IsFalse(filter.Accepts(new HitInfo { AttackerTeam = Team.Enemy, Damage = 5f }, out _));
            HitInfo tick = PlayerHit(null);
            tick.IsDamageOverTime = true;
            Assert.IsFalse(filter.Accepts(tick, out _));
        }

        [Test]
        public void AttackList_OnlyTheseAttacksCount()
        {
            var pinball = ScriptableObject.CreateInstance<AttackTag>();
            var basic = ScriptableObject.CreateInstance<AttackTag>();
            var filter = new HitFilter(attacks: new[] { pinball });

            Assert.IsTrue(filter.Accepts(PlayerHit(pinball), out _));
            Assert.IsFalse(filter.Accepts(PlayerHit(basic), out _));
            Assert.IsFalse(filter.Accepts(PlayerHit(null), out _), "an untagged attack doesn't pass a tag filter");

            Object.DestroyImmediate(pinball);
            Object.DestroyImmediate(basic);
        }

        [Test]
        public void EnemyAttacks_CountWhenAllowed_EvenWithAnAttackList()
        {
            var pinball = ScriptableObject.CreateInstance<AttackTag>();
            var filter = new HitFilter(attacks: new[] { pinball }, enemyAttacks: true);
            Assert.IsTrue(filter.Accepts(new HitInfo { AttackerTeam = Team.Enemy, Damage = 5f }, out _));
            Object.DestroyImmediate(pinball);
        }

        [Test]
        public void MinimumDamage_And_DamageTypes()
        {
            var fire = ScriptableObject.CreateInstance<DamageType>();
            var filter = new HitFilter(damageTypes: new[] { fire }, minDamage: 10f);

            HitInfo weakFire = PlayerHit(null);
            weakFire.Type = fire;
            weakFire.Damage = 5f;
            Assert.IsFalse(filter.Accepts(weakFire, out _));

            HitInfo strongFire = weakFire;
            strongFire.Damage = 12f;
            Assert.IsTrue(filter.Accepts(strongFire, out _));

            HitInfo strongPlain = PlayerHit(null);
            strongPlain.Damage = 12f;
            Assert.IsFalse(filter.Accepts(strongPlain, out _));

            Object.DestroyImmediate(fire);
        }

        private static HitInfo PlayerHit(AttackTag tag) =>
            new HitInfo { AttackerTeam = Team.Player, Damage = 5f, Tag = tag };
    }
}
