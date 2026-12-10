namespace GarlicGame.Combat
{
    /// <summary>
    /// How skills may auto-target this Hurtbox (ricochet hops). Without it: any other team, any number of times.
    /// Keeps chains off world objects mid-fight; puzzle chains hit each once.
    /// </summary>
    public interface IAutoTargetRules
    {
        /// <summary>May be picked right now at all.</summary>
        bool CanBeAutoTargeted { get; }

        /// <summary>Never re-picked once hit. Chain ends when nothing else is in reach.</summary>
        bool OncePerChain { get; }
    }
}
