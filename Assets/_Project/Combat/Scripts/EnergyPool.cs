using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>
    /// Energy pool rules, no scene needed (tested in EnergyTests).
    ///   Spending pauses regen, so spamming drains you.
    ///   Gaining doesn't pause regen.
    ///   Clamped 0..Max.
    /// </summary>
    public sealed class EnergyPool
    {
        // Float error: 34.99999 should still afford 35.
        private const float Tolerance = 0.001f;

        public float Current { get; private set; }
        public float Max { get; private set; }

        /// <summary>Seconds until regen resumes.</summary>
        public float RegenPausedFor { get; private set; }

        public EnergyPool(float max, float startFraction = 1f)
        {
            Max = Mathf.Max(0f, max);
            Current = Max * Mathf.Clamp01(startFraction);
        }

        public bool CanAfford(float cost) => cost <= 0f || Current + Tolerance >= cost;

        /// <summary>Spend `cost` if affordable, then pause regen. Cost 0 always succeeds, no pause.</summary>
        public bool TrySpend(float cost, float regenDelay)
        {
            if (!CanAfford(cost)) return false;
            if (cost <= 0f) return true;
            Current = Mathf.Max(0f, Current - cost);
            RegenPausedFor = Mathf.Max(RegenPausedFor, regenDelay);
            return true;
        }

        public void Gain(float amount)
        {
            if (amount > 0f) Current = Mathf.Min(Max, Current + amount);
        }

        public void Refill()
        {
            Current = Max;
            RegenPausedFor = 0f;
        }

        /// <summary>Resize (live tuning). Current clamped to new Max.</summary>
        public void SetMax(float max)
        {
            Max = Mathf.Max(0f, max);
            Current = Mathf.Min(Current, Max);
        }

        /// <summary>Advance time: regen unless paused.</summary>
        public void Tick(float deltaTime, float regenPerSecond)
        {
            if (deltaTime <= 0f) return;
            if (RegenPausedFor > 0f)
            {
                RegenPausedFor -= deltaTime;
                if (RegenPausedFor > 0f) return;
                deltaTime = -RegenPausedFor; // time after the pause still regens
                RegenPausedFor = 0f;
            }
            if (regenPerSecond > 0f) Current = Mathf.Min(Max, Current + regenPerSecond * deltaTime);
        }
    }
}
