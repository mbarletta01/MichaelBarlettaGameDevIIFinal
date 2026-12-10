using GarlicGame.World;
using NUnit.Framework;
using UnityEngine;

namespace GarlicGame.Tests
{
    /// <summary>WindRules: gust cycle phases / strength, and taking the push back off.</summary>
    public class WindRulesTests
    {
        // 2 s calm, 1 s warning, 2 s blow with 0.5 s ramps: cycle 5 s.
        private static readonly GustTiming Cycle = new GustTiming(2f, 1f, 2f, 0.5f, 0.5f, false);

        private static GustPhase At(float time, out float strength) =>
            WindRules.Evaluate(Cycle, time, out strength, out _);

        [Test]
        public void CalmThenWarningThenBlowing()
        {
            Assert.AreEqual(GustPhase.Calm, At(0.5f, out float s1));
            Assert.AreEqual(0f, s1);
            Assert.AreEqual(GustPhase.Warning, At(2.5f, out float s2));
            Assert.AreEqual(0f, s2, "warning only telegraphs");
            Assert.AreEqual(GustPhase.Blowing, At(4f, out float s3));
            Assert.AreEqual(1f, s3, 1e-5f);
        }

        [Test]
        public void GustRampsInAndOut()
        {
            At(3.25f, out float rising);   // 0.25 s into a 0.5 s ramp
            Assert.AreEqual(0.5f, rising, 1e-4f);
            At(4.75f, out float falling);  // 0.25 s before the end
            Assert.AreEqual(0.5f, falling, 1e-4f);
        }

        [Test]
        public void CycleRepeats()
        {
            Assert.AreEqual(At(4f, out _), At(9f, out _));
            Assert.AreEqual(GustPhase.Calm, At(5.1f, out _));
        }

        [Test]
        public void AlwaysOnBlowsFullTime()
        {
            var draft = new GustTiming(2f, 1f, 2f, 0.5f, 0.5f, true);
            Assert.AreEqual(GustPhase.Blowing, WindRules.Evaluate(draft, 0.3f, out float strength, out _));
            Assert.AreEqual(1f, strength);
        }

        [Test]
        public void RampsNeverOutlastTheGust()
        {
            var t = new GustTiming(1f, 0f, 1f, 0.8f, 0.8f, false);
            Assert.LessOrEqual(t.RampIn + t.RampOut, t.Blow + 1e-5f);
        }

        [Test]
        public void RemovesThePushFromAFreeBody()
        {
            Vector2 v = WindRules.RemovePush(new Vector2(3f, -4f), new Vector2(0f, -4f));
            Assert.AreEqual(3f, v.x, 1e-5f);
            Assert.AreEqual(0f, v.y, 1e-5f);
        }

        [Test]
        public void WallStoppedPushStaysStopped()
        {
            // Pushed down into a wall: physics ate the push. Must not bounce back up.
            Vector2 v = WindRules.RemovePush(new Vector2(2f, 0f), new Vector2(0f, -4f));
            Assert.AreEqual(new Vector2(2f, 0f), v);
        }

        [Test]
        public void PartlyStoppedPushOnlyRemovesWhatIsLeft()
        {
            Vector2 v = WindRules.RemovePush(new Vector2(0f, -1f), new Vector2(0f, -4f));
            Assert.AreEqual(0f, v.y, 1e-5f);
        }

        [Test]
        public void NoPushChangesNothing()
        {
            Assert.AreEqual(new Vector2(1f, 2f), WindRules.RemovePush(new Vector2(1f, 2f), Vector2.zero));
        }
    }
}
