using System;
using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>
    /// Shop rules. Interact opens it; player locked while open.
    /// Buy = BaseValue x Buy Markup; sell = BaseValue x Sell Fraction. Draws nothing: the canvas ShopScreen shows it.
    /// </summary>
    public class MerchantShop : NpcBase
    {
        /// <summary>A shop opened (the UI shows it).</summary>
        public static event Action<MerchantShop> AnyOpened;

        /// <summary>A shop closed.</summary>
        public static event Action<MerchantShop> AnyClosed;

        /// <summary>One line in the shop list.</summary>
        [Serializable]
        public struct StockEntry
        {
            public ItemDefinition Item;
            [Tooltip("How many are for sale. -1 = never runs out.")]
            public int Quantity;
        }

        [SerializeField] private StockEntry[] stock = Array.Empty<StockEntry>();

        [Tooltip("What you pay, as a multiple of the item base value.")]
        [SerializeField, Min(0.1f)] private float buyMarkup = 1.25f;

        [Tooltip("Sell payout (fraction of base value).")]
        [SerializeField, Range(0f, 1f)] private float sellFraction = 0.5f;

        private bool open;
        private IInteractor customer;
        private string message = ""; // last trade result, shown at the bottom of the window

        /// <summary>Current stock (read-only).</summary>
        public IReadOnlyList<StockEntry> Stock => stock;

        /// <summary>Who is shopping, while open.</summary>
        public IInteractor Customer => customer;

        /// <summary>Last trade result ("Not enough coins.").</summary>
        public string Message => message;

        public override bool IsBusy => open;

        private void Reset() => SetDefaults("Merchant", "Trade");

        public override void Interact(IInteractor interactor)
        {
            if (open) { Close(); return; }
            // Shopper needs a bag and a purse.
            if (interactor?.Inventory == null || interactor.Wallet == null) return;
            open = true;
            customer = interactor;
            message = "";
            SafeEvent.Raise(AnyOpened, this, this);
        }

        public override void CancelInteraction() => Close();

        /// <summary>Leave the shop (the UI's Back).</summary>
        public void Close()
        {
            if (!open) return;
            open = false;
            customer = null;
            SafeEvent.Raise(AnyClosed, this, this);
        }

        private void OnDisable() => Close();

        public int BuyPrice(ItemDefinition item) => Mathf.Max(1, Mathf.RoundToInt(item.BaseValue * buyMarkup));
        public int SellPrice(ItemDefinition item) => Mathf.Max(1, Mathf.RoundToInt(item.BaseValue * sellFraction));

        /// <summary>Sell one line to the customer. Fails on no money, room or stock. Public for a future UI.</summary>
        public void SellToCustomer(int stockIndex)
        {
            if (stockIndex < 0 || stockIndex >= stock.Length || customer == null) return;

            StockEntry entry = stock[stockIndex];
            if (entry.Item == null || entry.Quantity == 0) { message = "Out of stock."; return; }

            int price = BuyPrice(entry.Item);
            if (!customer.Wallet.CanAfford(price)) { message = "Not enough coins."; return; }
            if (!customer.Inventory.HasRoomFor(entry.Item, 1)) { message = "No room for that."; return; }

            customer.Wallet.TrySpend(price);
            customer.Inventory.Add(entry.Item, 1);
            if (entry.Quantity > 0)
            {
                entry.Quantity--;
                stock[stockIndex] = entry;
            }
            message = $"Bought {entry.Item.DisplayName} for {price}.";
        }

        /// <summary>Buy one item from the customer.</summary>
        public void BuyFromCustomer(ItemDefinition item)
        {
            if (customer == null) return;
            if (item == null || !item.CanBeTraded) { message = "I cannot take that."; return; }
            if (!customer.Inventory.Remove(item, 1)) return;

            int price = SellPrice(item);
            customer.Wallet.Add(price);
            message = $"Sold {item.DisplayName} for {price}.";
        }
    }
}
