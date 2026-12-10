using System;
using System.Collections.Generic;
using System.Text;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Systems;
using GarlicGame.Weapons;
using UnityEngine;
using UnityEngine.Serialization;

namespace GarlicGame.Player
{
    /// <summary>
    /// The one weapon in hand. Weapons are items: owning one = it's in the bag. Change it with Equip in the bag
    /// (no quick switching). Starting Weapons go in the bag once per new game.
    /// The lead player's choice is saved (GameSession.EquippedWeaponId); other players keep theirs per session.
    /// Tier (shared, GameSession) and this player's element per weapon: .Upgrades.cs.
    /// </summary>
    [RequireComponent(typeof(PlayerStateController))]
    public partial class PlayerWeapons : MonoBehaviour, IWeaponHolder, IDebugInfo
    {
        [Tooltip("Put in the bag once per new game. Later: found in the world instead.")]
        [FormerlySerializedAs("carried")]
        [SerializeField] private WeaponDefinition[] startingWeapons = Array.Empty<WeaponDefinition>();
        [Tooltip("In hand at the start of a new game. Empty = the first one owned.")]
        [SerializeField] private WeaponDefinition startingEquipped;
        [Tooltip("Take a weapon in hand the moment it's picked up.")]
        [SerializeField] private bool equipFoundWeapons = true;

        private PlayerStateController state;
        private InventoryModel bag;
        private WeaponDefinition waitingToEquip; // found mid-action: equip once free

        /// <summary>Weapon in hand (null if none owned).</summary>
        public WeaponDefinition Current { get; private set; }

        /// <summary>Weapon in hand changed. For views and the HUD.</summary>
        public event Action<WeaponDefinition> Changed;

        /// <summary>This player picked up a weapon in the world. For notices.</summary>
        public event Action<WeaponDefinition> Found;

        private bool IsLead => CombatTarget.Lead != null && CombatTarget.Lead.gameObject == gameObject;

        private void Awake() => state = GetComponent<PlayerStateController>();

        // Start, not Awake: the bag's starting kit (PlayerInventory.Awake) must be in first.
        private void Start()
        {
            GameSession session = GameSession.Instance;
            bag = session.Inventory;
            GiveStartingWeapons(session);

            List<WeaponDefinition> owned = WeaponLoadoutRules.Owned(bag.Slots);
            WeaponDefinition first = WeaponLoadoutRules.Choose(owned, IsLead ? session.EquippedWeaponId : null, startingEquipped);
            SetCurrent(first, first != null ? "start" : null);
            if (first == null) GameLog.Write(LogCategory.State, "Weapon: none owned, attacks off", this);
            if (IsLead) LoadSavedElements(session);

            bag.Changed += OnBagChanged;
            ItemPickup.AnyTaken += OnPickupTaken;
        }

        private void OnDestroy()
        {
            if (bag != null) bag.Changed -= OnBagChanged;
            ItemPickup.AnyTaken -= OnPickupTaken;
        }

        private void Update()
        {
            CheckDebugKeys();
            if (waitingToEquip == null || state.Current != PlayerState.Normal) return;
            WeaponDefinition weapon = waitingToEquip;
            waitingToEquip = null;
            if (weapon != Current) SetCurrent(weapon, "just found");
        }

        // Found in the world by this player: announce, and take it in hand once free to act.
        private void OnPickupTaken(ItemDefinition item, IInteractor taker)
        {
            if (!(item is WeaponDefinition weapon) || taker?.GameObject != gameObject) return;
            GameLog.Write(LogCategory.State, $"Weapon: found {weapon.DisplayName}", this);
            SafeEvent.Raise(Found, weapon, this);
            if (equipFoundWeapons) waitingToEquip = weapon;
        }

        /// <summary>Take an owned weapon in hand. Only while free to act.</summary>
        public bool Equip(WeaponDefinition weapon)
        {
            if (weapon == null) return false;
            if (weapon == Current) return true;
            if (!WeaponLoadoutRules.Contains(WeaponLoadoutRules.Owned(bag?.Slots), weapon))
            {
                GameLog.Write(LogCategory.State, $"Weapon: can't equip {weapon.DisplayName}, not in the bag", this);
                return false;
            }
            if (state.Current != PlayerState.Normal)
            {
                GameLog.Write(LogCategory.State, $"Weapon: can't equip {weapon.DisplayName} while {state.Current}", this);
                return false;
            }
            SetCurrent(weapon, "equipped from the bag");
            return true;
        }

        private void GiveStartingWeapons(GameSession session)
        {
            if (session.StartingWeaponsGiven) return;
            session.StartingWeaponsGiven = true;
            foreach (WeaponDefinition weapon in startingWeapons)
                if (weapon != null && !bag.Has(weapon)) bag.Add(weapon, 1);
        }

        // Weapon in hand left the bag (shouldn't happen: weapons can't be dropped or sold): hold another.
        private void OnBagChanged()
        {
            List<WeaponDefinition> owned = WeaponLoadoutRules.Owned(bag.Slots);
            if (Current != null && WeaponLoadoutRules.Contains(owned, Current)) return;
            if (Current == null && owned.Count == 0) return;
            SetCurrent(WeaponLoadoutRules.Choose(owned, null, startingEquipped), "previous weapon left the bag");
        }

        private void SetCurrent(WeaponDefinition weapon, string why)
        {
            Current = weapon;
            if (IsLead && GameSession.Current != null) GameSession.Current.EquippedWeaponId = weapon != null ? weapon.Id : "";
            if (why != null) GameLog.Write(LogCategory.State, $"Weapon: {(weapon != null ? weapon.DisplayName : "none")} in hand ({why})", this);
            SafeEvent.Raise(Changed, weapon, this);
        }

        public string DebugTitle => "Weapon";

        private static string LightStepNames(WeaponDefinition weapon)
        {
            if (weapon.LightSteps.Count == 0) return "-";
            var names = new StringBuilder();
            for (int i = 0; i < weapon.LightSteps.Count; i++)
            {
                if (i > 0) names.Append(" > ");
                names.Append(weapon.LightSteps[i] != null ? weapon.LightSteps[i].name : "(empty)");
            }
            return names.ToString();
        }

        public void AppendDebugInfo(StringBuilder into)
        {
            WeaponDefinition weapon = Current;
            into.Append("in hand: ").Append(weapon != null ? weapon.DisplayName : "-")
                .Append("   owned: ").Append(WeaponLoadoutRules.Owned(bag?.Slots).Count).AppendLine("   (Equip in the bag)");
            if (weapon == null) return;
            into.Append("light steps: ").Append(LightStepNames(weapon))
                .Append("   heavy: ").AppendLine(weapon.HeavyAttack != null ? weapon.HeavyAttack.name : "-");
            AppendUpgradeInfo(into, weapon);
        }
    }
}
