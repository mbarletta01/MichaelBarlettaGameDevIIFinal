using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Player;
using GarlicGame.Systems;
using GarlicGame.Weapons;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GarlicGame.UI
{
    // BagScreen, ACTIONS: what confirming a square does.
    //   Items: focus the action buttons (Use, Set as consumable, Drop).
    //   Weapons: equip (only goes on Attack); once an element is owned, the action buttons (Equip, Element: X).
    //   Abilities: the bind pop-up. Shortcut: a slot button that is no menu button (Y by default) binds directly.
    public partial class BagScreen
    {
        private Cell focusCell; // item whose action buttons have focus
        private readonly List<InputControl> pressed = new List<InputControl>();
        private readonly List<IReadOnlyList<InputControl>> menuControls = new List<IReadOnlyList<InputControl>>();

        private void Confirm(Cell cell)
        {
            selectAfterRebuild = cells.IndexOf(cell);
            if (cell.Ability != null)
            {
                if (bindPopup != null) bindPopup.Ask(player, cell.Ability);
                return;
            }
            if (cell.Item is WeaponDefinition && !HasElements)
            {
                Use(cell);
                return;
            }
            Button first = FirstAction();
            if (first == null) return;
            focusCell = cell;
            Describe(cell);
            UIRoot.Select(first);
        }

        private void Use(Cell cell)
        {
            if (cell == null || player == null) return;
            selectAfterRebuild = cells.IndexOf(cell);
            focusCell = null;
            ItemDefinition item = cell.Item;
            var user = player.GetComponent<IInteractor>();
            if (ItemUse.Use(item, bag, user, cell.BagIndex, this) != ItemUse.Result.Used) return;
            if (!item.UsedUpOnUse) Rebuild(); // equipment: refresh "in hand"; used-up items rebuild via bag.Changed
        }

        /// <summary>Elements owned (shared bag): the Weapons tab offers an element button.</summary>
        private bool HasElements => weapons != null && weapons.OwnedElements().Count > 0;

        /// <summary>Next owned element on this weapon (none -> each owned -> none). Focus stays on the button.</summary>
        private void CycleElement(Cell cell)
        {
            if (cell == null || weapons == null || !(cell.Item is WeaponDefinition weapon)) return;
            selectAfterRebuild = cells.IndexOf(cell);
            ElementDefinition next = WeaponElementRules.Next(weapons.OwnedElements(), weapons.ElementOf(weapon));
            weapons.SetElement(weapon, next); // rebuilds through ElementChanged

            // Rebuilt: back on the same weapon's element button, so repeated presses keep cycling.
            focusCell = cells.Find(c => c.Item == weapon);
            if (focusCell == null) return;
            described = null;
            Describe(focusCell);
            UIRoot.Select(actionButtons.Length > 1 ? actionButtons[1] : FirstAction());
        }

        private void OnElementChanged(WeaponDefinition weapon, ElementDefinition element) => Rebuild();
        private void OnTierChanged(WeaponDefinition weapon, int tier) => Rebuild();

        private void SetConsumable(Cell cell)
        {
            if (cell == null || consumable == null) return;
            selectAfterRebuild = cells.IndexOf(cell);
            focusCell = null;
            consumable.Assign(cell.Item); // rebuilds through consumable.Changed
        }

        private void Drop(Cell cell)
        {
            if (cell == null || !cell.Item.CanBeTraded) return;
            selectAfterRebuild = cells.IndexOf(cell); // before removing: the bag rebuilds at once
            focusCell = null;
            if (!bag.RemoveAt(cell.BagIndex)) return;
            var movement = player.GetComponent<PlayerMovement>();
            Vector2 where = (Vector2)player.transform.position + (movement != null ? movement.Facing : Vector2.down) * dropDistance;
            ItemPickup.Spawn(cell.Item, 1, where, dropSprite, dropMaterial, dropSize, dropColor);
            GameLog.Write(LogCategory.State, $"Bag: dropped {cell.Item.DisplayName}", this);
        }

        private void OnBindFinished(int slot)
        {
            // Back on the same square; the loadout change already rebuilt the grid.
            UIRoot.Select(FirstSelected);
        }

        // ---------- Shortcut: press a slot button on a highlighted ability ----------

        /// <summary>Controls any menu action uses: those can't double as a shortcut (B = Back, A = Confirm).</summary>
        private void BuildMenuControls()
        {
            menuControls.Clear();
            InputActionAsset actions = InputSystem.actions;
            if (actions == null) return;
            foreach (string name in new[] { "UI/Navigate", "UI/Submit", "UI/Cancel", "UI/Bag", "UI/Pause", "UI/Journal" })
            {
                InputAction action = actions.FindAction(name);
                if (action != null) menuControls.Add(ActionControls.Of(action));
            }
        }

        private void TryShortcut(Cell cell)
        {
            if (cell.Ability == null || loadout == null) return;
            for (int i = 0; i < loadout.SlotCount; i++)
            {
                if (!ActionControls.PressedThisFrame(loadout.SlotAction(i), pressed)) continue;
                foreach (InputControl control in pressed)
                {
                    if (!SharedButtonRules.IsFreeOfMenus(control, menuControls)) continue;
                    selectAfterRebuild = cells.IndexOf(cell);
                    if (loadout.Equip(cell.Ability, i))
                        GameLog.Write(LogCategory.State, $"Bag: shortcut {control.displayName} put {cell.Ability.DisplayName} in slot {i + 1}", this);
                    return;
                }
            }
        }

        /// <summary>Slot `slot`'s button on the device in use is no menu button, so the shortcut works.</summary>
        private bool ShortcutWorks(int slot)
        {
            InputAction action = loadout.SlotAction(slot);
            InputDevice device = ButtonBadge.DeviceFor(action);
            foreach (InputControl control in ActionControls.Of(action))
            {
                bool sameKind = device is Gamepad ? control.device is Gamepad : !(control.device is Gamepad);
                if (sameKind && SharedButtonRules.IsFreeOfMenus(control, menuControls)) return true;
            }
            return false;
        }
    }
}
