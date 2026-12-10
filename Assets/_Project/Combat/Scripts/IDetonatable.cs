namespace GarlicGame.Combat
{
    /// <summary>
    /// Anything that can be set off (Exploder; barrels, traps later). Blasts call Detonate in their radius:
    /// chain reactions between unrelated things. No Health needed.
    /// Calling it on something already gone off must be harmless.
    /// </summary>
    public interface IDetonatable
    {
        /// <summary>Set off after `delay` (chains ripple outward). If already counting down, keep the sooner.</summary>
        void Detonate(float delay);
    }
}
