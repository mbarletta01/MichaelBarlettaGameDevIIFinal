namespace GarlicGame.Systems
{
    /// <summary>Consumable slot rules, no scene. Tested in ConsumableSlotTests.</summary>
    public static class ConsumableSlotRules
    {
        public enum Look { Empty, Ready, OutOfStock }

        /// <summary>Only items that are used and used up (heals, brews) go on the button.</summary>
        public static bool CanAssign(bool canUse, bool usedUpOnUse) => canUse && usedUpOnUse;

        /// <summary>What the square shows. At 0 the item stays assigned (dimmed): picking more up refills it.</summary>
        public static Look LookFor(bool assigned, int count) =>
            !assigned ? Look.Empty : count > 0 ? Look.Ready : Look.OutOfStock;

        /// <summary>A press uses one only when something is assigned and in the bag.</summary>
        public static bool PressUses(bool assigned, int count) => assigned && count > 0;
    }
}
