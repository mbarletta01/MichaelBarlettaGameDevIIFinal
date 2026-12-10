using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Player
{
    // RicochetSkillView, RHYTHM PREVIEW (wind-up): a looping clock on the real beats. Drives the ghost (.Path).
    // Each target pops its hit number on its beat. Optional: approach ring + beat flash (off by default).
    // Arrow toward the first target. Faint beats skipped.
    // Beats: IRicochetPreview.PredictBeats.
    public partial class RicochetSkillView
    {
        private IRicochetPreview preview;
        private LineRenderer rhythmRing, firstArrow;
        private readonly List<RicochetBeat> solidBeats = new List<RicochetBeat>();
        private bool wasWindingUp;
        private float rhythmClock;  // real s since this wind-up started
        private int beatsFlashed;   // this loop

        private void CreateRhythmVisuals()
        {
            preview = GetComponent<IRicochetPreview>();
            rhythmRing = CreateLine("RicochetRhythmRing", look.ApproachWidth, LineOrder);
            firstArrow = CreateLine("RicochetFirstTargetArrow", look.FirstArrowWidth, LineOrder);
        }

        private void HideRhythmVisuals()
        {
            foreach (LineRenderer line in new[] { rhythmRing, firstArrow })
                if (line != null) line.enabled = false;
        }

        private void DrawRhythmPreview(RicochetSkillConfig config)
        {
            bool windingUp = preview != null && skill.isActiveAndEnabled && preview.IsPreviewing;
            if (windingUp && !wasWindingUp)
            {
                rhythmClock = 0f; // new wind-up: from the first beat
                beatsFlashed = 0;
            }
            wasWindingUp = windingUp;

            solidBeats.Clear();
            IReadOnlyList<RicochetBeat> beats = windingUp ? preview.PredictBeats() : null;
            if (beats != null)
                foreach (RicochetBeat beat in beats)
                    if (!beat.Faint) solidBeats.Add(beat);

            DrawFirstArrow(beats);
            if (!look.ShowRhythmPreview || solidBeats.Count == 0)
            {
                rhythmRing.enabled = false;
                return;
            }

            // Real time: wind-up slow-mo doesn't slow the preview.
            rhythmClock += Time.unscaledDeltaTime;
            float loop = solidBeats[solidBeats.Count - 1].Time + look.RhythmRestTime;
            float time = rhythmClock % loop;

            // Pop each target as its beat passes. Looping resets the count.
            int passed = 0;
            while (passed < solidBeats.Count && solidBeats[passed].Time <= time) passed++;
            if (passed < beatsFlashed) beatsFlashed = 0;
            while (beatsFlashed < passed)
            {
                RicochetBeat flashed = solidBeats[beatsFlashed++];
                PopHitNumber(flashed.Number, flashed.Center, look.HitNumberColor);
                if (!look.ShowPreviewBeatFlash) continue;
                beatPulseCenter = flashed.Center;
                beatPulseRadius = flashed.Radius + look.MarkerPadding;
                beatPulseStart = Time.unscaledTime;
            }

            // Resting between loops, or rings switched off.
            if (passed >= solidBeats.Count || !look.ShowPreviewApproachRing)
            {
                rhythmRing.enabled = false;
                return;
            }

            RicochetBeat next = solidBeats[passed];
            float untilBeat = next.Time - time;
            float left = next.Gap > 0f ? Mathf.Clamp01(untilBeat / next.Gap) : 0f;
            float landing = next.Radius + look.MarkerPadding;
            bool puzzle = skill.PreviewIsPuzzle; // puzzles: own window, no PERFECT
            Color color = !puzzle && untilBeat <= config.PerfectWindow ? look.PerfectColor
                : untilBeat <= (puzzle ? config.PuzzleWindowBefore : config.WindowBefore) ? look.PressNowColor
                : look.ApproachColor;
            rhythmRing.enabled = true;
            DebugShapes.DrawCircle(rhythmRing, next.Center, landing + look.RingStartSize * left,
                new Color(color.r, color.g, color.b, color.a * look.RhythmRingOpacity));
        }

        /// <summary>Short arrow toward the first target.</summary>
        private void DrawFirstArrow(IReadOnlyList<RicochetBeat> beats)
        {
            if (beats == null || beats.Count == 0 || look.FirstArrowLength <= 0f)
            {
                firstArrow.enabled = false;
                return;
            }
            Vector2 feet = skill.FeetCenter;
            Vector2 toTarget = beats[0].Center - feet;
            if (toTarget.sqrMagnitude < 0.0001f)
            {
                firstArrow.enabled = false;
                return;
            }

            Vector2 dir = toTarget.normalized;
            // From just outside the body, never past the target's ring.
            float start = 0.35f * BodyScale.Size(transform);
            float length = Mathf.Min(look.FirstArrowLength, Mathf.Max(0f, toTarget.magnitude - beats[0].Radius - start));
            Vector2 tail = feet + dir * start;
            Vector2 tip = tail + dir * length;
            float head = Mathf.Min(0.25f, length * 0.5f);
            Color color = look.ChargeColor(skill.MinWindUpReached, skill.Charge);

            firstArrow.enabled = length > 0.05f;
            firstArrow.positionCount = 5;
            firstArrow.startColor = color;
            firstArrow.endColor = color;
            firstArrow.SetPosition(0, tail);
            firstArrow.SetPosition(1, tip);
            firstArrow.SetPosition(2, tip + (Vector2)(Quaternion.Euler(0f, 0f, 30f) * -dir) * head);
            firstArrow.SetPosition(3, tip);
            firstArrow.SetPosition(4, tip + (Vector2)(Quaternion.Euler(0f, 0f, -30f) * -dir) * head);
        }
    }
}
