namespace GarlicGame.World
{
    /// <summary>How a reactor combines the signals it listens to.</summary>
    public enum SignalMode
    {
        All,      // every source is on
        Any,      // at least one source is on
        AtLeast,  // at least N sources are on
    }

    /// <summary>SignalInput's rule, plain C# (tested): is the condition met?</summary>
    public static class SignalRules
    {
        /// <param name="onCount">Sources on now.</param>
        /// <param name="total">Sources (missing slots excluded).</param>
        /// <param name="atLeast">AtLeast only: required count.</param>
        /// <param name="invert">Flip the answer.</param>
        public static bool IsSatisfied(int onCount, int total, SignalMode mode, int atLeast, bool invert)
        {
            bool met;
            switch (mode)
            {
                case SignalMode.Any: met = onCount > 0; break;
                case SignalMode.AtLeast: met = onCount >= atLeast; break;
                // All with no sources = not met: unwired gates stay shut.
                default: met = total > 0 && onCount >= total; break;
            }
            return invert ? !met : met;
        }

        /// <summary>Required count, for display.</summary>
        public static int Required(int total, SignalMode mode, int atLeast) =>
            mode == SignalMode.Any ? 1 : mode == SignalMode.AtLeast ? atLeast : total;
    }
}
