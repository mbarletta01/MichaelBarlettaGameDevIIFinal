using UnityEngine;

namespace GarlicGame.UI
{
    // HudView, CONSUMABLE square: beside the diamond, on the Consumable button (RT). The assigned item + how many are
    // in the bag; 0 left = dimmed but still assigned. Contents: PlayerSquares; position: HudConfig Consumable Offset.
    public partial class HudView
    {
        private SlotView consumableSlot;
        private string consumableState = "-";

        private void BuildConsumable() => consumableSlot = NewSlot("Consumable", bottomRightGroup, BottomRight);

        private void UpdateConsumable()
        {
            Place(consumableSlot, config.DiamondCenter + config.ConsumableOffset, config.ConsumableSize);
            consumableState = Shown(consumableSlot, squares.FillConsumable(consumableSlot));
        }
    }
}
