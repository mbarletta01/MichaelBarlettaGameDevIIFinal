using GarlicGame.Player;
using NUnit.Framework;
using UnityEngine;

namespace GarlicGame.Tests
{
    /// <summary>PinballRules / FlipperTiming: bend, speed, flip timing.</summary>
    public class PinballRulesTests
    {
        private static void AssertDirection(Vector2 expected, Vector2 actual, string message = null)
        {
            Assert.AreEqual(expected.x, actual.x, 1e-3f, message);
            Assert.AreEqual(expected.y, actual.y, 1e-3f, message);
        }

        private static Vector2 Degrees(float angle) =>
            new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));

        // ---------- Bending a flipped bounce ----------

        [Test]
        public void Bend_NotAiming_StaysAPlainReflection()
        {
            AssertDirection(Vector2.up, PinballRules.BendToward(Vector2.up, Vector2.zero, 30f, Vector2.up));
        }

        [Test]
        public void Bend_AimWithinTheLimit_GoesStraightToTheAim()
        {
            // Floor bounce straight up; aiming 20° right.
            AssertDirection(Degrees(70f), PinballRules.BendToward(Vector2.up, Degrees(70f), 30f, Vector2.up));
        }

        [Test]
        public void Bend_AimBeyondTheLimit_BendsByTheLimitOnly()
        {
            AssertDirection(Degrees(60f), PinballRules.BendToward(Vector2.up, Degrees(0f), 30f, Vector2.up));
        }

        [Test]
        public void Bend_ThatWouldGoBackIntoTheSurface_IsRefused()
        {
            // Leaving at 10°; aiming into the floor would skim.
            Vector2 reflected = Degrees(10f);
            AssertDirection(reflected, PinballRules.BendToward(reflected, Degrees(-60f), 30f, Vector2.up));
        }

        [Test]
        public void Bend_KeepsTheSpeed()
        {
            Vector2 bent = PinballRules.BendToward(Vector2.up * 5f, Degrees(70f), 30f, Vector2.up);
            Assert.AreEqual(5f, bent.magnitude, 1e-3f);
        }

        // ---------- Speed after a bounce ----------

        [Test]
        public void Speed_NormalBounce_KeepsItsShare()
        {
            Assert.AreEqual(17f, PinballRules.SpeedAfterBounce(20f, false, 0.85f, 1.1f, 32f), 1e-3f);
        }

        [Test]
        public void Speed_Flipped_IsBoostedButCapped()
        {
            Assert.AreEqual(22f, PinballRules.SpeedAfterBounce(20f, true, 0.85f, 1.1f, 32f), 1e-3f);
            Assert.AreEqual(32f, PinballRules.SpeedAfterBounce(31f, true, 0.85f, 1.1f, 32f), 1e-3f, "capped at Max Speed");
        }

        // ---------- Flipper timing ----------

        private const float Before = 0.1f, After = 0.12f;

        private static FlipperTiming Started()
        {
            var flipper = new FlipperTiming();
            flipper.Begin(0f);
            return flipper;
        }

        [Test]
        public void PressJustBeforeABounce_FlipsIt()
        {
            FlipperTiming flipper = Started();
            Assert.AreEqual(FlipPress.Queued, flipper.Press(1f, 0.05f, Before, After, true));
            Assert.AreEqual(FlipBounce.Flipped, flipper.Bounce(1.05f));
        }

        [Test]
        public void PressJustAfterABounce_FlipsItLate_Once()
        {
            FlipperTiming flipper = Started();
            Assert.AreEqual(FlipBounce.NotFlipped, flipper.Bounce(1f));
            Assert.AreEqual(FlipPress.LateFlip, flipper.Press(1.05f, 10f, Before, After, true));
            Assert.AreEqual(FlipPress.None, flipper.Press(1.08f, 10f, Before, After, true), "second tap: ignored, not early");
        }

        [Test]
        public void LateWindow_Closes()
        {
            FlipperTiming flipper = Started();
            flipper.Bounce(1f);
            // 0.3 s later, nothing near: early for the next bounce, not a late flip.
            Assert.AreEqual(FlipPress.Early, flipper.Press(1.3f, 10f, Before, After, true));
            Assert.AreEqual(FlipBounce.Early, flipper.Bounce(2f));
        }

        [Test]
        public void EarlyPress_RuinsOnlyTheNextBounce()
        {
            FlipperTiming flipper = Started();
            Assert.AreEqual(FlipPress.Early, flipper.Press(1f, 0.5f, Before, After, true));
            Assert.IsTrue(flipper.Ruined);
            Assert.AreEqual(FlipBounce.Early, flipper.Bounce(1.5f));
            Assert.AreEqual(FlipPress.None, flipper.Press(1.55f, 10f, Before, After, true), "no late flip after a ruined bounce");

            Assert.AreEqual(FlipPress.Queued, flipper.Press(2f, 0.05f, Before, After, true), "the bounce after is fine");
            Assert.AreEqual(FlipBounce.Flipped, flipper.Bounce(2.05f));
        }

        [Test]
        public void EarlyPress_IsHarmlessWhenEarlyPressFailsIsOff()
        {
            FlipperTiming flipper = Started();
            Assert.AreEqual(FlipPress.None, flipper.Press(1f, 0.5f, Before, After, false));
            Assert.AreEqual(FlipPress.Queued, flipper.Press(1.45f, 0.05f, Before, After, false));
        }

        [Test]
        public void PressRightAfterLaunch_IsNotEarly()
        {
            FlipperTiming flipper = Started();
            Assert.AreEqual(FlipPress.None, flipper.Press(0.05f, 10f, Before, After, true));
            Assert.IsFalse(flipper.Ruined);
        }
    }
}
