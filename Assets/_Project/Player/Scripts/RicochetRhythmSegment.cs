using System.Collections.Generic;

namespace GarlicGame.Player
{
    /// <summary>One frame of the puzzle segment (RicochetRhythmSegment.Update).</summary>
    public struct SegmentFrame
    {
        public int FirstBeatCame; // beats that came round this frame: FirstBeatCame .. +BeatsCame-1
        public int BeatsCame;

        public SegmentPress Press; // Ignored = no press
        public int PressBeat;
        public float PressOffset;  // s

        public int MissedBeat;     // -1 = none. Ends the segment.
        public bool Finished;      // all decided, or a miss: replay time
    }

    /// <summary>
    /// Puzzle segment logic: beats, real-time clock, metronome, judging (RhythmSegmentJudge). No scene, no sounds.
    /// Skill feeds real seconds + presses (paused frames aren't fed). Tested in RicochetRhythmSegmentTests.
    /// </summary>
    public class RicochetRhythmSegment
    {
        private readonly RhythmSegmentJudge judge = new RhythmSegmentJudge();
        private readonly List<RicochetBeat> beats = new List<RicochetBeat>();
        private readonly List<float> times = new List<float>();
        private int beatsCame; // metronome count

        /// <summary>Real s since start (fed frames only).</summary>
        public float Clock { get; private set; }

        public IReadOnlyList<RicochetBeat> Beats => beats;
        public IReadOnlyList<SegmentVerdict> Verdicts => judge.Verdicts;

        /// <summary>Beat the next press is for.</summary>
        public int Next => judge.Next;

        /// <summary>Counted beats = hits the replay plays.</summary>
        public int Landed => judge.Landed;

        public bool EndedOnMiss => judge.EndedOnMiss;
        public bool Finished => judge.Finished;

        /// <summary>Start on these beats (Time = s from now).</summary>
        public void Begin(IEnumerable<RicochetBeat> beatList, float windowBefore, float windowAfter, float lockout)
        {
            beats.Clear();
            beats.AddRange(beatList);
            times.Clear();
            foreach (RicochetBeat beat in beats) times.Add(beat.Time);
            judge.Begin(times, windowBefore, windowAfter, lockout);
            Clock = 0f;
            beatsCame = 0;
        }

        /// <summary>Advance by `realDt`, judge this frame's press.</summary>
        public SegmentFrame Update(float realDt, bool pressed)
        {
            Clock += realDt;
            var frame = new SegmentFrame { FirstBeatCame = beatsCame, MissedBeat = -1, PressBeat = -1 };

            // Metronome: every beat that came round, until a miss.
            while (!judge.EndedOnMiss && beatsCame < beats.Count && beats[beatsCame].Time <= Clock)
            {
                beatsCame++;
                frame.BeatsCame++;
            }

            if (judge.Tick(Clock, out int missed)) frame.MissedBeat = missed;
            else if (pressed) frame.Press = judge.Press(Clock, out frame.PressBeat, out frame.PressOffset);

            frame.Finished = judge.Finished;
            return frame;
        }
    }
}
