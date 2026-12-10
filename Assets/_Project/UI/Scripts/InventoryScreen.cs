using GarlicGame.Combat;
using GarlicGame.Player;
using GarlicGame.Weapons;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GarlicGame.Systems
{
    /// <summary>Placeholder IMGUI inventory: view, use / equip, drop. Rules stay in InventoryModel.</summary>
    [RequireComponent(typeof(PlayerInventory))]
    public class InventoryScreen : MonoBehaviour
    {
        [SerializeField] private Key toggleKey = Key.Tab;
        [SerializeField] private bool startOpen;

        [Tooltip("Drop distance in front of the player (tiles).")]
        [SerializeField, Min(0f)] private float dropDistance = 0.8f;

        [Header("Dropped item placeholder look")]
        [SerializeField] private Sprite dropSprite;
        [SerializeField] private Material dropMaterial;
        [SerializeField] private Color dropColor = new Color(1f, 0.85f, 0.3f);
        [SerializeField, Min(0.05f)] private float dropSize = 0.4f;

        private PlayerInventory inventory;
        private Wallet wallet;
        private IInteractor user; // who items are used on (the player, via PlayerInteractor)
        private PlayerMovement movement;
        private PlayerStateController state;
        private IWeaponHolder weapons; // marks the weapon in hand
        private bool open;

        private void Awake()
        {
            inventory = GetComponent<PlayerInventory>();
            wallet = GetComponent<Wallet>();
            user = GetComponent<IInteractor>();
            movement = GetComponent<PlayerMovement>();
            state = GetComponent<PlayerStateController>();
            weapons = GetComponent<IWeaponHolder>();
            open = startOpen;
        }

        private void Update()
        {
            if (Keyboard.current == null || toggleKey == Key.None) return;
            if (Keyboard.current[toggleKey].wasPressedThisFrame) open = !open;

            // Shop / dialogue open: no stacked windows.
            if (state != null && state.Current == PlayerState.Interacting) open = false;
        }

        private void OnGUI()
        {
            if (!open) return;

            const float width = 380f, height = 300f;
            Rect screen = DebugGUI.ScreenArea;
            var area = new Rect(screen.x + 16f, screen.y + 80f, width, height);
            GUI.Box(area, GUIContent.none);
            GUILayout.BeginArea(new Rect(area.x + 12f, area.y + 10f, area.width - 24f, area.height - 20f));

            var items = inventory.Items;
            GUILayout.Label($"Bag  {items.Slots.Count}/{items.Capacity}" + (wallet != null ? $"          coins: {wallet.Coins}" : ""));
            GUILayout.Space(6f);

            if (items.Slots.Count == 0) GUILayout.Label("(empty)");

            // Act on buttons after layout: changing mid-draw breaks IMGUI passes.
            int useIndex = -1, dropIndex = -1;

            for (int i = 0; i < items.Slots.Count; i++)
            {
                ItemStack slot = items.Slots[i];
                if (slot.IsEmpty) continue;

                bool inHand = weapons != null && (object)slot.Item == weapons.Current;
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{slot.Item.DisplayName}  x{slot.Count}" + (inHand ? "  (in hand)" : ""), GUILayout.Width(180f));
                if (slot.Item.CanUse && !inHand && GUILayout.Button(slot.Item.UseLabel, GUILayout.Width(60f))) useIndex = i;
                if (slot.Item.CanBeTraded && GUILayout.Button("Drop", GUILayout.Width(60f))) dropIndex = i;
                GUILayout.EndHorizontal();
            }

            GUILayout.FlexibleSpace();
            GUILayout.Label($"[{toggleKey}] close");
            GUILayout.EndArea();

            if (useIndex >= 0) Use(useIndex, items.Slots[useIndex]);
            else if (dropIndex >= 0) Drop(dropIndex, items.Slots[dropIndex]);
        }

        private void Use(int slotIndex, ItemStack slot)
        {
            // Item decides what use means; remove one if it worked and is used up (equipment stays).
            if (slot.Item.TryUse(user) && slot.Item.UsedUpOnUse) inventory.Items.RemoveAt(slotIndex);
        }

        private void Drop(int slotIndex, ItemStack slot)
        {
            if (!inventory.Items.RemoveAt(slotIndex)) return;

            // Drop in front of the player (reversible).
            Vector2 where = (Vector2)transform.position +
                            (movement != null ? movement.Facing : Vector2.down) * dropDistance;

            ItemPickup.Spawn(slot.Item, 1, where, dropSprite, dropMaterial, dropSize, dropColor);
        }
    }
}
