using System;
using System.Collections.Generic;
using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>
    /// Save file contents. Plain data; items and quests by Id.
    /// Bump Version on any field change and handle the old one in GameSession.Load.
    ///   1: bag, coins, quests, flags
    ///   2: + health, position, collected pickups
    ///   3: + world states (WorldId)
    ///   4: + quest outcomes
    ///   5: + weapons are items: starting weapons given, weapon in hand
    ///   6: + ability loadout (slot ability Ids, lead player)
    ///   7: + running buffs (BuffDefinition Id + time left, lead player)
    ///   8: + consumable slot (ItemDefinition Id, lead player)
    ///   9: + weapon tiers (shared by the group), element per weapon (lead player)
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 9;

        public int Version = CurrentVersion;
        public string SavedAtUtc = "";
        public string SceneName = "";

        public int Coins;
        public bool StartingItemsGiven;
        public bool StartingCoinsGiven;
        public int InventoryCapacity;
        public List<ItemEntry> Items = new List<ItemEntry>();

        public List<QuestProgressEntry> ActiveQuests = new List<QuestProgressEntry>();
        public List<string> CompletedQuests = new List<string>();
        public List<string> Flags = new List<string>();

        // Version 2
        public float PlayerHealth = -1f;   // -1 = full
        public bool HasPlayerPosition;
        public Vector2 PlayerPosition;
        public List<string> CollectedPickups = new List<string>(); // "SceneName/pickupId"

        // Version 3
        public List<WorldStateEntry> WorldStates = new List<WorldStateEntry>();

        // Version 4
        public List<QuestOutcomeEntry> QuestOutcomes = new List<QuestOutcomeEntry>();

        // Version 5
        public bool StartingWeaponsGiven;
        public string EquippedWeaponId = ""; // WeaponDefinition (item) Id, lead player

        // Version 6
        public List<string> LoadoutAbilityIds = new List<string>(); // AbilityDefinition Ids by slot, "" = empty slot

        // Version 7
        public List<BuffEntry> Buffs = new List<BuffEntry>(); // lead player's running buffs

        // Version 8
        public string ConsumableItemId = ""; // item on the Consumable button, lead player. "" = none

        // Version 9
        public List<WeaponTierEntry> WeaponTiers = new List<WeaponTierEntry>();       // shared; missing = tier 1
        public List<WeaponElementEntry> WeaponElements = new List<WeaponElementEntry>(); // lead player; missing = plain
    }

    /// <summary>A weapon's upgrade tier (1-based). Shared by every player.</summary>
    [Serializable]
    public struct WeaponTierEntry
    {
        public string WeaponId;
        public int Tier;
    }

    /// <summary>The element set on a weapon (ElementDefinition Id). Lead player's.</summary>
    [Serializable]
    public struct WeaponElementEntry
    {
        public string WeaponId;
        public string ElementId;
    }

    /// <summary>Completed quest Id + outcome Id.</summary>
    [Serializable]
    public struct QuestOutcomeEntry
    {
        public string QuestId;
        public string OutcomeId;
    }

    /// <summary>World object: WorldId key ("SceneName/id") + state.</summary>
    [Serializable]
    public struct WorldStateEntry
    {
        public string Key;
        public int Value;
    }

    /// <summary>A running buff: BuffDefinition Id + seconds left.</summary>
    [Serializable]
    public struct BuffEntry
    {
        public string BuffId;
        public float TimeLeft;
    }

    [Serializable]
    public struct ItemEntry
    {
        public string ItemId; // ItemDefinition Id (older saves: asset file name)
        public int Count;
    }

    [Serializable]
    public class QuestProgressEntry
    {
        public string QuestId;  // QuestDefinition Id (older saves: asset file name)
        public int[] Progress;  // one number per objective, in the quest's order
    }
}
