using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>
    /// Using one item from a bag: the one path for the bag's Use and the Consumable button. Runs the item, takes one
    /// away if it's used up, logs. Rules stay on each item (TryUse).
    /// </summary>
    public static class ItemUse
    {
        public enum Result { Used, NothingHappened, CantUse, NoneLeft }

        /// <summary>Use one `item` for `user`. `slotIndex` = take it from that bag slot; -1 = from anywhere.</summary>
        public static Result Use(ItemDefinition item, InventoryModel bag, IInteractor user, int slotIndex = -1, Object context = null)
        {
            if (item == null || !item.CanUse || user == null) return Result.CantUse;
            if (bag == null || bag.CountOf(item) <= 0) return Result.NoneLeft;
            if (!item.TryUse(user))
            {
                GameLog.Write(LogCategory.State, $"Item: {item.DisplayName} {item.UseLabel.ToLower()} did nothing", context);
                return Result.NothingHappened;
            }
            if (item.UsedUpOnUse)
            {
                bool takenFromSlot = slotIndex >= 0 && slotIndex < bag.Slots.Count && bag.Slots[slotIndex].Item == item &&
                                     bag.RemoveAt(slotIndex);
                if (!takenFromSlot) bag.Remove(item, 1);
            }
            GameLog.Write(LogCategory.State, $"Item: {item.DisplayName} {item.UseLabel.ToLower()}" +
                (item.UsedUpOnUse ? $", {bag.CountOf(item)} left" : ""), context);
            return Result.Used;
        }
    }
}
