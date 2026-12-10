using GarlicGame.Weapons;
using NUnit.Framework;

namespace GarlicGame.Tests
{
    /// <summary>LightCombo: chained taps step through, wrap, and reset on a gap, a heavy or an interruption.</summary>
    public class LightComboTests
    {
        private const float Reset = 0.3f;

        [Test]
        public void FirstTap_IsStepOne()
        {
            Assert.AreEqual(0, new LightCombo().Next(3, 0f, Reset, fromHeavy: false));
        }

        [Test]
        public void ChainedWhilePlaying_StepsThrough_ThenWraps()
        {
            var combo = new LightCombo();
            Assert.AreEqual(0, combo.Next(3, 0f, Reset, false));
            Assert.AreEqual(1, combo.Next(3, 0.3f, Reset, false), "tap in step 1's chain window");
            Assert.AreEqual(2, combo.Next(3, 0.6f, Reset, false));
            Assert.AreEqual(0, combo.Next(3, 0.9f, Reset, false), "after the last step: back to step 1");
        }

        [Test]
        public void TapSoonAfterTheMoveEnded_Continues()
        {
            var combo = new LightCombo();
            combo.Next(3, 0f, Reset, false);
            combo.Ended(0.4f);
            Assert.AreEqual(1, combo.Next(3, 0.4f + Reset - 0.01f, Reset, false), "just inside Reset Time");
        }

        [Test]
        public void GapPastResetTime_BackToStepOne()
        {
            var combo = new LightCombo();
            combo.Next(3, 0f, Reset, false);
            combo.Next(3, 0.3f, Reset, false);
            combo.Ended(0.6f);
            Assert.AreEqual(0, combo.Next(3, 0.6f + Reset + 0.01f, Reset, false));
        }

        [Test]
        public void OutOfAHeavy_StepOne()
        {
            var combo = new LightCombo();
            combo.Next(3, 0f, Reset, false);
            Assert.AreEqual(0, combo.Next(3, 0.2f, Reset, fromHeavy: true));
        }

        [Test]
        public void Interrupted_StepOne()
        {
            var combo = new LightCombo();
            combo.Next(3, 0f, Reset, false);
            combo.Next(3, 0.3f, Reset, false);
            combo.Break(); // dodge / skill / hit / heavy started
            Assert.AreEqual(0, combo.Next(3, 0.35f, Reset, false));
        }

        [Test]
        public void OneStepWeapon_AlwaysStepOne()
        {
            var combo = new LightCombo();
            for (int i = 0; i < 4; i++) Assert.AreEqual(0, combo.Next(1, i * 0.2f, Reset, false));
        }

        [Test]
        public void NoSteps_NoLight()
        {
            Assert.AreEqual(-1, new LightCombo().Next(0, 0f, Reset, false));
        }

        [Test]
        public void FewerStepsAfterASwitch_StaysInRange()
        {
            var combo = new LightCombo();
            combo.Next(3, 0f, Reset, false);
            combo.Next(3, 0.3f, Reset, false);
            combo.Next(3, 0.6f, Reset, false); // step 3 of the old weapon
            Assert.AreEqual(1, combo.Next(2, 0.7f, Reset, false), "(2 + 1) % 2: still a real step");
        }

        [Test]
        public void Peek_DoesNotAdvance()
        {
            var combo = new LightCombo();
            combo.Next(3, 0f, Reset, false);
            Assert.AreEqual(1, combo.Peek(3, 0.1f, Reset));
            Assert.AreEqual(1, combo.Peek(3, 0.1f, Reset));
            Assert.AreEqual(1, combo.Next(3, 0.1f, Reset, false));
        }
    }
}
