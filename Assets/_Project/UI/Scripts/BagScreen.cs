using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Player;
using GarlicGame.Systems;
using GarlicGame.Weapons;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GarlicGame.UI
{
    /// <summary>
    /// The bag (Tab / View), for the lead player. On top: the equipped strip (same squares as the HUD). Three tabs,
    /// Items / Weapons / Abilities, each a grid of squares; the details panel describes the selected one
    /// (.Details.cs); what pressing does is in .Actions.cs. Rules stay in InventoryModel, each item, LoadoutRules and
    /// ConsumableSlot; this only shows and asks. Pauses the game.
    /// </summary>
    public partial class BagScreen : UIScreen
    {
        public enum Tab { Items, Weapons, Abilities }

        [Header("Parts (prefab)")]
        [SerializeField] private TMP_Text coinsLabel;
        [SerializeField] private GameObject emptyLabel;
        [SerializeField] private TMP_Text hintLabel;
        [SerializeField] private EquippedStripView strip;
        [Tooltip("Tab buttons, in Tab order: Items, Weapons, Abilities.")]
        [SerializeField] private Button[] tabButtons = new Button[3];
        [Tooltip("The grid (GridLayoutGroup) the squares go in.")]
        [SerializeField] private GridLayoutGroup grid;
        [SerializeField] private SlotView slotPrefab;
        [SerializeField] private BagBindPopup bindPopup;

        [Header("Grid")]
        [Tooltip("Squares per row.")]
        [SerializeField, Min(1)] private int columns = 7;
        [Tooltip("Square size (px).")]
        [SerializeField, Min(4f)] private float cellSize = 22f;
        [Tooltip("Gap between squares (px). Leaves room for badges.")]
        [SerializeField, Min(0f)] private float cellGap = 6f;

        [Header("Dropped item (placeholder look)")]
        [Tooltip("Drop distance in front of the player (tiles).")]
        [SerializeField, Min(0f)] private float dropDistance = 0.8f;
        [SerializeField] private Sprite dropSprite;
        [SerializeField] private Material dropMaterial;
        [SerializeField] private Color dropColor = new Color(1f, 0.85f, 0.3f);
        [SerializeField, Min(0.05f)] private float dropSize = 0.4f;

        /// <summary>One square in the grid: an item stack, a weapon or an ability.</summary>
        private class Cell
        {
            public SlotView View;
            public Button Button;
            public ItemDefinition Item;        // items and weapons
            public int BagIndex = -1;           // the stack's bag slot
            public AbilityDefinition Ability;   // abilities
        }

        private readonly List<Cell> cells = new List<Cell>();
        private Tab tab = Tab.Items;
        private CombatTarget player;
        private InventoryModel bag;
        private PlayerLoadout loadout;
        private PlayerWeapons weapons;
        private ConsumableSlot consumable;
        private int selectAfterRebuild;

        public override Selectable FirstSelected =>
            cells.Count > 0 ? cells[Mathf.Clamp(selectAfterRebuild, 0, cells.Count - 1)].Button : tabButtons[(int)tab];

        // ---------- Open / close ----------

        public override void OnOpened()
        {
            player = CombatTarget.Lead;
            bag = player != null && player.TryGetComponent(out PlayerInventory inventory) ? inventory.Items : null;
            loadout = player != null ? player.GetComponent<PlayerLoadout>() : null;
            weapons = player != null ? player.GetComponent<PlayerWeapons>() : null;
            consumable = player != null ? player.GetComponent<ConsumableSlot>() : null;
            if (bag != null) bag.Changed += Rebuild;
            if (loadout != null) loadout.Changed += Rebuild;
            if (consumable != null) consumable.Changed += Rebuild;
            if (weapons != null) weapons.ElementChanged += OnElementChanged;
            if (GameSession.Current != null) GameSession.Current.WeaponTierChanged += OnTierChanged;
            if (bindPopup != null) bindPopup.Finished += OnBindFinished;
            if (strip != null) strip.Bind(player);
            BuildMenuControls();
            WireTabs();
            selectAfterRebuild = 0;
            Rebuild();
        }

        public override void OnClosed()
        {
            if (bag != null) bag.Changed -= Rebuild;
            if (loadout != null) loadout.Changed -= Rebuild;
            if (consumable != null) consumable.Changed -= Rebuild;
            if (weapons != null) weapons.ElementChanged -= OnElementChanged;
            if (GameSession.Current != null) GameSession.Current.WeaponTierChanged -= OnTierChanged;
            if (bindPopup != null) bindPopup.Finished -= OnBindFinished;
            bag = null;
            focusCell = null;
        }

        /// <summary>Back from the action buttons returns to the square; from the grid it closes the bag.</summary>
        public override void Back()
        {
            if (focusCell != null && cells.Contains(focusCell))
            {
                UIRoot.Select(focusCell.Button);
                focusCell = null;
                return;
            }
            Close();
        }

        // ---------- Tabs ----------

        private void WireTabs()
        {
            for (int i = 0; i < tabButtons.Length; i++)
            {
                int index = i;
                tabButtons[i].onClick.RemoveAllListeners();
                tabButtons[i].onClick.AddListener(() => ShowTab((Tab)index));
            }
        }

        /// <summary>Switch page. Moving onto a tab with the stick switches too (Update).</summary>
        private void ShowTab(Tab next)
        {
            if (next == tab && cells.Count > 0) return;
            tab = next;
            selectAfterRebuild = 0;
            focusCell = null;
            Rebuild();
            UIRoot.Select(tabButtons[(int)tab]);
        }

        // ---------- The grid ----------

        private void Rebuild()
        {
            if (!IsOpen) return;
            GameObject wasSelected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            bool onTabs = System.Array.Exists(tabButtons, b => b != null && b.gameObject == wasSelected);

            version++;
            foreach (Cell c in cells) Destroy(c.View.gameObject);
            cells.Clear();
            grid.cellSize = Vector2.one * cellSize;
            grid.spacing = Vector2.one * cellGap;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = columns;

            switch (tab)
            {
                case Tab.Items: AddItems(weaponsOnly: false); break;
                case Tab.Weapons: AddItems(weaponsOnly: true); break;
                case Tab.Abilities: AddAbilities(); break;
            }

            var squares = cells.ConvertAll(c => (Selectable)c.Button);
            UINav.Grid(squares, columns, tabButtons[(int)tab]);
            UINav.Row(tabButtons, below: squares.Count > 0 ? squares[0] : null);
            emptyLabel.SetActive(cells.Count == 0);
            var wallet = player != null ? player.GetComponent<Wallet>() : null;
            coinsLabel.text = wallet != null ? $"Coins  {wallet.Coins}" : "";
            hintLabel.text = HintFor(tab);
            if (!onTabs) UIRoot.Select(FirstSelected);
        }

        /// <summary>Bag stacks: weapons on the Weapons tab, everything else on Items.</summary>
        private void AddItems(bool weaponsOnly)
        {
            if (bag == null) return;
            for (int i = 0; i < bag.Slots.Count; i++)
            {
                ItemStack stack = bag.Slots[i];
                if (stack.IsEmpty || (stack.Item is WeaponDefinition) != weaponsOnly) continue;
                Cell cell = NewCell();
                cell.Item = stack.Item;
                cell.BagIndex = i;
                if (stack.Item is WeaponDefinition weapon && weapons != null)
                {
                    cell.View.Show(weapon.IconAt(weapons.TierOf(weapon)), weapon.PlaceholderColor, weapon.ShortTag);
                    PlayerSquares.ShowElement(cell.View, weapons.ElementOf(weapon));
                }
                else cell.View.Show(stack.Item.Icon, stack.Item.PlaceholderColor, stack.Item.ShortTag);
                cell.View.SetCount(weaponsOnly ? -1 : stack.Count);
                cell.View.SetBadge(BadgeOf(cell));
            }
        }

        /// <summary>Unlocked abilities; equipped ones carry their slot's button.</summary>
        private void AddAbilities()
        {
            if (loadout == null) return;
            foreach (AbilityDefinition ability in loadout.Available())
            {
                Cell cell = NewCell();
                cell.Ability = ability;
                cell.View.Show(ability.Icon, ability.PlaceholderColor, ability.ShortTag);
                cell.View.SetBadge(BadgeOf(cell));
            }
        }

        private Cell NewCell()
        {
            SlotView view = Instantiate(slotPrefab, grid.transform);
            view.SetSize(cellSize);
            var target = view.gameObject.AddComponent<Image>(); // mouse target
            target.color = Color.clear;
            var button = view.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None; // highlight drawn by the square (Update)
            var cell = new Cell { View = view, Button = button };
            button.onClick.AddListener(() => Confirm(cell));
            cells.Add(cell);
            return cell;
        }

        /// <summary>Where it's equipped: the button it's on now, or none.</summary>
        private Badge BadgeOf(Cell cell)
        {
            if (cell.Ability != null)
            {
                int slot = loadout != null ? loadout.SlotOf(cell.Ability) : -1;
                return slot >= 0 ? ButtonBadge.For(loadout.SlotAction(slot)) : Badge.None;
            }
            if (cell.Item is WeaponDefinition weapon)
                return weapons != null && weapons.Current == weapon ? ButtonBadge.For(PlayerControls.Find(player, null, "Player/Attack")) : Badge.None;
            if (consumable != null && consumable.Item == cell.Item) return ButtonBadge.For(consumable.Button);
            return Badge.None;
        }

        // ---------- Every frame: tab follows the stick, selection highlight, details, shortcut ----------

        private void Update()
        {
            if (!IsOpen) return;
            GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            for (int i = 0; i < tabButtons.Length; i++)
                if (tabButtons[i] != null && tabButtons[i].gameObject == selected && (Tab)i != tab) ShowTab((Tab)i);

            Cell current = cells.Find(c => c.Button.gameObject == selected);
            if (current != null) focusCell = null; // back on the grid
            foreach (Cell c in cells) c.View.SetHighlighted(c == current || c == focusCell);
            Describe(current ?? focusCell);
            if (current != null && UIRoot.Current != null && UIRoot.Current.Top == this) TryShortcut(current);
        }
    }
}
