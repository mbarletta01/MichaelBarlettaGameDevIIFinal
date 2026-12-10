using System.Collections.Generic;
using GarlicGame.Data;
using GarlicGame.Systems;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GarlicGame.UI
{
    /// <summary>
    /// The shop window: stock with Buy, your bag with Sell, coins, the last trade's message. Opens when a
    /// MerchantShop opens; Back leaves the shop. Rules and prices stay in MerchantShop. Pauses the game.
    /// </summary>
    public class ShopScreen : UIScreen
    {
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text coinsLabel;
        [SerializeField] private TMP_Text message;
        [SerializeField] private Transform rows;
        [SerializeField] private UIButtonRow rowPrefab;
        [SerializeField] private TMP_Text sectionLabelPrefab;

        private readonly List<GameObject> built = new List<GameObject>();
        private readonly List<Selectable> buttons = new List<Selectable>();
        private MerchantShop shop;
        private int selectAfterRebuild;

        public override Selectable FirstSelected =>
            buttons.Count > 0 ? buttons[Mathf.Clamp(selectAfterRebuild, 0, buttons.Count - 1)] : null;

        private void OnEnable()
        {
            MerchantShop.AnyOpened += OnShopOpened;
            MerchantShop.AnyClosed += OnShopClosed;
        }

        private void OnDisable()
        {
            MerchantShop.AnyOpened -= OnShopOpened;
            MerchantShop.AnyClosed -= OnShopClosed;
        }

        private void OnShopOpened(MerchantShop opened)
        {
            shop = opened;
            selectAfterRebuild = 0;
            Open();
        }

        private void OnShopClosed(MerchantShop closed)
        {
            if (closed == shop && IsOpen) Close();
        }

        public override void OnOpened() => Rebuild();

        // Leaving by Back or Pause closes the shop too.
        public override void OnClosed()
        {
            MerchantShop leaving = shop;
            shop = null;
            if (leaving != null && leaving.IsBusy) leaving.Close();
        }

        private void Rebuild()
        {
            foreach (GameObject go in built) Destroy(go);
            built.Clear();
            buttons.Clear();
            if (shop == null || shop.Customer == null) return;

            title.text = shop.DisplayName;
            coinsLabel.text = $"Coins  {shop.Customer.Wallet.Coins}";
            message.text = shop.Message;

            Section("For sale");
            for (int i = 0; i < shop.Stock.Count; i++)
            {
                MerchantShop.StockEntry entry = shop.Stock[i];
                if (entry.Item == null) continue;
                int index = i;
                string left = entry.Quantity < 0 ? "" : $"  x{entry.Quantity}";
                Row($"{entry.Item.DisplayName}{left}", $"Buy  {shop.BuyPrice(entry.Item)}", () => shop.SellToCustomer(index));
            }

            Section("Your bag");
            IReadOnlyList<ItemStack> slots = shop.Customer.Inventory.Slots;
            foreach (ItemStack slot in slots)
            {
                if (slot.IsEmpty || !slot.Item.CanBeTraded) continue;
                ItemDefinition item = slot.Item;
                Row($"{item.DisplayName}  x{slot.Count}", $"Sell  {shop.SellPrice(item)}", () => shop.BuyFromCustomer(item));
            }

            UINav.Chain(buttons);
            UIRoot.Select(FirstSelected);
        }

        private void Section(string text)
        {
            TMP_Text label = Instantiate(sectionLabelPrefab, rows);
            label.text = text;
            built.Add(label.gameObject);
        }

        private void Row(string label, string action, System.Action trade)
        {
            UIButtonRow row = Instantiate(rowPrefab, rows);
            int position = buttons.Count;
            row.Bind(label, () => action, () =>
            {
                trade();
                selectAfterRebuild = position; // stay on the same line after the list changes
                Rebuild();
            });
            built.Add(row.gameObject);
            buttons.Add(row.Button);
        }
    }
}
