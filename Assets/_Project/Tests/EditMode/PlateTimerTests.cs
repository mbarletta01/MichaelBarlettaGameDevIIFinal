using GarlicGame.World;
using NUnit.Framework;

namespace GarlicGame.Tests
{
    /// <summary>PlateTimer: on at once, off after the release delay.</summary>
    public class PlateTimerTests
    {
        [Test]
        public void OnAsSoonAsPressed()
        {
            var timer = new PlateTimer();
            Assert.IsTrue(timer.Update(true, 0f, 0.2f), "changed");
            Assert.IsTrue(timer.IsOn);
        }

        [Test]
        public void StaysOnThroughTheReleaseDelay()
        {
            var timer = new PlateTimer();
            timer.Update(true, 0f, 0.2f);
            Assert.IsFalse(timer.Update(false, 0.1f, 0.2f), "still inside the delay");
            Assert.IsTrue(timer.IsOn);
            Assert.IsTrue(timer.Update(false, 0.25f, 0.2f), "delay over");
            Assert.IsFalse(timer.IsOn);
        }

        [Test]
        public void PressingAgainRestartsTheDelay()
        {
            var timer = new PlateTimer();
            timer.Update(true, 0f, 0.2f);
            timer.Update(true, 0.15f, 0.2f);
            timer.Update(false, 0.3f, 0.2f);
            Assert.IsTrue(timer.IsOn, "0.15 s after the last press");
        }

        [Test]
        public void NoDelayReleasesAtOnce()
        {
            var timer = new PlateTimer();
            timer.Update(true, 0f, 0f);
            timer.Update(false, 0.01f, 0f);
            Assert.IsFalse(timer.IsOn);
        }
    }
}
