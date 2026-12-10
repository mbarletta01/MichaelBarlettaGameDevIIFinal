using GarlicGame.Player;
using NUnit.Framework;

namespace GarlicGame.Tests
{
    /// <summary>FineAimRules: tap steps, hold delay, hold speed ramp.</summary>
    public class FineAimRulesTests
    {
        private static readonly FineAimRules.Settings Nudge = new FineAimRules.Settings
        {
            Step = 1f, RepeatDelay = 0.25f, HoldSpeed = 30f, HoldMaxSpeed = 120f, RampTime = 1f,
        };

        [Test]
        public void TapTurnsOneStep()
        {
            var hold = new FineAimRules.HoldState();
            Assert.AreEqual(-1f, FineAimRules.Turn(ref hold, +1, 0.016f, Nudge), 1e-5f, "right = clockwise");
            Assert.AreEqual(0f, FineAimRules.Turn(ref hold, 0, 0.016f, Nudge));
            Assert.AreEqual(1f, FineAimRules.Turn(ref hold, -1, 0.016f, Nudge), 1e-5f, "left = counter-clockwise");
        }

        [Test]
        public void HoldingWaitsForTheRepeatDelay()
        {
            var hold = new FineAimRules.HoldState();
            FineAimRules.Turn(ref hold, +1, 0.1f, Nudge); // the tap step
            Assert.AreEqual(0f, FineAimRules.Turn(ref hold, +1, 0.1f, Nudge), "0.1 s held");
            Assert.AreEqual(0f, FineAimRules.Turn(ref hold, +1, 0.1f, Nudge), "0.2 s held");
            Assert.Less(FineAimRules.Turn(ref hold, +1, 0.1f, Nudge), 0f, "0.3 s held: past the delay, turning");
        }

        [Test]
        public void OnlyTheTimePastTheDelayTurns()
        {
            var hold = new FineAimRules.HoldState();
            FineAimRules.Turn(ref hold, -1, 0f, Nudge);
            float turned = FineAimRules.Turn(ref hold, -1, 0.35f, Nudge); // 0.1 s past the delay
            Assert.AreEqual(39f * 0.1f, turned, 1e-3f, "speed 0.1 s into the ramp (39 deg/s) x 0.1 s");
        }

        [Test]
        public void SwitchingSidesStepsAtOnce()
        {
            var hold = new FineAimRules.HoldState();
            FineAimRules.Turn(ref hold, +1, 0f, Nudge);
            FineAimRules.Turn(ref hold, +1, 1f, Nudge);
            Assert.AreEqual(1f, FineAimRules.Turn(ref hold, -1, 0.016f, Nudge), 1e-5f);
        }

        [Test]
        public void HoldSpeedRampsThenStops()
        {
            Assert.AreEqual(30f, FineAimRules.SpeedAt(0f, Nudge), 1e-4f);
            Assert.AreEqual(75f, FineAimRules.SpeedAt(0.5f, Nudge), 1e-4f);
            Assert.AreEqual(120f, FineAimRules.SpeedAt(5f, Nudge), 1e-4f);
            var instant = Nudge;
            instant.RampTime = 0f;
            Assert.AreEqual(120f, FineAimRules.SpeedAt(0f, instant), 1e-4f, "no ramp = max at once");
        }
    }
}
