using GarlicGame.Player;
using NUnit.Framework;

namespace GarlicGame.Tests
{
    /// <summary>RhythmSegmentJudge: presses vs fixed beats, in order.</summary>
    public class RhythmSegmentJudgeTests
    {
        // Beats at 1, 2 and 3 seconds; HIT within 0.2 before / 0.25 after; lockout 0.1.
        private static RhythmSegmentJudge Judge()
        {
            var judge = new RhythmSegmentJudge();
            judge.Begin(new[] { 1f, 2f, 3f }, 0.2f, 0.25f, 0.1f);
            return judge;
        }

        [Test]
        public void PressOnTheBeat_IsAHit()
        {
            var judge = Judge();
            Assert.AreEqual(SegmentPress.Hit, judge.Press(1.02f, out int beat, out _));
            Assert.AreEqual(0, beat);
            Assert.AreEqual(SegmentVerdict.Hit, judge.Verdicts[0]);
        }

        [Test]
        public void PressAtTheWindowEdge_IsStillAHit_NoPerfectInPuzzles()
        {
            var judge = Judge();
            Assert.AreEqual(SegmentPress.Hit, judge.Press(0.85f, out _, out float offset));
            Assert.AreEqual(-0.15f, offset, 1e-4f);
            Assert.AreEqual(1, judge.Landed);
        }

        [Test]
        public void PressTooEarly_IsEarly_AndLocksOutTheNextPress()
        {
            var judge = Judge();
            Assert.AreEqual(SegmentPress.Early, judge.Press(0.5f, out _, out _));
            Assert.AreEqual(SegmentPress.Locked, judge.Press(0.55f, out _, out _), "inside the lockout");
            Assert.AreEqual(SegmentPress.Hit, judge.Press(1f, out _, out _), "the beat itself still counts");
        }

        [Test]
        public void NoPressBeforeTheWindowCloses_IsAMiss_AndEndsTheSegment()
        {
            var judge = Judge();
            judge.Press(1f, out _, out _);
            Assert.IsFalse(judge.Tick(2.2f, out _), "still inside beat 2's window");
            Assert.IsTrue(judge.Tick(2.3f, out int missed));
            Assert.AreEqual(1, missed);
            Assert.IsTrue(judge.Finished);
            Assert.IsTrue(judge.EndedOnMiss);
            Assert.AreEqual(1, judge.Landed, "only the first beat replays");
            Assert.AreEqual(SegmentPress.Ignored, judge.Press(3f, out _, out _), "nothing counts after the miss");
        }

        [Test]
        public void EachPressOnlyCountsForTheNextBeat()
        {
            var judge = Judge();
            judge.Press(1f, out _, out _);
            // 1.2 s: early for beat 2, not a second beat-1 hit.
            Assert.AreEqual(SegmentPress.Early, judge.Press(1.2f, out int beat, out _));
            Assert.AreEqual(1, beat);
        }

        [Test]
        public void EveryBeatLanded_Finishes_WithoutAMiss()
        {
            var judge = Judge();
            judge.Press(1f, out _, out _);
            judge.Press(2.1f, out _, out _);
            judge.Press(2.9f, out _, out _);
            Assert.IsTrue(judge.Finished);
            Assert.IsFalse(judge.EndedOnMiss);
            Assert.AreEqual(3, judge.Landed);
        }
    }
}
