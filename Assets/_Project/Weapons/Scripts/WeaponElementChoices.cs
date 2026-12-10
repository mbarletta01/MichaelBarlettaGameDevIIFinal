using System.Collections.Generic;

namespace GarlicGame.Weapons
{
    /// <summary>
    /// One player's element per weapon. Held per player, never on the weapon asset or shared:
    /// two players with the same weapon can carry different elements. Plain, tested.
    /// </summary>
    public class WeaponElementChoices
    {
        private readonly Dictionary<WeaponDefinition, ElementDefinition> chosen = new Dictionary<WeaponDefinition, ElementDefinition>();

        /// <summary>Element on `weapon`, or null (plain).</summary>
        public ElementDefinition Of(WeaponDefinition weapon) =>
            weapon != null && chosen.TryGetValue(weapon, out ElementDefinition element) ? element : null;

        /// <summary>Set (null clears). True = changed.</summary>
        public bool Set(WeaponDefinition weapon, ElementDefinition element)
        {
            if (weapon == null || Of(weapon) == element) return false;
            if (element == null) chosen.Remove(weapon);
            else chosen[weapon] = element;
            return true;
        }

        public void Clear() => chosen.Clear();

        /// <summary>Every weapon with an element.</summary>
        public IEnumerable<KeyValuePair<WeaponDefinition, ElementDefinition>> All => chosen;
    }
}
