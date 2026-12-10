namespace GarlicGame.Weapons
{
    /// <summary>What the weapon in hand adds to its moves' hits: tier damage multiplier + element. Read when a move starts.</summary>
    public readonly struct WeaponHitBonus
    {
        public readonly float DamageMultiplier;
        public readonly ElementDefinition Element; // null = plain

        public WeaponHitBonus(float damageMultiplier, ElementDefinition element)
        {
            DamageMultiplier = damageMultiplier;
            Element = element;
        }

        /// <summary>x1, no element.</summary>
        public static WeaponHitBonus None => new WeaponHitBonus(1f, null);
    }
}
