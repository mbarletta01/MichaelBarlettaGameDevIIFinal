using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.UI
{
    // HudView, BOTTOM RIGHT: the diamond laid out like the face buttons (consumable square: .Consumable.cs).
    //   left = weapon (Attack)   top = ability slot 2, or Interact while a prompt shares its button
    //   right = ability slot 1   bottom = dodge
    // Contents: PlayerSquares. Positions and sizes: HudConfig.
    public partial class HudView
    {
        private static readonly Vector2 BottomRight = new Vector2(1f, 0f);

        private SlotView weaponSlot, topSlot, rightSlot, dodgeSlot;
        private string weaponState = "-", topState = "-", rightState = "-";
        private bool topShowsInteract;

        private void BuildDiamond()
        {
            weaponSlot = NewSlot("Weapon (left)", bottomRightGroup, BottomRight);
            topSlot = NewSlot("Slot 2 (top)", bottomRightGroup, BottomRight);
            rightSlot = NewSlot("Slot 1 (right)", bottomRightGroup, BottomRight);
            dodgeSlot = NewSlot("Dodge (bottom)", bottomRightGroup, BottomRight);
            BuildConsumable();
        }

        private void UpdateDiamond()
        {
            Vector2 c = config.DiamondCenter;
            float s = config.DiamondSpacing;
            Place(weaponSlot, c + new Vector2(-s, 0f), config.DiamondSize);
            Place(topSlot, c + new Vector2(0f, s), config.DiamondSize);
            Place(rightSlot, c + new Vector2(s, 0f), config.DiamondSize);
            Place(dodgeSlot, c + new Vector2(0f, -s), config.DiamondSize);

            weaponState = Shown(weaponSlot, squares.FillWeapon(weaponSlot));
            Shown(dodgeSlot, squares.FillDodge(dodgeSlot));
            rightState = Shown(rightSlot, squares.FillAbility(rightSlot, 0));
            topState = UpdateTop();
            UpdateConsumable();
        }

        /// <summary>Slot 2, or Interact while a prompt shares its button (Y). Logs the swap.</summary>
        private string UpdateTop()
        {
            bool shared = squares.InteractSharesTop;
            if (shared != topShowsInteract)
            {
                topShowsInteract = shared;
                GameLog.Write(LogCategory.State, shared ? "HUD: top square shows Interact (prompt up, shared button)"
                    : "HUD: top square back to ability slot 2", this);
            }
            if (!shared) return Shown(topSlot, squares.FillAbility(topSlot, 1));
            SetActive(topSlot, true);
            squares.FillInteract(topSlot);
            return "Interact (prompt)";
        }

        /// <summary>Empty squares: dashed, or hidden if the config says so.</summary>
        private string Shown(SlotView slot, string state)
        {
            SetActive(slot, state != "empty" || config.ShowEmptySlots);
            return state;
        }

        private static void Place(SlotView slot, Vector2 position, float size)
        {
            slot.SetSize(size);
            slot.Rect.anchoredPosition = position;
        }
    }
}
