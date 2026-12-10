namespace GarlicGame.World
{
    /// <summary>Timed challenge maths: best times (saved as whole milliseconds), rewards, display. Tested.</summary>
    public static class ChallengeRules
    {
        public static int ToMilliseconds(float seconds) => seconds <= 0f ? 0 : (int)System.Math.Round(seconds * 1000f);

        /// <summary>Faster than the best so far. bestMs 0 = no best yet.</summary>
        public static bool IsNewBest(int bestMs, int timeMs) => timeMs > 0 && (bestMs <= 0 || timeMs < bestMs);

        /// <summary>Coins for this finish: first clear always; later ones only if Reward Every Clear.</summary>
        public static int Reward(int coins, bool clearedBefore, bool rewardEveryClear) =>
            coins <= 0 ? 0 : !clearedBefore || rewardEveryClear ? coins : 0;

        /// <summary>"0:07.3"</summary>
        public static string Format(float seconds)
        {
            if (seconds < 0f) seconds = 0f;
            int tenths = (int)(seconds * 10f);
            return $"{tenths / 600}:{tenths / 10 % 60:00}.{tenths % 10}";
        }
    }
}
