using GarlicGame.Combat;
using GarlicGame.Weapons;
using NUnit.Framework;
using UnityEditor;

namespace GarlicGame.Tests
{
    /// <summary>GuardPool: enemy guard meter. Chip, break, refill, regen, Max 0, charged moves, BreaksGuard.</summary>
    public class GuardPoolTests
    {
        private readonly TestAssets assets = new TestAssets();

        [TearDown]
        public void TearDown() => assets.DestroyAll();

        // Shield's starting numbers: 40 guard, 10/s after 2 s, 1.5 s stagger.
        private static GuardPool Shield()
        {
            var pool = new GuardPool();
            pool.Configure(40f, 10f, 2f, 1.5f);
            return pool;
        }

        [Test]
        public void BlockedHit_ChipsByItsGuardDamage()
        {
            GuardPool pool = Shield();
            Assert.AreEqual(GuardBreak.None, pool.Block(10f, breaksGuard: false));
            Assert.AreEqual(30f, pool.Current, 0.001f);
            Assert.IsFalse(pool.Broken);
        }

        [Test]
        public void WornToZero_Breaks()
        {
            GuardPool pool = Shield();
            for (int i = 0; i < 3; i++) Assert.AreEqual(GuardBreak.None, pool.Block(10f, false), $"light {i + 1}");
            Assert.AreEqual(GuardBreak.WornDown, pool.Block(10f, false), "4th sword light breaks 40");
            Assert.IsTrue(pool.Broken);
            Assert.AreEqual(0f, pool.Current);
            Assert.AreEqual(1.5f, pool.StaggerLeft, 0.001f);
        }

        [Test]
        public void AfterTheStagger_RefillsToFull()
        {
            GuardPool pool = Shield();
            pool.Block(50f, false);
            Assert.IsFalse(pool.Tick(1f), "still staggered");
            Assert.IsTrue(pool.Broken);
            Assert.IsTrue(pool.Tick(0.6f), "stagger over");
            Assert.IsFalse(pool.Broken);
            Assert.AreEqual(40f, pool.Current);
        }

        [Test]
        public void WhileBroken_BlocksChangeNothing()
        {
            GuardPool pool = Shield();
            pool.Block(50f, false);
            Assert.AreEqual(GuardBreak.None, pool.Block(10f, true));
            Assert.AreEqual(1.5f, pool.StaggerLeft, 0.001f, "no second break");
        }

        [Test]
        public void Regrows_OnlyAfterTheDelay()
        {
            GuardPool pool = Shield();
            pool.Block(20f, false); // 20 left
            pool.Tick(1.9f);
            Assert.AreEqual(20f, pool.Current, 0.001f, "inside the delay");
            pool.Tick(0.6f); // 0.5 s past the delay
            Assert.AreEqual(25f, pool.Current, 0.001f);
            pool.Tick(10f);
            Assert.AreEqual(40f, pool.Current, 0.001f, "never above max");
        }

        [Test]
        public void KeepsBeingHit_NoRegen()
        {
            GuardPool pool = Shield();
            for (int i = 0; i < 3; i++)
            {
                pool.Block(5f, false);
                pool.Tick(1.5f); // each block restarts the delay
            }
            Assert.AreEqual(25f, pool.Current, 0.001f);
        }

        [Test]
        public void MaxZero_GuardsAsBefore()
        {
            var pool = new GuardPool();
            pool.Configure(0f, 10f, 2f, 1.5f);
            Assert.IsFalse(pool.HasMeter);
            for (int i = 0; i < 20; i++) Assert.AreEqual(GuardBreak.None, pool.Block(100f, false), "blocks never wear it");
            Assert.AreEqual(GuardBreak.Flag, pool.Block(1f, true), "BreaksGuard still breaks");
            Assert.AreEqual(1.5f, pool.StaggerLeft, 0.001f, "same stagger");
        }

        [Test]
        public void BreaksGuardHit_BreaksAnySizeInOneHit()
        {
            var pool = new GuardPool();
            pool.Configure(10000f, 10f, 2f, 1.5f);
            Assert.AreEqual(GuardBreak.Flag, pool.Block(0f, true));
            Assert.IsTrue(pool.Broken);
            Assert.AreEqual(0f, pool.Current);
        }

        [Test]
        public void ChargedMove_PartialChargeChips_FullChargeBreaks()
        {
            // Sword heavy: guard damage 14 -> 36, breaks at full charge only.
            var heavy = assets.Make<LungeMoveSettings>();
            var so = new SerializedObject(heavy);
            so.FindProperty("guardDamage").floatValue = 14f;
            so.FindProperty("guardDamageAtFullCharge").floatValue = 36f;
            so.FindProperty("breaksGuard").boolValue = true;
            so.FindProperty("guardBreakMinCharge").floatValue = 1f;
            so.ApplyModifiedPropertiesWithoutUndo();

            Assert.AreEqual(25f, heavy.GuardDamageFor(0.5f), 0.001f, "scales like damage");
            Assert.IsFalse(heavy.BreaksGuardAt(0.99f));
            Assert.IsTrue(heavy.BreaksGuardAt(1f));

            GuardPool pool = Shield();
            Assert.AreEqual(GuardBreak.None, pool.Block(heavy.GuardDamageFor(0.5f), heavy.BreaksGuardAt(0.5f)));
            Assert.AreEqual(15f, pool.Current, 0.001f, "half charge chips 25");

            GuardPool fresh = Shield();
            Assert.AreEqual(GuardBreak.Flag, fresh.Block(heavy.GuardDamageFor(1f), heavy.BreaksGuardAt(1f)));
        }

        [Test]
        public void LightMove_NeverBreaksOutright()
        {
            var light = assets.Make<SwingMoveSettings>();
            Assert.IsFalse(light.BreaksGuardAt(1f));
            Assert.AreEqual(light.GuardDamage, light.GuardDamageFor(1f), "lights ignore power");
        }
    }
}
