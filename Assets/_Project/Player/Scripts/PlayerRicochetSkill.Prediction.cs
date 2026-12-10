using System.Collections.Generic;
using GarlicGame.Combat;
using UnityEngine;

namespace GarlicGame.Player
{
    // PlayerRicochetSkill, PREDICTION: the beats letting go now would make, for the wind-up preview. Read-only.
    // Same gaps as the real chain; places are a guide (enemies move).
    public partial class PlayerRicochetSkill : IRicochetPreview
    {
        private readonly List<RicochetBeat> predictedBeats = new List<RicochetBeat>();
        private int predictedFrame = -1;

        public bool IsPreviewing => IsWindingUp;

        /// <summary>Wind-up slow-mo covers one full preview + Slow Motion After Preview.</summary>
        protected override float SlowMotionLimit
        {
            get
            {
                if (!config.SlowMotionCoversPreview) return base.SlowMotionLimit;
                IReadOnlyList<RicochetBeat> beats = PredictBeats();
                float preview = beats.Count > 0 ? beats[beats.Count - 1].Time : 0f;
                return Mathf.Max(base.SlowMotionLimit, preview + config.SlowMotionAfterPreview);
            }
        }

        public IReadOnlyList<RicochetBeat> PredictBeats()
        {
            if (predictedFrame == Time.frameCount) return predictedBeats; // once per frame
            predictedFrame = Time.frameCount;
            predictedBeats.Clear();
            if (config == null || !IsWindingUp || plannedRoute.Count == 0) return predictedBeats;

            bool puzzle = IsPuzzleChain(plannedRoute[0]);
            // Puzzles: hits beyond this wind-up drawn faint. Fights: all solid.
            int solid = puzzle ? Mathf.Min(config.PuzzleHitsFor(Charge), plannedRoute.Count) : plannedRoute.Count;
            float time = 0f;
            for (int i = 0; i < plannedRoute.Count; i++)
            {
                Hurtbox h = plannedRoute[i];
                if (h == null || h.Collider == null) break; // destroyed since planned
                float gap = i > 0 ? GapFor(puzzle, i)
                    : puzzle ? config.RhythmLeadIn
                    : config.FirstHitOnArrival ? FirstHitDelay(h, FeetCenter) : GapFor(false, 0);
                time += gap;
                predictedBeats.Add(new RicochetBeat
                {
                    Number = i + 1,
                    Center = TargetCenter(h),
                    Radius = ExtentOf(h.Collider),
                    Time = time,
                    Gap = gap,
                    Faint = i >= solid,
                });
            }
            return predictedBeats;
        }
    }
}
