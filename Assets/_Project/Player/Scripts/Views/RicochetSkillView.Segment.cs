using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Player
{
    // RicochetSkillView, PUZZLE SEGMENT (frozen beats):
    //   ring per target: dim, then green when landed, red when missed (later ones fade). No PERFECT in puzzles.
    //   approach ring on the next beat, green inside the puzzle window. Flash on each beat (RhythmBeat).
    public partial class RicochetSkillView
    {
        private void DrawSegment(RicochetSkillConfig config)
        {
            if (!skill.IsInRhythmSegment) return; // the route preview / rhythm preview have hidden their lines already

            IReadOnlyList<RicochetBeat> beats = skill.SegmentBeats;
            IReadOnlyList<SegmentVerdict> verdicts = skill.SegmentVerdicts;
            bool missed = false;
            for (int i = 0; i < beats.Count; i++)
            {
                SegmentVerdict verdict = i < verdicts.Count ? verdicts[i] : SegmentVerdict.Pending;
                Color color = verdict == SegmentVerdict.Hit ? look.GoodColor
                    : verdict == SegmentVerdict.Miss ? look.MissColor
                    : missed ? Faded(look.PotentialColor) // after a miss: these beats won't happen
                    : look.PotentialColor;
                if (verdict == SegmentVerdict.Miss) missed = true;

                LineRenderer marker = GetMarker(i);
                marker.enabled = true;
                DebugShapes.DrawCircle(marker, beats[i].Center, beats[i].Radius + look.MarkerPadding, color, 24);
            }
            HideMarkersFrom(beats.Count);

            // Approach ring on the next beat; none once decided.
            int next = skill.NextSegmentBeat;
            if (missed || next >= beats.Count)
            {
                rhythmRing.enabled = false;
                return;
            }
            RicochetBeat beat = beats[next];
            float untilBeat = beat.Time - skill.SegmentClock;
            float left = beat.Gap > 0f ? Mathf.Clamp01(untilBeat / beat.Gap) : 0f;
            Color ring = untilBeat <= config.PuzzleWindowBefore ? look.PressNowColor : look.ApproachColor;
            rhythmRing.enabled = true;
            DebugShapes.DrawCircle(rhythmRing, beat.Center, beat.Radius + look.MarkerPadding + look.RingStartSize * left, ring);
        }

        /// <summary>Segment beat came round: flash its target.</summary>
        private void OnRhythmBeat(int index)
        {
            IReadOnlyList<RicochetBeat> beats = skill.SegmentBeats;
            if (index < 0 || index >= beats.Count) return;
            beatPulseCenter = beats[index].Center;
            beatPulseRadius = beats[index].Radius + look.MarkerPadding;
            beatPulseStart = Time.unscaledTime;
        }

        private static Color Faded(Color c) => new Color(c.r, c.g, c.b, c.a * 0.4f);
    }
}
