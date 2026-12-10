using GarlicGame.Combat;
using GarlicGame.Data;
using NUnit.Framework;

namespace GarlicGame.Tests
{
    /// <summary>DamageCalculator and DoT tick maths.</summary>
    public class DamageTests
    {
        private TestAssets assets;
        private DamageRules rules; // defaults: whole numbers, minimum 1
        private DamageType fire;

        [SetUp]
        public void SetUp()
        {
            assets = new TestAssets();
            rules = assets.Rules();
            fire = assets.Make<DamageType>("Fire");
        }

        [TearDown]
        public void TearDown() => assets.DestroyAll();

        private static HitInfo Hit(float damage, DamageType type = null) => new HitInfo { Damage = damage, Type = type };

        // ---------- Rules: rounding and minimum ----------

        [Test]
        public void NoStats_RoundsToWholeNumber()
        {
            Assert.AreEqual(10f, DamageCalculator.Calculate(Hit(10.4f), null, rules));
            Assert.AreEqual(3f, DamageCalculator.Calculate(Hit(2.5f), null, rules), "halves round up, not to even");
        }

        [Test]
        public void ZeroDamage_StaysZero_NoMinimum()
        {
            Assert.AreEqual(0f, DamageCalculator.Calculate(Hit(0f), null, rules));
        }

        [Test]
        public void TinyHit_GetsMinimumDamage()
        {
            Assert.AreEqual(1f, DamageCalculator.Calculate(Hit(0.2f), null, rules));
        }

        [Test]
        public void WholeNumbersOff_KeepsFractions()
        {
            DamageRules raw = assets.Rules(wholeNumbers: false, minimum: 0f);
            Assert.AreEqual(2.5f, DamageCalculator.Calculate(Hit(2.5f), null, raw), 1e-4f);
        }

        // ---------- Resistances ----------

        [Test]
        public void Resistance_Halves()
        {
            CombatantStats stats = assets.Stats(0f, 0.2f, (fire, -0.5f));
            Assert.AreEqual(10f, DamageCalculator.Calculate(Hit(20f, fire), stats, rules));
        }

        [Test]
        public void Weakness_Doubles()
        {
            CombatantStats stats = assets.Stats(0f, 0.2f, (fire, 1f));
            Assert.AreEqual(40f, DamageCalculator.Calculate(Hit(20f, fire), stats, rules));
        }

        [Test]
        public void Immune_TakesNothing_EvenWithMinimumDamage()
        {
            CombatantStats stats = assets.Stats(0f, 0.2f, (fire, -1f));
            Assert.AreEqual(0f, DamageCalculator.Calculate(Hit(20f, fire), stats, rules));
            Assert.IsTrue(stats.IsImmuneTo(fire));
        }

        [Test]
        public void Untyped_IgnoresResistances()
        {
            CombatantStats stats = assets.Stats(0f, 0.2f, (fire, -1f));
            Assert.AreEqual(20f, DamageCalculator.Calculate(Hit(20f), stats, rules));
        }

        [Test]
        public void DuplicateResistanceRows_AddTogether()
        {
            CombatantStats stats = assets.Stats(0f, 0.2f, (fire, -0.25f), (fire, -0.25f));
            Assert.AreEqual(10f, DamageCalculator.Calculate(Hit(20f, fire), stats, rules));
        }

        // ---------- Armor ----------

        [Test]
        public void Armor_HalvesAHitEqualToIt()
        {
            CombatantStats stats = assets.Stats(armor: 20f);
            Assert.AreEqual(10f, DamageCalculator.Calculate(Hit(20f), stats, rules));
        }

        [Test]
        public void Armor_BigHitsBarelyNotice()
        {
            // 100 against armor 10: 100 * 100 / 110 = 90.9, about 9% lost.
            Assert.AreEqual(90.909f, DamageCalculator.ApplyArmor(100f, 10f, 0f), 1e-3f);
        }

        [Test]
        public void Armor_SmallHitsAreMostlySoaked_ButCappedByMinFraction()
        {
            // 10 vs armor 100: curve gives 0.9, but the 20% floor (2) applies.
            Assert.AreEqual(0.909f, DamageCalculator.ApplyArmor(10f, 100f, 0f), 1e-3f);
            Assert.AreEqual(2f, DamageCalculator.ApplyArmor(10f, 100f, 0.2f), 1e-4f);
        }

        [Test]
        public void Armor_BiggerHitNeverDoesLessDamage()
        {
            float previous = 0f;
            for (int damage = 1; damage <= 300; damage++)
            {
                float result = DamageCalculator.ApplyArmor(damage, 40f, 0.2f);
                Assert.GreaterOrEqual(result, previous, $"damage {damage}");
                Assert.LessOrEqual(result, damage, $"armor never adds damage ({damage})");
                previous = result;
            }
        }

        [Test]
        public void Armor_AppliesAfterResistance()
        {
            // 40 fire, weakness x2 = 80, then armor 80 halves it = 40.
            CombatantStats stats = assets.Stats(80f, 0.2f, (fire, 1f));
            Assert.AreEqual(40f, DamageCalculator.Calculate(Hit(40f, fire), stats, rules));
        }

        [Test]
        public void Armor_SkipsDamageOverTime_UnlessFlagged()
        {
            CombatantStats stats = assets.Stats(armor: 20f);
            var tick = new HitInfo { Damage = 20f, IsDamageOverTime = true };
            Assert.AreEqual(20f, DamageCalculator.Calculate(tick, stats, rules));

            tick.ArmorAppliesToDot = true;
            Assert.AreEqual(10f, DamageCalculator.Calculate(tick, stats, rules));
        }

        [Test]
        public void IgnoresDefenses_SkipsResistanceAndArmor()
        {
            CombatantStats stats = assets.Stats(1000f, 0.2f, (fire, -1f));
            var hit = new HitInfo { Damage = 25f, Type = fire, IgnoresDefenses = true };
            Assert.AreEqual(25f, DamageCalculator.Calculate(hit, stats, rules));
        }

        // ---------- Damage over time ----------

        [Test]
        public void Dot_TickCount_IsDurationOverInterval_Rounded()
        {
            Assert.AreEqual(6, assets.Dot(3f, 0.5f, 3f).TickCount);
            Assert.AreEqual(3, assets.Dot(3f, 0.3f, 1f).TickCount, "1 / 0.3 = 3.33 rounds to 3");
            Assert.AreEqual(1, assets.Dot(3f, 2f, 0.5f).TickCount, "interval longer than duration still ticks once");
        }

        [Test]
        public void Dot_TotalDamage_IsExact()
        {
            Assert.AreEqual(18f, assets.Dot(3f, 0.5f, 3f).TotalDamagePerStack, 1e-4f);
        }
    }
}
