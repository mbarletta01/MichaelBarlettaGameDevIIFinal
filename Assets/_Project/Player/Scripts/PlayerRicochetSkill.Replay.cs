using System;
using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Player
{
    // PlayerRicochetSkill, PUZZLE CHAINS:
    //   release -> SEGMENT (time nearly frozen, press on each switch's beat; first miss ends it)
    //           -> REPLAY (real time, dashes switch to switch, hits on arrival, only as far as you got)
    //           -> exit, or stumble after a miss (no self-damage).
    // Beats, clock and judging: RicochetRhythmSegment (tested).
    public partial class PlayerRicochetSkill
    {
        /// <summary>A segment beat came round (index), pressed or not.</summary>
        public event Action<int> RhythmBeat;

        private readonly RicochetRhythmSegment rhythm = new RicochetRhythmSegment();
        private readonly List<RicochetBeat> segmentPlan = new List<RicochetBeat>(); // scratch
        private bool replaying;          // presses do nothing
        private bool replayEndsInMiss;   // stumble after the landed hits

        // ---------- Segment ----------

        private void StartRhythmSegment()
        {
            motion = Motion.Rhythm;
            motionTime = 0f;
            replaying = false;
            replayEndsInMiss = false;
            body.linearVelocity = Vector2.zero;
            SetInvulnerable(true);
            HitStop.HoldSlowMotion(this, config.RhythmTimeScale);

            // Lead-in, then the puzzle rhythm.
            segmentPlan.Clear();
            float time = 0f;
            for (int i = 0; i < plannedRoute.Count; i++)
            {
                Hurtbox h = plannedRoute[i];
                if (h == null || h.Collider == null) break;
                float gap = i == 0 ? config.RhythmLeadIn : Gap(i);
                time += gap;
                segmentPlan.Add(new RicochetBeat
                {
                    Number = i + 1, Center = TargetCenter(h), Radius = ExtentOf(h.Collider), Time = time, Gap = gap,
                });
            }
            rhythm.Begin(segmentPlan, config.PuzzleWindowBefore, config.PuzzleWindowAfter, config.PuzzleEarlyPressLockout);
            GameLog.Write(LogCategory.Skills, $"Ricochet segment: {segmentPlan.Count} beats over {time:0.00}s, " +
                $"time x{config.RhythmTimeScale:0.##}", this);
        }

        /// <summary>Every unpaused frame of the segment (real time): feedback.</summary>
        private void UpdateRhythmSegment(bool pressed)
        {
            if (AutoPerfect) // cheat or buff: press on the frame the beat arrives (≤ 1 frame late)
                pressed = rhythm.Next < rhythm.Beats.Count &&
                          rhythm.Clock + Time.unscaledDeltaTime >= rhythm.Beats[rhythm.Next].Time;
            SegmentFrame frame = rhythm.Update(Time.unscaledDeltaTime, pressed);

            for (int i = 0; i < frame.BeatsCame; i++) SafeEvent.Raise(RhythmBeat, frame.FirstBeatCame + i, this);

            if (frame.MissedBeat >= 0)
            {
                Record(config.PuzzleWindowAfter, Verdict.Miss);
                ShowResult("MISS", ResultKind.Miss);
                GameLog.Write(LogCategory.Timing, $"Ricochet segment: missed beat {frame.MissedBeat + 1}", this);
            }
            switch (frame.Press)
            {
                case SegmentPress.Hit: // no PERFECT in puzzles
                    Record(frame.PressOffset, Verdict.Good);
                    ShowResult("HIT", ResultKind.Good);
                    AnnounceTimedPress(ResultKind.Good, rhythm.Beats[frame.PressBeat].Center);
                    break;
                case SegmentPress.Early:
                    Record(frame.PressOffset, Verdict.Early);
                    ShowResult($"EARLY  {frame.PressOffset * 1000f:0}ms", ResultKind.Early);
                    break;
                case SegmentPress.Locked:
                    Record(frame.PressOffset, Verdict.Locked);
                    break;
            }

            if (frame.Finished) StartReplay();
        }

        // ---------- Replay ----------

        private void StartReplay()
        {
            HitStop.ReleaseSlowMotion(this);
            int landed = rhythm.Landed;
            replayEndsInMiss = rhythm.EndedOnMiss;
            GameLog.Write(LogCategory.Skills, $"Ricochet segment done: landed {landed}/{rhythm.Beats.Count}" +
                (replayEndsInMiss ? $", missed beat {landed + 1}" : "") + $", replaying at {config.QuickReplaySpeed:0} tiles/s", this);

            if (landed == 0)
            {
                StumbleOff(null);
                return;
            }
            replaying = true;
            hitsTotal = landed;
            if (plannedRoute.Count > landed) plannedRoute.RemoveRange(landed, plannedRoute.Count - landed);
            SetInvulnerable(config.InvulnerableDuringChain);
            BeginChain();
        }

        /// <summary>Dash time to `to`, at least Quick Replay Min Gap.</summary>
        private float QuickGap(Hurtbox to)
        {
            if (to == null) return config.QuickReplayMinGap;
            float distance = Vector2.Distance(FeetCenter, ContactPointOn(to, FeetCenter));
            return Mathf.Max(distance / config.QuickReplaySpeed, config.QuickReplayMinGap);
        }

        /// <summary>Straight at the target, touching it on the scheduled hit.</summary>
        private void QuickReplayStep(float now, float dt)
        {
            Vector2 to = ContactPointOn(target, FeetCenter) - FeetCenter;
            Vector2 velocity = to / Mathf.Max(nextHitTime - now, dt);
            body.linearVelocity = velocity;
            if (velocity.sqrMagnitude > 0.01f)
            {
                travelDirection = velocity.normalized;
                movement.SetFacing(travelDirection);
            }
        }

        /// <summary>After a missed / empty segment: knocked off, open, no self-damage.</summary>
        private void StumbleOff(Hurtbox from)
        {
            SetInvulnerable(false);
            target = null;
            if (config.StumbleTime <= 0f)
            {
                body.linearVelocity = AwayFrom(from) * config.ExitSpeed;
                EndSkill();
                return;
            }
            motion = Motion.Stumble;
            motionTime = 0f;
            body.linearVelocity = AwayFrom(from) * config.StumbleSpeed;
        }
    }
}
