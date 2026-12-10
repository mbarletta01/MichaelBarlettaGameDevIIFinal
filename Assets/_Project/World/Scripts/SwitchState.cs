namespace GarlicGame.World
{
    /// <summary>How a HitSwitch responds to being hit.</summary>
    public enum SwitchMode
    {
        Toggle,  // each hit flips it on / off
        StayOn,  // the first hit turns it on for good
        Timed,   // on for a while; re-hit restarts the timer
    }

    /// <summary>HitSwitch on / off logic, plain C# (tested). Game time from the caller, so freezes pause it.</summary>
    public class SwitchState
    {
        public bool IsOn { get; private set; }

        private float onUntil;
        private float lastHitAt = float.NegativeInfinity;

        /// <summary>Timed seconds left (0 if off / untimed).</summary>
        public float TimeLeft(float now) => IsOn && onUntil > now ? onUntil - now : 0f;

        /// <summary>Set a state directly (restore, reset).</summary>
        public void Set(bool on)
        {
            IsOn = on;
            onUntil = float.PositiveInfinity;
        }

        /// <summary>A filtered hit. True if it changed. `rehitCooldown` merges multi-touch hits.</summary>
        public bool Hit(float now, SwitchMode mode, float rehitCooldown, float timedDuration)
        {
            if (now - lastHitAt < rehitCooldown) return false;
            lastHitAt = now;

            bool wasOn = IsOn;
            switch (mode)
            {
                case SwitchMode.Toggle:
                    IsOn = !IsOn;
                    onUntil = float.PositiveInfinity;
                    break;
                case SwitchMode.StayOn:
                    IsOn = true;
                    onUntil = float.PositiveInfinity;
                    break;
                case SwitchMode.Timed:
                    IsOn = true;
                    onUntil = now + timedDuration; // re-hitting while on restarts the timer
                    break;
            }
            return IsOn != wasOn;
        }

        /// <summary>Call every step. True when a timed switch just ran out.</summary>
        public bool Tick(float now)
        {
            if (!IsOn || now < onUntil) return false;
            IsOn = false;
            return true;
        }
    }
}
