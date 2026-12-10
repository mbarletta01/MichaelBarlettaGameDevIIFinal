using System.Collections.Generic;
using GarlicGame.Data;
using GarlicGame.Systems;

namespace GarlicGame.Weapons
{
    /// <summary>Element rules: which are owned, what may be set, what a weapon hit carries. Plain, tested.</summary>
    public static class WeaponElementRules
    {
        /// <summary>Elements in the bag, in bag order. Duplicates once.</summary>
        public static List<ElementDefinition> Owned(IReadOnlyList<ItemStack> bag)
        {
            var owned = new List<ElementDefinition>();
            if (bag == null) return owned;
            foreach (ItemStack slot in bag)
                if (!slot.IsEmpty && slot.Item is ElementDefinition element && !owned.Contains(element)) owned.Add(element);
            return owned;
        }

        /// <summary>None always; an element only if owned.</summary>
        public static bool CanSet(IReadOnlyList<ElementDefinition> owned, ElementDefinition element) =>
            element == null || (owned != null && Contains(owned, element));

        /// <summary>Bag cycling: none -> first owned -> ... -> last -> none. Not-owned current = none.</summary>
        public static ElementDefinition Next(IReadOnlyList<ElementDefinition> owned, ElementDefinition current)
        {
            if (owned == null || owned.Count == 0) return null;
            int index = current != null ? IndexOf(owned, current) : -1;
            return index + 1 < owned.Count ? owned[index + 1] : null;
        }

        /// <summary>Damage type a weapon hit carries: the element's while set, else the move's.</summary>
        public static DamageType TypeFor(AttackMoveSettings move, ElementDefinition element) =>
            element != null ? element.DamageType : move != null ? move.DamageType : null;

        /// <summary>On-hit status a weapon hit carries: the element's while set (even none), else the move's.</summary>
        public static DamageOverTimeConfig StatusFor(AttackMoveSettings move, ElementDefinition element) =>
            element != null ? element.OnHitDamageOverTime : move != null ? move.OnHitDamageOverTime : null;

        private static bool Contains(IReadOnlyList<ElementDefinition> list, ElementDefinition element) => IndexOf(list, element) >= 0;

        private static int IndexOf(IReadOnlyList<ElementDefinition> list, ElementDefinition element)
        {
            for (int i = 0; i < list.Count; i++) if (list[i] == element) return i;
            return -1;
        }
    }
}
