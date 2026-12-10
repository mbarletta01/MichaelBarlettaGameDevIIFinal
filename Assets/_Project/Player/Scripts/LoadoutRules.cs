using System.Collections.Generic;

namespace GarlicGame.Player
{
    /// <summary>Ability slot rules, no scene. Tested in LoadoutRulesTests.</summary>
    public static class LoadoutRules
    {
        /// <summary>
        /// Put `item` in `slot`. Already in another slot: the two swap. Returns false if `slot` is out of range.
        /// </summary>
        public static bool Equip<T>(T[] slots, T item, int slot) where T : class
        {
            if (slots == null || slot < 0 || slot >= slots.Length || item == null) return false;
            int from = System.Array.IndexOf(slots, item);
            if (from == slot) return true;
            if (from >= 0) slots[from] = slots[slot]; // swap
            slots[slot] = item;
            return true;
        }

        /// <summary>
        /// Slots at start: saved ids where they still match something `available`, else the starting slot.
        /// Never the same item twice.
        /// </summary>
        public static T[] Restore<T>(IReadOnlyList<string> savedIds, IReadOnlyList<T> available, System.Func<T, string> idOf,
            IReadOnlyList<T> starting, int slotCount) where T : class
        {
            var slots = new T[slotCount];
            for (int i = 0; i < slotCount; i++)
            {
                T pick = null;
                string saved = savedIds != null && i < savedIds.Count ? savedIds[i] : null;
                if (!string.IsNullOrEmpty(saved) && available != null)
                    foreach (T a in available)
                        if (a != null && idOf(a) == saved) { pick = a; break; }
                if (pick == null && (savedIds == null || savedIds.Count == 0) && starting != null && i < starting.Count)
                    pick = starting[i]; // no save yet: the starting loadout
                if (pick != null && System.Array.IndexOf(slots, pick) >= 0) pick = null;
                slots[i] = pick;
            }
            return slots;
        }
    }
}
