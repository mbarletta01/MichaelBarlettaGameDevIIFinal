using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;

namespace GarlicGame.Player
{
    // PlayerRicochetSkill, VIEW DATA: read-only values for views. Events: Bounced, Judged, TimedPressCounted, RhythmBeat.
    public partial class PlayerRicochetSkill
    {
        public RicochetSkillConfig Config => config;

        /// <summary>Flying between targets.</summary>
        public bool IsTripping => Tripping;

        /// <summary>Hit cap this chain.</summary>
        public int HitsTotal => hitsTotal;
        /// <summary>Hits landed so far this chain.</summary>
        public int HitsDone => hitsDone;

        /// <summary>Preview route. May hold destroyed targets for a frame.</summary>
        public IReadOnlyList<Hurtbox> PlannedRoute => plannedRoute;

        /// <summary>Preview hits drawn solid. Puzzles: this wind-up's hits. Fights: all.</summary>
        public int SolidPreviewHits => PreviewIsPuzzle ? config.PuzzleHitsFor(Charge) : plannedRoute.Count;

        /// <summary>Planned route starts on a switch: a puzzle chain.</summary>
        public bool PreviewIsPuzzle => plannedRoute.Count > 0 && IsPuzzleChain(plannedRoute[0]);

        public Hurtbox NextTarget => target;
        public Hurtbox LastHit => lastHit;

        /// <summary>The hit just announced by Bounced was the last.</summary>
        public bool LastHitWasFinal => lastHitWasFinal;

        // The beat, game time.
        public float BeatStartTime => beatStartTime;
        public float NextHitTime => nextHitTime;
        public float LastImpactTime => lastImpactTime;

        /// <summary>Hit landed, late press still possible.</summary>
        public bool AwaitingLatePress => awaitingLatePress;

        /// <summary>Presses ignored until this game time.</summary>
        public float PressesLockedUntil => pressLockedUntil;

        /// <summary>This beat's press already counted.</summary>
        public bool PressCounted => timing.Pressed;

        /// <summary>This beat lost to an early press.</summary>
        public bool PressRuined => timing.Failed;

        // Current press windows (s). Late press pending: the landed hit's. Puzzles: their own, no PERFECT.
        public float WindowBeforeNow => puzzleChain ? config.PuzzleWindowBefore : UpcomingWindowBefore;
        public float WindowAfterNow => puzzleChain ? config.PuzzleWindowAfter
            : awaitingLatePress ? LandedWindowAfter : UpcomingWindowAfter;
        public float PerfectWindowNow => puzzleChain ? 0f : PerfectWindowFor(awaitingLatePress);

        /// <summary>A fight chain is running.</summary>
        public bool IsFighting => IsActive && Fighting;

        // Puzzle chains (.Replay.cs).
        public bool IsInRhythmSegment => IsActive && motion == Motion.Rhythm;
        public float SegmentClock => rhythm.Clock; // real s
        public IReadOnlyList<RicochetBeat> SegmentBeats => rhythm.Beats;
        public IReadOnlyList<SegmentVerdict> SegmentVerdicts => rhythm.Verdicts;
        public int NextSegmentBeat => rhythm.Next;

        /// <summary>Puzzle replay running (plays itself, quick dashes).</summary>
        public bool IsReplaying => IsActive && replaying;
    }
}
