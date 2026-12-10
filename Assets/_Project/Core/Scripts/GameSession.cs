using System;
using System.Collections.Generic;
using System.IO;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Enemies;
using GarlicGame.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace GarlicGame.Systems
{
    /// <summary>
    /// The one object that survives scene loads. Holds:
    ///   - bag, coins, quest log, story flags
    ///   - health and running buffs between scenes (buffs: .Buffs.cs, saved since v7), taken pickups
    ///   - arrival spot in the next scene
    ///   - world object states (by WorldId)
    ///   - weapon tiers (shared) and the lead player's weapon elements (.Weapons.cs, saved since v9)
    /// Self-creating. Wallet / PlayerInventory are thin views onto it.
    /// Save / Load: JSON in persistentDataPath, by Id via ContentCatalog. F5 saves, F9 loads.
    /// Writes go through SaveFileStore: temp file, swap, previous save kept as .bak.
    /// Not saved yet: enemies, arena waves, merchant stock.
    /// </summary>
    public partial class GameSession : MonoBehaviour, IQuestFacts
    {
        public const int DefaultInventoryCapacity = 20;
        private const string SaveFileName = "save_slot1.json";

        private static GameSession instance;

        [Header("Debug Keys")]
        [SerializeField] private Key saveKey = Key.F5;
        [SerializeField] private Key loadKey = Key.F9;
        [Tooltip("Note display time ('Saved.', 'Quest complete').")]
        [SerializeField, Min(0.1f)] private float noticeDuration = 2.5f;

        private InventoryModel inventory;
        private readonly HashSet<string> flags = new HashSet<string>();
        private readonly HashSet<string> collectedPickups = new HashSet<string>();
        private readonly Dictionary<string, int> worldStates = new Dictionary<string, int>();

        // Next scene's arrival spot; cleared on load.
        private string pendingEntryId;
        private Vector2? pendingPosition;
        // Current scene's arrival spot, for restarts.
        private Vector2? lastArrival;

        /// <summary>The session, created on first use.</summary>
        public static GameSession Instance
        {
            get { EnsureExists(); return instance; }
        }

        /// <summary>Session or null; never creates one.</summary>
        public static GameSession Current => instance;

        public QuestLog Quests { get; private set; }
        public int Coins { get; private set; }
        public event Action CoinsChanged;
        public event Action FlagsChanged;

        /// <summary>Carried health. -1 = full.</summary>
        public float PlayerHealth { get; private set; } = -1f;

        /// <summary>Starting kit handed out; never twice.</summary>
        public bool StartingItemsGiven { get; set; }
        public bool StartingCoinsGiven { get; set; }
        public bool StartingWeaponsGiven { get; set; }

        /// <summary>Lead player's weapon in hand (item Id). Empty = PlayerWeapons picks.</summary>
        public string EquippedWeaponId { get; set; } = "";

        /// <summary>Lead player's ability slots (AbilityDefinition Ids, "" = empty). Empty list = starting loadout.</summary>
        public List<string> LoadoutAbilityIds { get; } = new List<string>();

        /// <summary>Lead player's consumable slot (item Id). "" = none.</summary>
        public string ConsumableItemId { get; set; } = "";

        public static string SavePath => Path.Combine(Application.persistentDataPath, SaveFileName);
        public bool HasSave => SaveFileStore.Exists(SavePath);

        // Reset statics each Play (domain reload may be off).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        // Exists from the first frame.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateOnLoad() => EnsureExists();

        private static void EnsureExists()
        {
            if (instance != null) return;
            var go = new GameObject("[GameSession]");
            DontDestroyOnLoad(go);
            go.AddComponent<GameSession>(); // Awake sets `instance`
        }

        private void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            Quests = new QuestLog(() => inventory, HasFlag) { Facts = this };
            Quests.QuestCompleted += GiveRewards;
            Quests.QuestResolved += GiveOutcomeRewards;
            EnemyBase.AnyDefeated += Quests.ReportKill; // "Defeat N of this enemy type" objectives
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (instance == this) EnemyBase.AnyDefeated -= Quests.ReportKill;
            if (instance == this) instance = null;
        }

        // ---------- Player data ----------

        /// <summary>The bag, created on first use.</summary>
        public InventoryModel GetOrCreateInventory(int capacity)
        {
            if (inventory == null)
            {
                inventory = new InventoryModel(capacity);
                inventory.Changed += () => Quests.ReportInventory();
            }
            return inventory;
        }

        public InventoryModel Inventory => GetOrCreateInventory(DefaultInventoryCapacity);

        public bool CanAfford(int amount) => amount <= Coins;

        /// <summary>Take money if enough. False = unchanged.</summary>
        public bool TrySpend(int amount)
        {
            if (amount < 0 || amount > Coins) return false;
            Coins -= amount;
            SafeEvent.Raise(CoinsChanged, this);
            return true;
        }

        public void AddCoins(int amount)
        {
            if (amount <= 0) return;
            Coins += amount;
            SafeEvent.Raise(CoinsChanged, this);
        }

        // ---------- Flags ----------

        public bool HasFlag(string flag) => !string.IsNullOrEmpty(flag) && flags.Contains(flag);

        /// <summary>Raise a story flag. Quests waiting on it advance. Idempotent.</summary>
        public void SetFlag(string flag)
        {
            if (string.IsNullOrEmpty(flag) || !flags.Add(flag)) return;
            Quests.ReportFlag(flag);
            SafeEvent.Raise(FlagsChanged, this);
        }

        // ---------- World state ----------

        /// <summary>Placed pickup fully taken. Key = "SceneName/pickupId".</summary>
        public void MarkPickupCollected(string key)
        {
            if (!string.IsNullOrEmpty(key)) collectedPickups.Add(key);
        }

        public bool IsPickupCollected(string key) => !string.IsNullOrEmpty(key) && collectedPickups.Contains(key);

        /// <summary>Remembered world object state, or `fallback`.</summary>
        public int GetWorldState(string key, int fallback = 0) =>
            !string.IsNullOrEmpty(key) && worldStates.TryGetValue(key, out int value) ? value : fallback;

        /// <summary>Remember a world object state. Kept across scenes and saved.</summary>
        public void SetWorldState(string key, int value)
        {
            if (!string.IsNullOrEmpty(key)) worldStates[key] = value;
        }

        // ---------- Moving between scenes ----------

        /// <summary>Go to a scene, arriving at SceneEntry `entryId` (empty = default).</summary>
        public void TravelTo(string sceneName, string entryId)
        {
            if (GameFlow.IsChangingScene) return; // a door is already taking us somewhere; keep its destination
            pendingEntryId = entryId;
            pendingPosition = null;
            GameFlow.LoadScene(sceneName);
        }

        /// <summary>Store live health before a scene change.</summary>
        public void CapturePlayerState()
        {
            if (CombatTarget.Lead == null || !CombatTarget.Lead.TryGetComponent(out Health health) || health.IsDead) return;
            PlayerHealth = health.Current >= health.Max ? -1f : health.Current; // "full" stays full even if Max changes
            CaptureBuffs(CombatTarget.Lead.gameObject);
        }

        /// <summary>Restart: arrival spot and health, or full if `fullHealth` (no hopeless low-health loops).</summary>
        public void PrepareRetry(bool fullHealth = false)
        {
            if (fullHealth) PlayerHealth = -1f;
            pendingEntryId = null;
            pendingPosition = lastArrival;
        }

        // After Awake / OnEnable, before Start: moved before the camera snaps.
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;

            Vector2? spot = pendingPosition;
            Vector2 facing = Vector2.zero;
            if (!spot.HasValue && !string.IsNullOrEmpty(pendingEntryId))
            {
                SceneEntry entry = SceneEntry.Find(pendingEntryId);
                if (entry != null) { spot = entry.transform.position; facing = entry.Facing; }
                else Debug.LogWarning($"Scene '{scene.name}' has no SceneEntry named '{pendingEntryId}'. The player starts at its default spot.");
            }
            pendingEntryId = null;
            pendingPosition = null;
            lastArrival = spot;

            if (CombatTarget.Lead == null) return; // menus have no player
            Transform player = CombatTarget.Lead.transform;

            if (PlayerHealth >= 0f && player.TryGetComponent(out Health health)) health.SetCurrent(PlayerHealth);
            RestoreBuffs(player.gameObject);

            if (spot.HasValue)
            {
                player.position = spot.Value;
                if (player.TryGetComponent(out Rigidbody2D body))
                {
                    body.position = spot.Value;
                    body.linearVelocity = Vector2.zero;
                }
                if (facing != Vector2.zero && player.TryGetComponent(out PlayerMovement movement)) movement.SetFacing(facing);
            }
        }

        // ---------- Quests ----------

        private void GiveRewards(QuestDefinition quest)
        {
            AddCoins(quest.RewardCoins);
            foreach (ItemReward reward in quest.RewardItems)
            {
                if (reward.Item == null) continue;
                int leftOver = Inventory.Add(reward.Item, Mathf.Max(1, reward.Count));
                if (leftOver > 0) Debug.LogWarning($"Bag full: {leftOver} x {reward.Item.DisplayName} from '{quest.Title}' were lost.");
            }
            ShowNotice($"Quest complete: {quest.Title}");
        }

        /// <summary>Apply an ending's coins, items and flag. Follow-up is the QuestLog's.</summary>
        private void GiveOutcomeRewards(QuestDefinition quest, QuestOutcome outcome)
        {
            if (outcome == null) return;
            AddCoins(outcome.RewardCoins);
            foreach (ItemReward reward in outcome.RewardItems)
            {
                if (reward.Item == null) continue;
                int leftOver = Inventory.Add(reward.Item, Mathf.Max(1, reward.Count));
                if (leftOver > 0) Debug.LogWarning($"Bag full: {leftOver} x {reward.Item.DisplayName} from '{quest.Title}' were lost.");
            }
            if (!string.IsNullOrEmpty(outcome.SetFlag)) SetFlag(outcome.SetFlag);
            if (!string.IsNullOrEmpty(outcome.Title)) ShowNotice($"{quest.Title}: {outcome.Title}");
        }

        // ---------- What quest conditions may ask (IQuestFacts) ----------

        public QuestStatus StatusOf(QuestDefinition quest) => Quests.StatusOf(quest);
        public string OutcomeOf(QuestDefinition quest) => Quests.OutcomeOf(quest);
        public int ItemCount(ItemDefinition item) => item != null && inventory != null ? inventory.CountOf(item) : 0;

        /// <summary>Reset to a fresh start (main menu).</summary>
        public void NewGame()
        {
            inventory?.Clear();
            inventory = null; // so the next player's Capacity applies
            Coins = 0;
            flags.Clear();
            collectedPickups.Clear();
            worldStates.Clear();
            Quests.Clear();
            PlayerHealth = -1f;
            pendingEntryId = null;
            pendingPosition = null;
            lastArrival = null;
            carriedBuffs.Clear();
            StartingItemsGiven = false;
            StartingCoinsGiven = false;
            StartingWeaponsGiven = false;
            EquippedWeaponId = "";
            LoadoutAbilityIds.Clear();
            ConsumableItemId = "";
            ClearWeaponProgress();
            SafeEvent.Raise(CoinsChanged, this);
            SafeEvent.Raise(FlagsChanged, this);
        }

        // ---------- Save / load ----------

        public bool Save()
        {
            CapturePlayerState();
            var data = new SaveData
            {
                SavedAtUtc = DateTime.UtcNow.ToString("o"),
                SceneName = SceneManager.GetActiveScene().name,
                Coins = Coins,
                StartingItemsGiven = StartingItemsGiven,
                StartingCoinsGiven = StartingCoinsGiven,
                InventoryCapacity = inventory != null ? inventory.Capacity : 0,
                ActiveQuests = Quests.ExportActive(),
                CompletedQuests = Quests.ExportCompleted(),
                QuestOutcomes = Quests.ExportOutcomes(),
                Flags = new List<string>(flags),
                PlayerHealth = PlayerHealth,
                CollectedPickups = new List<string>(collectedPickups),
                StartingWeaponsGiven = StartingWeaponsGiven,
                EquippedWeaponId = EquippedWeaponId,
                LoadoutAbilityIds = new List<string>(LoadoutAbilityIds),
                ConsumableItemId = ConsumableItemId,
                Buffs = ExportBuffs(),
            };
            ExportWeaponProgress(data);
            foreach (KeyValuePair<string, int> state in worldStates)
                data.WorldStates.Add(new WorldStateEntry { Key = state.Key, Value = state.Value });
            if (CombatTarget.Lead != null)
            {
                data.HasPlayerPosition = true;
                data.PlayerPosition = CombatTarget.Lead.transform.position;
            }
            if (inventory != null)
                foreach (ItemStack slot in inventory.Slots)
                    if (!slot.IsEmpty) data.Items.Add(new ItemEntry { ItemId = slot.Item.Id, Count = slot.Count });

            try
            {
                SaveFileStore.Write(SavePath, JsonUtility.ToJson(data, prettyPrint: true));
            }
            catch (Exception e)
            {
                Debug.LogError($"Save failed: {e.Message}");
                ShowNotice("Save failed (see console).");
                return false;
            }
            ShowNotice("Saved.");
            return true;
        }

        /// <summary>Load the save and reload its scene.</summary>
        public bool Load()
        {
            if (!HasSave) { ShowNotice("No save file."); return false; }

            SaveData data = SaveFileStore.Read(SavePath, JsonUtility.FromJson<SaveData>, out bool usedBackup, out string error);
            if (data == null)
            {
                Debug.LogError($"Load failed, backup too: {error}");
                ShowNotice("Load failed (see console).");
                return false;
            }
            if (usedBackup) Debug.LogWarning($"Save file unreadable ({error}). Loaded the previous save (backup) instead.");
            if (data.Version > SaveData.CurrentVersion)
                Debug.LogWarning($"Save file is version {data.Version}, newer than this build understands ({SaveData.CurrentVersion}). Loading what we can.");

            ContentCatalog catalog = ContentCatalog.Load(); // warns if missing; items/quests are then skipped

            NewGame();
            Coins = data.Coins;
            StartingItemsGiven = data.StartingItemsGiven;
            StartingCoinsGiven = data.StartingCoinsGiven;
            if (data.Flags != null) foreach (string flag in data.Flags) flags.Add(flag);

            // v1: no health, position or pickups.
            if (data.Version >= 2)
            {
                PlayerHealth = data.PlayerHealth;
                if (data.HasPlayerPosition) pendingPosition = data.PlayerPosition;
                if (data.CollectedPickups != null) foreach (string key in data.CollectedPickups) collectedPickups.Add(key);
            }
            // v2: no world states.
            if (data.Version >= 3 && data.WorldStates != null)
                foreach (WorldStateEntry state in data.WorldStates)
                    if (!string.IsNullOrEmpty(state.Key)) worldStates[state.Key] = state.Value;
            // v4 and older: weapons weren't items. Not given yet = handed out again, so nobody loads unarmed.
            if (data.Version >= 5)
            {
                StartingWeaponsGiven = data.StartingWeaponsGiven;
                EquippedWeaponId = data.EquippedWeaponId ?? "";
            }
            // v5 and older: no loadout saved = the starting one.
            if (data.Version >= 6 && data.LoadoutAbilityIds != null) LoadoutAbilityIds.AddRange(data.LoadoutAbilityIds);
            // v6 and older: no buffs saved.
            if (data.Version >= 7) ImportBuffs(data.Buffs, catalog);
            // v7 and older: no consumable slot (empty).
            if (data.Version >= 8) ConsumableItemId = data.ConsumableItemId ?? "";
            // v8 and older: every weapon tier 1, no elements (WeaponSaveRules).
            ImportWeaponProgress(data);

            InventoryModel bag = GetOrCreateInventory(data.InventoryCapacity > 0 ? data.InventoryCapacity : DefaultInventoryCapacity);
            if (catalog != null)
            {
                foreach (ItemEntry entry in data.Items)
                {
                    ItemDefinition item = catalog.FindItem(entry.ItemId);
                    if (item == null) { Debug.LogWarning($"Save refers to unknown item '{entry.ItemId}'. Skipped."); continue; }
                    int leftOver = bag.Add(item, entry.Count);
                    if (leftOver > 0) Debug.LogWarning($"Bag full on load: {leftOver} x {item.DisplayName} (of {entry.Count}) didn't fit and were lost.");
                }
                Quests.Import(data.ActiveQuests, data.CompletedQuests, catalog);
                // v4 added quest endings; older = no outcome.
                Quests.ImportOutcomes(data.Version >= 4 ? data.QuestOutcomes : null, catalog);
            }

            SafeEvent.Raise(CoinsChanged, this);
            SafeEvent.Raise(FlagsChanged, this);
            ShowNotice("Loaded.");

            // Don't keep player state, or the old health overwrites the loaded one.
            if (!string.IsNullOrEmpty(data.SceneName)) GameFlow.LoadScene(data.SceneName, keepPlayerState: false);
            return true;
        }

        public void DeleteSave()
        {
            SaveFileStore.Delete(SavePath);
        }

        // ---------- Debug ----------

        private void Update()
        {
            if (Keyboard.current == null) return;
            if (!DebugTools.Allowed) return; // quick save / load keys are a testing tool
            if (saveKey != Key.None && Keyboard.current[saveKey].wasPressedThisFrame) Save();
            if (loadKey != Key.None && Keyboard.current[loadKey].wasPressedThisFrame) Load();
        }

        /// <summary>A short message for the player ("Saved.", "Quest complete: ..."): text, real seconds to show.</summary>
        public static event Action<string, float> NoticeShown;

        public void ShowNotice(string text)
        {
            GameLog.Write(LogCategory.State, $"Notice: {text}", this);
            SafeEvent.Raise(NoticeShown, text, noticeDuration, this);
        }
    }
}
