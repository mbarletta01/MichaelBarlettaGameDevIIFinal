using System;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>Player's bag component. The InventoryModel lives in GameSession; this points at it and hands out the starting kit once.</summary>
    public class PlayerInventory : MonoBehaviour
    {
        [Serializable]
        public struct StartingItem
        {
            public ItemDefinition Item;
            [Min(1)] public int Count;
        }

        [Tooltip("Stack slots. Only used when the bag is first created.")]
        [SerializeField, Min(1)] private int capacity = GameSession.DefaultInventoryCapacity;

        [Tooltip("Starting kit. Once per session.")]
        [SerializeField] private StartingItem[] startingItems = Array.Empty<StartingItem>();

        /// <summary>The inventory.</summary>
        public InventoryModel Items => GameSession.Instance.GetOrCreateInventory(capacity);

        private void Awake()
        {
            GameSession session = GameSession.Instance;
            if (session.StartingItemsGiven) return;
            session.StartingItemsGiven = true;

            foreach (StartingItem entry in startingItems)
                if (entry.Item != null) Items.Add(entry.Item, Mathf.Max(1, entry.Count));
        }
    }
}
