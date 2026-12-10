using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Player
{
    // PlayerRicochetSkill, FLOW: fight-chain pacing.
    //   Beat: steady for Steady Hits, then faster to Fastest Beat. Window: full, then narrower to Tightest Window.
    //   Energy: each bounce costs Energy Per Hit; can't pay = last hit.
    //   Knockback: hit speed × Knockback Transfer, then enemy weight.
    public partial class PlayerRicochetSkill
    {
        private float beatWindowScale = 1f;   // window of the coming beat, share of full
        private float landedWindowScale = 1f; // window of the hit just landed (late presses)

        private bool Fighting => !puzzleChain;

        private float Gap(int index) => GapFor(puzzleChain, index);

        /// <summary>Beat before hit `index + 1`. Puzzles: segment rhythm.</summary>
        private float GapFor(bool puzzle, int index) => puzzle
            ? RicochetRules.RhythmGap(index, config.PuzzleBeat, config.PuzzleSpeedUp, config.PuzzleFastestBeat)
            : RicochetFlowRules.Gap(index, config.SteadyHits, config.SteadyBeat, config.SpeedUpPerHit, config.FastestBeat);

        private float WindowScaleFor(int index) => Fighting
            ? RicochetFlowRules.WindowScale(index, config.SteadyHits, config.WindowShrinkPerHit,
                config.Window, config.TightestWindow)
            : 1f;

        // Upcoming = beat we're flying to. Landed = hit that just happened.
        // Split by Early Share; PERFECT stays centred on the beat.
        private float UpcomingWindowBefore => config.WindowBefore * beatWindowScale;
        private float UpcomingWindowAfter => config.WindowAfter * beatWindowScale;
        private float LandedWindowAfter => config.WindowAfter * landedWindowScale;
        private float PerfectWindowFor(bool landed) => config.PerfectWindow * (landed ? landedWindowScale : beatWindowScale);

        /// <summary>Knockback from the arrival speed, at least Min Knockback. Last hit: at least Final Knockback. Pinned enemies still slide.</summary>
        private float Knockback(bool final)
        {
            float hitSpeed = trip.ArrivalVelocity.magnitude;
            float speed = RicochetFlowRules.KnockbackFor(hitSpeed, config.KnockbackTransfer, config.MaxKnockback, config.MinKnockback);
            bool floored = hitSpeed * config.KnockbackTransfer < speed - 0.01f;
            GameLog.Write(LogCategory.Skills, $"Ricochet knockback: {hitSpeed:0.0} tiles/s x {config.KnockbackTransfer:0.##} " +
                $"= {speed:0.0}" + (floored ? " (raised to Min Knockback)" : "") + " (before enemy weight)", this);
            return final ? Mathf.Max(speed, config.FinalKnockback) : speed;
        }

        /// <summary>Energy for another bounce? Puzzles / Energy Per Hit 0: always.</summary>
        private bool CanAffordNextHop()
        {
            if (!Fighting || config.EnergyPerHit <= 0f || CanAfford(config.EnergyPerHit)) return true;
            GameLog.Write(LogCategory.Skills, $"Ricochet out of energy after {hitsDone + 1} hits " +
                $"(bounce costs {config.EnergyPerHit:0.#}): last hit", this);
            return false;
        }

        /// <summary>Pay for the bounce starting now. Also keeps regen paused mid-chain.</summary>
        private void PayForNextHop()
        {
            if (Fighting && config.EnergyPerHit > 0f) TrySpend(config.EnergyPerHit);
        }

        private void AppendFlowDebug(System.Text.StringBuilder into)
        {
            if (!Fighting) return;
            into.Append("beat ").Append(Gap(hitsDone).ToString("0.00")).Append("s   window ")
                .Append(((UpcomingWindowBefore + UpcomingWindowAfter) * 1000f).ToString("0")).Append("ms (")
                .Append((beatWindowScale * 100f).ToString("0")).Append("%, ")
                .Append((UpcomingWindowBefore * 1000f).ToString("0")).Append(" before / ")
                .Append((UpcomingWindowAfter * 1000f).ToString("0")).Append(" after)   early retries ")
                .Append(Mathf.Max(0, config.EarlyRetries - timing.EarlyPresses)).Append('/').Append(config.EarlyRetries)
                .Append("   hits at ")
                .Append(trip.ArrivalVelocity.magnitude.ToString("0.0")).Append(" tiles/s")
                .AppendLine(hitsDone < config.SteadyHits ? $"   steady {hitsDone}/{config.SteadyHits}" : "   speeding up");
        }
    }
}
