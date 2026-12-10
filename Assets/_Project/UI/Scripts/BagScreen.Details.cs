using System.Text;
using GarlicGame.Data;
using GarlicGame.Player;
using GarlicGame.Weapons;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GarlicGame.UI
{
    // BagScreen, DETAILS: the panel beside the grid. Name, description, energy cost, where it's equipped, and the
    // actions you can take, including which slot buttons work as a direct shortcut here (B is Back in menus).
    public partial class BagScreen
    {
        [Header("Details panel (prefab)")]
        [SerializeField] private TMP_Text nameLabel;
        [SerializeField] private TMP_Text detailsLabel;
        [Tooltip("Item actions, left to right: Use, Set as consumable, Drop. Weapons reuse them: Equip, Element.")]
        [SerializeField] private Button[] actionButtons = new Button[3];
        [Tooltip("Colour for 'how to' lines.")]
        [SerializeField] private Color hintColor = new Color(0.85f, 0.65f, 0.25f);

        private readonly StringBuilder sb = new StringBuilder();
        private Cell described;
        private int describedVersion = -1, version; // version bumps on rebuild: re-describe

        private string HintHex => ColorUtility.ToHtmlStringRGB(hintColor);

        private void Describe(Cell cell)
        {
            int now = version + (cell != null ? cell.GetHashCode() : 0);
            if (cell == described && now == describedVersion && Time.frameCount % 15 != 0) return; // badges can change: refresh now and then
            described = cell;
            describedVersion = now;

            sb.Clear();
            if (cell == null)
            {
                nameLabel.text = "";
                detailsLabel.text = "";
                ShowActions(null);
                return;
            }
            if (cell.Ability != null) DescribeAbility(cell.Ability);
            else if (cell.Item is WeaponDefinition weapon) DescribeWeapon(weapon);
            else DescribeItem(cell);
            detailsLabel.text = sb.ToString();
            ShowActions(cell.Ability == null ? cell : null);
        }

        private void DescribeItem(Cell cell)
        {
            ItemDefinition item = cell.Item;
            nameLabel.text = item.DisplayName;
            Line(item.Description);
            Line($"In the bag: {bag?.CountOf(item) ?? 0}");
            if (item is ElementDefinition) Hint("Set it on a weapon: Weapons tab, Confirm, Element.");
            if (consumable != null && consumable.Item == item)
                Line($"On the consumable button [{ButtonBadge.For(consumable.Button).Text}]");
            string actions = ActionList(cell);
            Hint(string.IsNullOrEmpty(actions) ? "Nothing to do with it here." : $"Confirm: {actions}");
        }

        private void DescribeWeapon(WeaponDefinition weapon)
        {
            int tier = weapons != null ? weapons.TierOf(weapon) : 1;
            nameLabel.text = weapon.NameAt(tier);
            Line(weapon.Description);
            Line($"Tier {tier}/{weapon.TierCount}   damage x{weapon.DamageMultiplierAt(tier):0.##}");
            ElementDefinition element = weapons != null ? weapons.ElementOf(weapon) : null;
            Line(element != null ? $"Element: {element.DisplayName}" : "Element: none");
            bool inHand = weapons != null && weapons.Current == weapon;
            if (inHand) Hint($"In hand [{ButtonBadge.For(PlayerControls.Find(player, null, "Player/Attack")).Text}]");
            if (!HasElements) { if (!inHand) Hint("Confirm: equip (goes on Attack)"); }
            else Hint(inHand ? "Confirm: change element" : "Confirm: equip or change element");
        }

        private void DescribeAbility(AbilityDefinition ability)
        {
            nameLabel.text = ability.DisplayName;
            Line(ability.Description);
            PlayerWindUpSkill skill = loadout != null ? loadout.SkillFor(ability) : null;
            if (skill != null && skill.LaunchCost > 0f) Line($"Energy: {skill.LaunchCost:0}");
            int slot = loadout != null ? loadout.SlotOf(ability) : -1;
            Line(slot >= 0 ? $"Equipped: slot {slot + 1} [{ButtonBadge.For(loadout.SlotAction(slot)).Text}]" : "Not equipped");
            Hint("Confirm: choose a slot");
            for (int i = 0; loadout != null && i < loadout.SlotCount; i++)
            {
                string button = ButtonBadge.For(loadout.SlotAction(i)).Text;
                Hint(ShortcutWorks(i) ? $"{button}: straight to slot {i + 1}"
                    : $"{button} is a menu button here: slot {i + 1} goes through Confirm");
            }
        }

        private void Line(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (sb.Length > 0) sb.Append('\n');
            sb.Append(text);
        }

        private void Hint(string text) => Line($"<color=#{HintHex}>{text}</color>");

        // ---------- Item action buttons ----------

        /// <summary>"Use · Set as consumable · Drop", whichever apply.</summary>
        private string ActionList(Cell cell)
        {
            var parts = new System.Collections.Generic.List<string>(3);
            if (cell.Item.CanUse) parts.Add(cell.Item.UseLabel);
            if (CanSetConsumable(cell)) parts.Add("Set as consumable");
            if (cell.Item.CanBeTraded) parts.Add("Drop");
            return string.Join(" · ", parts);
        }

        private bool CanSetConsumable(Cell cell) =>
            consumable != null && Systems.ConsumableSlot.CanHold(cell.Item) && consumable.Item != cell.Item;

        /// <summary>The three buttons under the details, for an item or weapon; hidden otherwise.</summary>
        private void ShowActions(Cell cell)
        {
            if (cell != null && cell.Item is WeaponDefinition weapon)
            {
                ShowWeaponActions(cell, weapon);
                return;
            }
            Set(0, cell != null && cell.Item.CanUse, cell != null ? cell.Item.UseLabel : "", () => Use(cell));
            Set(1, cell != null && CanSetConsumable(cell), "Set as consumable", () => SetConsumable(cell));
            Set(2, cell != null && cell.Item.CanBeTraded, "Drop", () => Drop(cell));

            // Left / right along the shown ones.
            var shown = new System.Collections.Generic.List<Selectable>(3);
            foreach (Button b in actionButtons)
                if (b != null && b.gameObject.activeSelf) shown.Add(b);
            UINav.Row(shown);
        }

        /// <summary>Weapons: Equip (unless in hand), Element: X (once any element is owned).</summary>
        private void ShowWeaponActions(Cell cell, WeaponDefinition weapon)
        {
            bool inHand = weapons != null && weapons.Current == weapon;
            ElementDefinition element = weapons != null ? weapons.ElementOf(weapon) : null;
            Set(0, HasElements && !inHand, "Equip", () => Use(cell));
            Set(1, HasElements, $"Element: {(element != null ? element.DisplayName : "none")}", () => CycleElement(cell));
            Set(2, false, "", null);
            var shown = new System.Collections.Generic.List<Selectable>(2);
            foreach (Button b in actionButtons)
                if (b != null && b.gameObject.activeSelf) shown.Add(b);
            UINav.Row(shown);
        }

        private void Set(int index, bool show, string label, UnityEngine.Events.UnityAction onClick)
        {
            Button button = index < actionButtons.Length ? actionButtons[index] : null;
            if (button == null) return;
            if (button.gameObject.activeSelf != show) button.gameObject.SetActive(show);
            if (!show) return;
            TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
            if (text != null && text.text != label) text.text = label;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(onClick);
        }

        /// <summary>First shown action button, or null.</summary>
        private Button FirstAction()
        {
            foreach (Button b in actionButtons)
                if (b != null && b.gameObject.activeSelf) return b;
            return null;
        }

        private static string HintFor(Tab tab) => tab switch
        {
            Tab.Items => "Confirm: actions   Back: close",
            Tab.Weapons => "Confirm: equip / element   Back: close",
            _ => "Confirm: choose a slot   Back: close",
        };
    }
}
