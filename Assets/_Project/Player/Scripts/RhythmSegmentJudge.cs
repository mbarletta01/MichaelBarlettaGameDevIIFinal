using System.Collections.Generic;
using UnityEngine;

namespace GarlicGame.Player
{
    /// <summary>One segment beat's result.</summary>
    public enum SegmentVerdict { Pending, Hit, Miss }

    /// <summary>One segment press's result.</summary>
    public enum SegmentPress { Ignored, Hit, Early, Locked }

    /// <summary>
    /// Judges the puzzle segment: fixed beat times, presses in order. Tested in RhythmSegmentJudgeTests.
    ///   In window: HIT (no PERFECT: puzzles are pass / fail). Early: ignored + lockout. No press by window end: MISS, segment over.
    /// Caller's clock (the skill: real s).
    /// </summary>
    public class RhythmSegmentJudge
    {
        private readonly List<float> beats = new List<float>();
        private readonly List<SegmentVerdict> verdicts = new List<SegmentVerdict>();
        private float windowBefore, windowAfter, lockout;
        private float lockedUntil = float.NegativeInfinity;

        /// <summary>Beat the next press is for (= decided so far).</summary>
        public int Next { get; private set; }

        /// <summary>All decided, or a miss.</summary>
        public bool Finished { get; private set; }

        public bool EndedOnMiss { get; private set; }

        /// <summary>Counted beats = replay hits.</summary>
        public int Landed { get; private set; }

        public IReadOnlyList<float> Beats => beats;
        public IReadOnlyList<SegmentVerdict> Verdicts => verdicts;

        public void Begin(IEnumerable<float> beatTimes, float windowBefore, float windowAfter, float lockout)
        {
            beats.Clear();
            beats.AddRange(beatTimes);
            verdicts.Clear();
            for (int i = 0; i < beats.Count; i++) verdicts.Add(SegmentVerdict.Pending);
            this.windowBefore = Mathf.Max(0f, windowBefore);
            this.windowAfter = Mathf.Max(0f, windowAfter);
            this.lockout = Mathf.Max(0f, lockout);
            lockedUntil = float.NegativeInfinity;
            Next = 0;
            Landed = 0;
            EndedOnMiss = false;
            Finished = beats.Count == 0;
        }

        /// <summary>Next beat's window closed unpressed: MISS, segment over (true + index). Call before Press.</summary>
        public bool Tick(float time, out int missedBeat)
        {
            missedBeat = -1;
            if (Finished || time <= beats[Next] + windowAfter) return false;
            missedBeat = Next;
            verdicts[Next] = SegmentVerdict.Miss;
            EndedOnMiss = true;
            Finished = true;
            return true;
        }

        /// <summary>Press at `time` vs the next beat. `offset` s, negative = early.</summary>
        public SegmentPress Press(float time, out int beat, out float offset)
        {
            beat = Next;
            offset = 0f;
            if (Finished) return SegmentPress.Ignored;

            offset = time - beats[Next];
            if (time < lockedUntil) return SegmentPress.Locked;
            if (offset < -windowBefore)
            {
                lockedUntil = time + lockout;
                return SegmentPress.Early;
            }
            if (offset > windowAfter) return SegmentPress.Ignored; // Tick calls the miss

            verdicts[Next] = SegmentVerdict.Hit;
            Landed++;
            Next++;
            Finished = Next >= beats.Count;
            return SegmentPress.Hit;
        }
    }
}
