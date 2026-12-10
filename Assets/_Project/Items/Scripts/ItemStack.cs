using GarlicGame.Data;

namespace GarlicGame.Systems
{
    /// <summary>One item type in one slot ("3 x Small Heal"). Readonly: only InventoryModel changes contents.</summary>
    public readonly struct ItemStack
    {
        public readonly ItemDefinition Item;
        public readonly int Count;

        public ItemStack(ItemDefinition item, int count)
        {
            Item = item;
            Count = count;
        }

        public bool IsEmpty => Item == null || Count <= 0;
        public int SpaceLeft => Item != null ? Item.MaxStack - Count : 0;
        public ItemStack WithCount(int newCount) => new ItemStack(Item, newCount);

        public static readonly ItemStack Empty = new ItemStack(null, 0);
    }
}
