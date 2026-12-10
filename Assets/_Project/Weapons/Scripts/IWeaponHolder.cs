namespace GarlicGame.Weapons
{
    /// <summary>Anyone who wields one weapon at a time (the player today; an enemy or mirror boss later).</summary>
    public interface IWeaponHolder
    {
        /// <summary>Weapon in hand, or null.</summary>
        WeaponDefinition Current { get; }

        /// <summary>Take this weapon in hand. False = not owned, or busy.</summary>
        bool Equip(WeaponDefinition weapon);
    }
}
