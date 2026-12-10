using GarlicGame.Player;
using NUnit.Framework;

namespace GarlicGame.Tests
{
    /// <summary>RicochetRhythmSegment: clock, metronome, presses.</summary>
    public class RicochetRhythmSegmentTests
    {
        // Beats at 0.5, 1.0 and 1.5 s; HIT within 0.2 before / 0.25 after; lockout 0.1.
        private static RicochetRhythmSegment Segment()
        {
            var segment = new RicochetRhythmSegment();
            segment.Begin(new[]
            {
                new RicochetBeat { Number = 1, Time = 0.5f, Gap = 0.5f },
                new RicochetBeat { Number = 2, Time = 1.0f, Gap = 0.5f },
                new RicochetBeat { Number = 3, Time = 1.5f, Gap = 0.5f },
            }, 0.2f, 0.25f, 0.1f);
            return segment;
        }

        [Test]
        public void Beats_ComeRound_OnTheClock()
        {
            var segment = Segment();
            Assert.AreEqual(0, segment.Update(0.4f, false).BeatsCame);
            SegmentFrame frame = segment.Update(0.2f, false); // clock 0.6
            Assert.AreEqual(1, frame.BeatsCame);
            Assert.AreEqual(0, frame.FirstBeatCame);
        }

        [Test]
        public void A_Press_IsJudged_AgainstTheNextBeat()
        {
            var segment = Segment();
            SegmentFrame frame = segment.Update(0.5f, true);
            Assert.AreEqual(SegmentPress.Hit, frame.Press);
            Assert.AreEqual(0, frame.PressBeat);
            Assert.AreEqual(1, segment.Landed);
        }

        [Test]
        public void A_Miss_EndsTheSegment_AndStopsTheMetronome()
        {
            var segment = Segment();
            segment.Update(0.5f, true);                    // beat 1 landed
            SegmentFrame frame = segment.Update(0.8f, false); // clock 1.3: beat 2's window closed with no press
            Assert.AreEqual(1, frame.MissedBeat);
            Assert.IsTrue(frame.Finished);
            Assert.IsTrue(segment.EndedOnMiss);
            Assert.AreEqual(0, segment.Update(1f, false).BeatsCame, "beat 3 never comes round");
        }
    }
}
