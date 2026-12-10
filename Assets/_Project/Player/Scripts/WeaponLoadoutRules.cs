using System.Collections.Generic;
using GarlicGame.Systems;
using GarlicGame.Weapons;

namespace GarlicGame.Player
{
    /// <summary>Which weapon is in hand: the saved one, else the preferred one, else the first owned.</summary>
    public static class WeaponLoadoutRules
    {
        /// <summary>Weapons in the bag, in bag order. Duplicates once.</summary>
        public static List<WeaponDefinition> Owned(IReadOnlyList<ItemStack> bag)
        {
            var owned = new List<WeaponDefinition>();
            if (bag == null) return owned;
            foreach (ItemStack slot in bag)
                if (!slot.IsEmpty && slot.Item is WeaponDefinition weapon && !owned.Contains(weapon)) owned.Add(weapon);
            return owned;
        }

        /// <summary>Weapon to hold at start. Null = owns none.</summary>
        public static WeaponDefinition Choose(IReadOnlyList<WeaponDefinition> owned, string savedId, WeaponDefinition preferred)
        {
            if (owned == null || owned.Count == 0) return null;
            if (!string.IsNullOrEmpty(savedId))
                foreach (WeaponDefinition weapon in owned)
                    if (weapon != null && weapon.Id == savedId) return weapon;
            if (preferred != null && Contains(owned, preferred)) return preferred;
            return owned[0];
        }

        public static bool Contains(IReadOnlyList<WeaponDefinition> owned, WeaponDefinition weapon)
        {
            if (owned == null || weapon == null) return false;
            foreach (WeaponDefinition w in owned) if (w == weapon) return true;
            return false;
        }
    }
}
