namespace GarlicGame.World
{
    /// <summary>Counts hits on a breakable: hits closer than the cooldown count once; broken at Hits To Break.</summary>
    public class BreakCounter
    {
        public enum Result { Ignored, Cracked, Broke }

        public int HitsTaken { get; private set; }
        public int HitsToBreak { get; }
        public bool IsBroken => HitsTaken >= HitsToBreak;

        private float lastCountedAt = float.NegativeInfinity;

        public BreakCounter(int hitsToBreak) => HitsToBreak = hitsToBreak < 1 ? 1 : hitsToBreak;

        /// <summary>A hit that passed the filter, at time `now` (s).</summary>
        public Result Hit(float now, float cooldown)
        {
            if (IsBroken || now - lastCountedAt < cooldown) return Result.Ignored;
            lastCountedAt = now;
            HitsTaken++;
            return IsBroken ? Result.Broke : Result.Cracked;
        }

        /// <summary>Remembered as broken.</summary>
        public void SetBroken() => HitsTaken = HitsToBreak;
    }
}
