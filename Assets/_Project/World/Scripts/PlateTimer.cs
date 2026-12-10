namespace GarlicGame.World
{
    /// <summary>Plate on / off: on as soon as pressed, off once nothing has pressed it for Release Delay.</summary>
    public class PlateTimer
    {
        public bool IsOn { get; private set; }
        private float lastPressedAt = float.NegativeInfinity;

        /// <summary>This step's reading. True if IsOn changed.</summary>
        public bool Update(bool pressedNow, float now, float releaseDelay)
        {
            if (pressedNow) lastPressedAt = now;
            bool on = pressedNow || now - lastPressedAt < releaseDelay;
            if (on == IsOn) return false;
            IsOn = on;
            return true;
        }
    }
}
