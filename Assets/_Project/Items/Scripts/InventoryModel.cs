using System;
using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>
    /// Carrying rules: slots, stacking, add, remove, count. Plain C#, tested.
    /// PlayerInventory wraps one. Changes fire Changed.
    /// </summary>
    public class InventoryModel
    {
        private readonly List<ItemStack> slots = new List<ItemStack>();

        /// <summary>Max slots (stacks), not items.</summary>
        public int Capacity { get; }

        /// <summary>Read-only view.</summary>
        public IReadOnlyList<ItemStack> Slots => slots;

        public event Action Changed;

        public InventoryModel(int capacity) => Capacity = Mathf.Max(1, capacity);

        public bool IsFull => slots.Count >= Capacity;

        /// <summary>Total carried across stacks.</summary>
        public int CountOf(ItemDefinition item)
        {
            if (item == null) return 0;
            int total = 0;
            foreach (ItemStack stack in slots)
                if (stack.Item == item) total += stack.Count;
            return total;
        }

        public bool Has(ItemDefinition item, int count = 1) => CountOf(item) >= count;

        /// <summary>Add: top up stacks, then empty slots. Returns how many didn't fit.</summary>
        public int Add(ItemDefinition item, int count)
        {
            if (item == null || count <= 0) return count;
            int remaining = count;

            for (int i = 0; i < slots.Count && remaining > 0; i++)
            {
                if (slots[i].Item != item || slots[i].SpaceLeft <= 0) continue;
                int moved = Mathf.Min(slots[i].SpaceLeft, remaining);
                slots[i] = slots[i].WithCount(slots[i].Count + moved);
                remaining -= moved;
            }

            while (remaining > 0 && slots.Count < Capacity)
            {
                int moved = Mathf.Min(item.MaxStack, remaining);
                slots.Add(new ItemStack(item, moved));
                remaining -= moved;
            }

            if (remaining != count) SafeEvent.Raise(Changed);
            return remaining;
        }

        /// <summary>Remove from anywhere. False = not enough, nothing removed.</summary>
        public bool Remove(ItemDefinition item, int count)
        {
            if (item == null || count <= 0 || CountOf(item) < count) return false;

            int remaining = count;
            for (int i = slots.Count - 1; i >= 0 && remaining > 0; i--)
            {
                if (slots[i].Item != item) continue;
                int taken = Mathf.Min(slots[i].Count, remaining);
                remaining -= taken;
                if (taken >= slots[i].Count) slots.RemoveAt(i);
                else slots[i] = slots[i].WithCount(slots[i].Count - taken);
            }

            SafeEvent.Raise(Changed);
            return true;
        }

        /// <summary>Remove from one slot (inventory screen).</summary>
        public bool RemoveAt(int index, int count = 1)
        {
            if (index < 0 || index >= slots.Count || count <= 0 || slots[index].Count < count) return false;

            if (slots[index].Count == count) slots.RemoveAt(index);
            else slots[index] = slots[index].WithCount(slots[index].Count - count);

            SafeEvent.Raise(Changed);
            return true;
        }

        /// <summary>Would Add fit entirely? Checked before buying.</summary>
        public bool HasRoomFor(ItemDefinition item, int count)
        {
            if (item == null || count <= 0) return true;
            int space = 0;
            foreach (ItemStack stack in slots)
                if (stack.Item == item) space += stack.SpaceLeft;
            space += (Capacity - slots.Count) * item.MaxStack;
            return space >= count;
        }

        public void Clear()
        {
            if (slots.Count == 0) return;
            slots.Clear();
            SafeEvent.Raise(Changed);
        }
    }
}
