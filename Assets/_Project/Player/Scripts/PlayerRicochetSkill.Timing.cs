using System;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Player
{
    // PlayerRicochetSkill, TIMING: judging presses (PERFECT / GOOD / EARLY / MISS / TOO LATE). Views show them.
    public partial class PlayerRicochetSkill
    {
        [Header("Timing Feedback")]
        [Tooltip("After a late miss, a press within this (s) shows TOO LATE.")]
        [SerializeField, Min(0f)] private float lateReportTime = 0.4f;

        // Offsets: seconds from the beat. Negative = early.
        public enum Verdict { Perfect, Good, Early, Locked, Miss, Late }

        private BuffReceiver buffs; // optional: auto-perfect buff

        /// <summary>Every timed press counts as PERFECT: debug cheat (F3, debug builds) or a buff (any build).</summary>
        public bool AutoPerfect => DebugTools.AutoPerfect || (buffs != null && buffs.RicochetAutoPerfect);

        /// <summary>During a chain the freezes are part of the beat: kill feedback leaves time alone (IKeepsOwnBeat).</summary>
        public bool KeepsOwnBeat => IsActive;

        /// <summary>Fight-chain hit freeze, grown by the hits before it (RicochetEscalation).</summary>
        private float EscalatedHitFreeze() =>
            config.HitFreeze * RicochetEscalation.Multiplier(hitsDone, config.FreezeEscalationPerHit, config.FreezeEscalationMax);

        /// <summary>Fight chain ended on a miss: a short freeze, then views shake and sound (ChainMissed).</summary>
        private void ClosingBeat()
        {
            Freeze(config.MissFreeze, "chain missed");
            GameLog.Write(LogCategory.Skills, $"Ricochet chain broken after {hitsDone} hits: closing beat", this);
            SafeEvent.Raise(ChainMissed, this);
        }

        /// <summary>Ricochet freeze-frame, logged (Feel).</summary>
        private void Freeze(float seconds, string why)
        {
            if (seconds <= 0f) return;
            HitStop.Request(seconds);
            GameLog.Write(LogCategory.Feel, $"Ricochet freeze ({why}): {seconds:0.###}s", this);
        }

        /// <summary>Every judgement. For views.</summary>
        public event Action<Verdict> Judged;

        /// <summary>Latest judgement's offset (s, negative = early). Set before Judged.</summary>
        public float LastJudgedOffset { get; private set; }

        private bool perfectBonusReady; // next hit powered up
        private Verdict pendingVerdict; // judged before the hit; burst at the hit
        private bool missWasLate;       // so a press right after shows TOO LATE
        private bool lateReported;

        // ---------- Timed press ----------

        /// <summary>
        /// Every press judged and shown. A press during a hit freeze counts as 0 offset.
        ///   PERFECT / GOOD counted · EARLY: press again (Early Retries), then ignored + lockout · (locked) ignored ·
        ///   MISS no press in time.
        /// </summary>
        protected override void UpdateActive(bool pressed)
        {
            if (motion == Motion.Rhythm)
            {
                UpdateRhythmSegment(pressed); // .Replay.cs
                return;
            }
            UpdateChainSlowMotion(); // .Trip.cs
            if (replaying || !pressed || !config.RequireTimedPress) return;
            if (AutoPerfect) return; // cheat or buff presses for you (Impact)
            float now = Time.time;

            if (motion == Motion.Stumble)
            {
                // Pressed just after a late miss: show how late.
                float late = now - lastImpactTime;
                if (missWasLate && !lateReported && late <= LandedWindowAfter + lateReportTime)
                {
                    lateReported = true;
                    Record(late, Verdict.Late);
                    ShowResult($"TOO LATE  +{late * 1000f:0}ms", ResultKind.Miss);
                }
                return;
            }
            if (motion != Motion.Trip) return;

            if (now < pressLockedUntil)
            {
                Record(now - nextHitTime, Verdict.Locked); // shown on the meter
                return;
            }

            if (awaitingLatePress)
            {
                float since = now - lastImpactTime;
                if (timing.PressAfterImpact(since, LandedWindowAfter) != PressResult.Good) return;
                awaitingLatePress = false;
                timing.Reset();
                Verdict verdict = VerdictFor(since, landed: true);
                Record(since, verdict);
                Confirm(verdict, IsTargetable(lastHit) ? TargetCenter(lastHit) : FeetCenter, alreadyAnnounced: false);
                return;
            }

            float offset = now - nextHitTime;
            switch (timing.PressBeforeImpact(-offset, now - lastImpactTime,
                        UpcomingWindowBefore, LandedWindowAfter, config.EarlyPressFails, config.EarlyRetries))
            {
                case PressResult.Good:
                    pendingVerdict = VerdictFor(offset, landed: false);
                    Record(offset, pendingVerdict);
                    Announce(pendingVerdict, offset); // burst plays at the hit
                    break;
                case PressResult.EarlyRetry: // shown + sound, but the beat stays open
                    Record(offset, Verdict.Early, $"retry {timing.EarlyPresses}/{config.EarlyRetries} used, press again");
                    ShowResult($"EARLY  {offset * 1000f:0}ms", ResultKind.Early);
                    break;
                case PressResult.TooEarly:
                    Record(offset, Verdict.Early, config.EarlyRetries > 0 ? "no retries left, locked out" : "locked out");
                    ShowResult($"EARLY  {offset * 1000f:0}ms", ResultKind.Early);
                    pressLockedUntil = now + config.EarlyPressLockout;
                    break;
                case PressResult.Early: // Early Press Fails: miss at the hit
                    Record(offset, Verdict.Early, "bounce lost");
                    ShowResult($"EARLY  {offset * 1000f:0}ms", ResultKind.Early);
                    break;
            }
        }

        /// <summary>`landed` = late press for the hit just landed.</summary>
        private Verdict VerdictFor(float offset, bool landed) =>
            Mathf.Abs(offset) <= PerfectWindowFor(landed) ? Verdict.Perfect : Verdict.Good;

        /// <summary>PERFECT / GOOD text with the offset.</summary>
        private void Announce(Verdict verdict, float offset)
        {
            bool perfect = verdict == Verdict.Perfect;
            string ms = Mathf.Abs(offset) < 0.0005f ? "" : $"  {(offset > 0f ? "+" : "")}{offset * 1000f:0}ms";
            ShowResult((perfect ? "PERFECT" : "GOOD") + ms, perfect ? ResultKind.Perfect : ResultKind.Good);
        }

        /// <summary>Counted press: views burst at `at`. PERFECT: next hit powered up, optional extra freeze.</summary>
        private void Confirm(Verdict verdict, Vector2 at, bool alreadyAnnounced)
        {
            bool perfect = verdict == Verdict.Perfect;
            if (!alreadyAnnounced) Announce(verdict, Time.time - lastImpactTime);
            AnnounceTimedPress(perfect ? ResultKind.Perfect : ResultKind.Good, at);
            perfectBonusReady = perfect && config.PerfectDamageBonus > 0f;
            if (perfect && config.PerfectFreeze > 0f) Freeze(EscalatedHitFreeze() + config.PerfectFreeze, "perfect");
            if (perfect && Fighting && energy != null ){energy.Gain(config.EnergyOnPerfect); }
        }

        /// <summary>Log line (game ms from the beat) + Judged. `note`: retry / lockout, optional.</summary>
        private void Record(float offset, Verdict verdict, string note = null)
        {
            GameLog.Write(LogCategory.Timing, $"Ricochet press: {verdict.ToString().ToUpperInvariant()} {OffsetText(offset)}" +
                (note != null ? $", {note}" : "") + $" (window {WindowText()})", this);
            LastJudgedOffset = offset;
            SafeEvent.Raise(Judged, verdict, this);
        }

        /// <summary>"opens 120ms before, closes 80ms after". Game ms.</summary>
        private string WindowText() =>
            $"opens {WindowBeforeNow * 1000f:0}ms before, closes {WindowAfterNow * 1000f:0}ms after";

        /// <summary>"on the beat", "42ms early", "17ms late".</summary>
        public static string OffsetText(float offset) =>
            Mathf.Abs(offset) < 0.0005f ? "on the beat" : $"{Mathf.Abs(offset) * 1000f:0}ms {(offset < 0f ? "early" : "late")}";
    }
}
