using System;
using System.Collections.Generic;
using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>What something drops when broken / defeated: maybe coins, maybe items, maybe a heart. Rolled by LootRules.</summary>
    [CreateAssetMenu(fileName = "Loot", menuName = "GarlicGame/Items/Loot Table")]
    public class LootTable : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public ItemDefinition Item;
            [Min(1)] public int Count;
            [Tooltip("0..1. Each entry rolls on its own.")]
            [Range(0f, 1f)] public float Chance;
        }

        [Header("Coins")]
        [Tooltip("Chance any coins drop (0..1).")]
        [SerializeField, Range(0f, 1f)] private float coinChance = 0.5f;
        [Tooltip("Coins when they drop: random in this range. Split into pieces by LootSettings.")]
        [SerializeField] private Vector2Int coinRange = new Vector2Int(1, 3);

        [Header("Items")]
        [SerializeField] private List<Entry> items = new List<Entry>();

        [Header("Heart")]
        [Tooltip("Chance a heal-on-touch heart drops (0..1). 0 = off.")]
        [SerializeField, Range(0f, 1f)] private float heartChance;

        public float CoinChance => coinChance;
        public Vector2Int CoinRange => coinRange;
        public IReadOnlyList<Entry> Items => items;
        public float HeartChance => heartChance;
    }
}
