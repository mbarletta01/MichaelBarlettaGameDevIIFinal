namespace GarlicGame.Weapons
{
    /// <summary>
    /// Which light step plays next. Plain rules, tested (LightComboTests). Any fighter can own one.
    ///   Tap while a light plays (its chain window) or within Reset Time after it ended = next step.
    ///   After the last step = step 1 again.
    ///   First tap, a longer gap, out of a heavy, or after an interruption (dodge, skill, hit) = step 1.
    /// Steps are 0-based here; logs and the overlay show 1-based.
    /// </summary>
    public class LightCombo
    {
        /// <summary>Step that played last (0-based). -1 = none: the next tap is step 1.</summary>
        public int LastStep { get; private set; } = -1;

        private bool playing;                          // LastStep's move hasn't ended yet
        private float endedAt = float.NegativeInfinity; // when LastStep ended cleanly (game s)

        /// <summary>
        /// Step for a tap now, and remember it. `fromHeavy` = chained out of a heavy's recovery.
        /// -1 if the weapon has no light steps.
        /// </summary>
        public int Next(int stepCount, float now, float resetTime, bool fromHeavy)
        {
            if (stepCount <= 0) return -1;
            bool continues = !fromHeavy && LastStep >= 0 && (playing || now - endedAt <= resetTime);
            int step = continues ? (LastStep + 1) % stepCount : 0;
            LastStep = step;
            playing = true;
            return step;
        }

        /// <summary>What the next tap would play right now, without remembering it (overlay, previews).</summary>
        public int Peek(int stepCount, float now, float resetTime)
        {
            if (stepCount <= 0) return -1;
            bool continues = LastStep >= 0 && (playing || now - endedAt <= resetTime);
            return continues ? (LastStep + 1) % stepCount : 0;
        }

        /// <summary>The light ended on its own (recovery over, or walked off): the reset clock starts.</summary>
        public void Ended(float now)
        {
            if (!playing) return;
            playing = false;
            endedAt = now;
        }

        /// <summary>Interrupted or replaced by something else (dodge, skill, hit, heavy): next tap is step 1.</summary>
        public void Break()
        {
            playing = false;
            LastStep = -1;
            endedAt = float.NegativeInfinity;
        }
    }
}
