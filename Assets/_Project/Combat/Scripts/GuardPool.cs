using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>Why a guard broke. None = still standing.</summary>
    public enum GuardBreak { None, Flag, WornDown }

    /// <summary>
    /// An enemy's guard number, no scene. Tested in GuardPoolTests. Used by GuardMeter.
    ///   Blocked hit: guard -= its Guard Damage; regrows after Regen Delay without a block.
    ///   0 left, or a BreaksGuard hit: broken for Break Stagger, then refills to full.
    ///   Max 0 = no meter: blocks never wear it down, only BreaksGuard breaks (the old rule).
    /// </summary>
    public sealed class GuardPool
    {
        public float Max { get; private set; }
        public float Current { get; private set; }
        public float RegenPerSecond { get; private set; }
        public float RegenDelay { get; private set; }
        public float BreakStagger { get; private set; }

        /// <summary>Broken: down until StaggerLeft runs out, then full again.</summary>
        public bool Broken { get; private set; }
        public float StaggerLeft { get; private set; }

        /// <summary>Seconds since the last blocked hit.</summary>
        public float SinceBlock { get; private set; } = float.PositiveInfinity;

        /// <summary>Has a guard number (Max above 0).</summary>
        public bool HasMeter => Max > 0f;

        /// <summary>Seconds until regen starts. 0 = regrowing (or full).</summary>
        public float RegenIn => Mathf.Max(0f, RegenDelay - SinceBlock);

        /// <summary>New numbers; guard full, not broken.</summary>
        public void Configure(float max, float regenPerSecond, float regenDelay, float breakStagger)
        {
            Max = Mathf.Max(0f, max);
            RegenPerSecond = Mathf.Max(0f, regenPerSecond);
            RegenDelay = Mathf.Max(0f, regenDelay);
            BreakStagger = Mathf.Max(0f, breakStagger);
            Current = Max;
            Broken = false;
            StaggerLeft = 0f;
            SinceBlock = float.PositiveInfinity;
        }

        /// <summary>A hit was blocked. Returns how the guard broke, or None. Ignored while broken.</summary>
        public GuardBreak Block(float guardDamage, bool breaksGuard)
        {
            if (Broken) return GuardBreak.None;
            SinceBlock = 0f;
            if (breaksGuard) return Break(GuardBreak.Flag);
            if (!HasMeter) return GuardBreak.None;
            Current = Mathf.Max(0f, Current - Mathf.Max(0f, guardDamage));
            return Current <= 0f ? Break(GuardBreak.WornDown) : GuardBreak.None;
        }

        /// <summary>Advance `dt` game s. True = the stagger just ended and the guard refilled.</summary>
        public bool Tick(float dt)
        {
            if (dt <= 0f) return false;
            if (Broken)
            {
                StaggerLeft -= dt;
                if (StaggerLeft > 0f) return false;
                Broken = false;
                StaggerLeft = 0f;
                Current = Max;
                return true;
            }

            float before = SinceBlock;
            SinceBlock += dt;
            if (Current >= Max || SinceBlock <= RegenDelay) return false;
            float regenTime = Mathf.Min(dt, SinceBlock - Mathf.Max(before, RegenDelay)); // only the part after the delay
            Current = Mathf.Min(Max, Current + RegenPerSecond * regenTime);
            return false;
        }

        private GuardBreak Break(GuardBreak cause)
        {
            Current = 0f;
            Broken = true;
            StaggerLeft = BreakStagger;
            if (StaggerLeft <= 0f) // no stagger: back up at once
            {
                Broken = false;
                Current = Max;
            }
            return cause;
        }
    }
}
