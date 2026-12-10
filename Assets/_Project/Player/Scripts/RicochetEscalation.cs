namespace GarlicGame.Player
{
    /// <summary>
    /// Fight-chain escalation: each hit's freeze, punch and shake grow with the hits before it, up to a cap.
    /// Plain rule, tested (RicochetEscalationTests). Puzzle chains don't escalate.
    /// </summary>
    public static class RicochetEscalation
    {
        /// <summary>
        /// Multiplier for a hit with `hitsBefore` hits already landed: 1 + perHit x hitsBefore, between 1 and `max`.
        /// perHit 0 = flat. max below 1 counts as 1.
        /// </summary>
        public static float Multiplier(int hitsBefore, float perHit, float max)
        {
            float cap = max < 1f ? 1f : max;
            float m = 1f + (perHit > 0f ? perHit : 0f) * (hitsBefore > 0 ? hitsBefore : 0);
            return m > cap ? cap : m;
        }
    }
}
