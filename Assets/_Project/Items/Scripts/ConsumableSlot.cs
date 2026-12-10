using System;
using System.Text;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GarlicGame.Systems
{
    /// <summary>
    /// The Consumable button (RT / Left Shift): one assigned item (set in the bag), used with one press through the
    /// same path as the bag's Use (ItemUse). Count = how many are in the bag; at 0 it stays assigned and dims.
    /// The lead player's item is saved (GameSession.ConsumableItemId, save v8). Rules: ConsumableSlotRules.
    /// </summary>
    public class ConsumableSlot : MonoBehaviour, IDebugInfo
    {
        [Tooltip("Button. Empty = Player/Consumable.")]
        [SerializeField] private InputActionReference consumableAction;

        private InputAction button;
        private PlayerInventory inventory;
        private IInteractor user;
        private PlayerStateController state;

        /// <summary>Assigned item, or null.</summary>
        public ItemDefinition Item { get; private set; }
        public InputAction Button => button;
        public InventoryModel Bag => inventory != null ? inventory.Items : null;
        public int Count => Item != null && Bag != null ? Bag.CountOf(Item) : 0;
        public ConsumableSlotRules.Look Look => ConsumableSlotRules.LookFor(Item != null, Count);

        /// <summary>Assigned item changed. For the HUD and the bag.</summary>
        public event Action Changed;
        /// <summary>One was used from the button.</summary>
        public event Action<ItemDefinition> Used;

        private bool IsLead => CombatTarget.Lead != null && CombatTarget.Lead.gameObject == gameObject;

        /// <summary>Can this item go on the button (used and used up)?</summary>
        public static bool CanHold(ItemDefinition item) =>
            item != null && ConsumableSlotRules.CanAssign(item.CanUse, item.UsedUpOnUse);

        private void Awake()
        {
            button = PlayerControls.Find(this, consumableAction, "Player/Consumable");
            if (button == null) Debug.LogError($"{nameof(ConsumableSlot)}: no Player/Consumable action found.", this);
            inventory = GetComponent<PlayerInventory>();
            user = GetComponent<IInteractor>();
            state = GetComponent<PlayerStateController>();
        }

        private void OnEnable() => button?.Enable();

        // Start: CombatTarget.Lead is known by now.
        private void Start()
        {
            if (!IsLead || string.IsNullOrEmpty(GameSession.Instance.ConsumableItemId)) return;
            ContentCatalog catalog = ContentCatalog.Load();
            ItemDefinition saved = catalog != null ? catalog.FindItem(GameSession.Instance.ConsumableItemId) : null;
            if (!CanHold(saved))
            {
                GameLog.Write(LogCategory.State, "Consumable: saved item unknown or not usable, slot left empty", this);
                return;
            }
            Item = saved;
            GameLog.Write(LogCategory.State, $"Consumable: {Item.DisplayName} (saved), {Count} in the bag", this);
            SafeEvent.Raise(Changed, this);
        }

        private void Update()
        {
            if (button != null && button.WasPressedThisFrame()) Press();
        }

        /// <summary>Put `item` on the button (null = clear). False if it can't go there.</summary>
        public bool Assign(ItemDefinition item)
        {
            if (item != null && !CanHold(item)) return false;
            Item = item;
            if (IsLead) GameSession.Instance.ConsumableItemId = item != null ? item.Id : "";
            GameLog.Write(LogCategory.State, item != null ? $"Consumable: set to {item.DisplayName} ({Count} in the bag)"
                : "Consumable: cleared", this);
            SafeEvent.Raise(Changed, this);
            return true;
        }

        private void Press()
        {
            // Menus switch the button off; death, talking and pause aren't times to drink.
            if (HitStop.IsPaused || (state != null && (state.Current == PlayerState.Dead || state.Current == PlayerState.Interacting)))
                return;
            if (!ConsumableSlotRules.PressUses(Item != null, Count))
            {
                GameLog.Write(LogCategory.State, Item == null ? "Consumable: pressed, nothing set (bag: Set as consumable)"
                    : $"Consumable: pressed, no {Item.DisplayName} left", this);
                return;
            }
            ItemDefinition item = Item;
            if (ItemUse.Use(item, Bag, user, -1, this) == ItemUse.Result.Used) SafeEvent.Raise(Used, item, this);
        }

        public string DebugTitle => "Consumable";

        public void AppendDebugInfo(StringBuilder into)
        {
            into.Append("item: ").Append(Item != null ? Item.DisplayName : "none").Append("   in bag: ").AppendLine(Count.ToString());
            into.Append("button: ").AppendLine(button != null ? button.GetBindingDisplayString() : "-");
        }
    }
}
