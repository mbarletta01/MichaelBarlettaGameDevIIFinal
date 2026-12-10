using System;
using System.Collections.Generic;
using System.Text;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Systems;
using GarlicGame.Weapons;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GarlicGame.Player
{
    // PlayerWeapons, UPGRADES: what the weapon in hand adds to its hits.
    //   tier     shared by the group (GameSession); every player's sword is the same tier
    //   element  this player's own choice per weapon; the lead player's is saved (v9), others keep theirs per session
    public partial class PlayerWeapons
    {
        [Header("Debug")]
        [Tooltip("Debug key: next owned element on the weapon in hand of player 2+ (the lead's when alone).")]
        [SerializeField] private Key debugCycleElementKey = Key.F7;

        private readonly WeaponElementChoices elements = new WeaponElementChoices();

        /// <summary>This player's element on a weapon changed: (weapon, element or null). Views, HUD.</summary>
        public event Action<WeaponDefinition, ElementDefinition> ElementChanged;

        /// <summary>Tier of `weapon` (shared). 1 = not upgraded.</summary>
        public int TierOf(WeaponDefinition weapon) => GameSession.Instance.TierOf(weapon);
        public int CurrentTier => TierOf(Current);

        /// <summary>This player's element on `weapon`. Null = plain.</summary>
        public ElementDefinition ElementOf(WeaponDefinition weapon) => elements.Of(weapon);
        public ElementDefinition CurrentElement => ElementOf(Current);

        /// <summary>Elements in the bag (shared by the group).</summary>
        public List<ElementDefinition> OwnedElements() => WeaponElementRules.Owned(bag?.Slots);

        /// <summary>Tier multiplier + element of the weapon in hand, for the next move.</summary>
        public WeaponHitBonus CurrentBonus =>
            Current != null ? new WeaponHitBonus(Current.DamageMultiplierAt(CurrentTier), CurrentElement) : WeaponHitBonus.None;

        /// <summary>Set an owned element on an owned weapon (null = plain). Any time, any weapon. False = not allowed.</summary>
        public bool SetElement(WeaponDefinition weapon, ElementDefinition element)
        {
            if (weapon == null) return false;
            if (!WeaponLoadoutRules.Contains(WeaponLoadoutRules.Owned(bag?.Slots), weapon))
            {
                GameLog.Write(LogCategory.State, $"Element: can't change {weapon.DisplayName}, not in the bag", this);
                return false;
            }
            if (!WeaponElementRules.CanSet(OwnedElements(), element))
            {
                GameLog.Write(LogCategory.State, $"Element: {element.DisplayName} isn't owned", this);
                return false;
            }
            if (!elements.Set(weapon, element)) return true;

            if (IsLead && GameSession.Current != null) GameSession.Current.SetLeadElement(weapon, element);
            GameLog.Write(LogCategory.State, $"Element: {name} set {(element != null ? element.DisplayName : "none")} on " +
                $"{weapon.NameAt(TierOf(weapon))}{(weapon == Current ? " (in hand)" : "")}", this);
            SafeEvent.Raise(ElementChanged, weapon, element, this);
            return true;
        }

        /// <summary>Lead player: elements saved per weapon. Only owned weapons and elements come back.</summary>
        private void LoadSavedElements(GameSession session)
        {
            List<ElementDefinition> owned = OwnedElements();
            foreach (WeaponDefinition weapon in WeaponLoadoutRules.Owned(bag.Slots))
            {
                string id = session.LeadElementIdOf(weapon);
                if (string.IsNullOrEmpty(id)) continue;
                ElementDefinition element = owned.Find(e => e.Id == id);
                if (element != null) elements.Set(weapon, element);
                else GameLog.Write(LogCategory.State, $"Element: saved element on {weapon.DisplayName} isn't owned, left plain", this);
            }
        }

        // Debug: give player 2 a different element than the lead (no per-player bag yet).
        private void CheckDebugKeys()
        {
            if (!DebugTools.Allowed || Keyboard.current == null || debugCycleElementKey == Key.None) return;
            if (!Keyboard.current[debugCycleElementKey].wasPressedThisFrame || Current == null) return;
            bool mine = CombatTarget.Players.Count > 1 ? !IsLead : IsLead;
            if (!mine) return;
            SetElement(Current, WeaponElementRules.Next(OwnedElements(), CurrentElement));
        }

        private void AppendUpgradeInfo(StringBuilder into, WeaponDefinition weapon)
        {
            int tier = TierOf(weapon);
            ElementDefinition element = ElementOf(weapon);
            into.Append("tier: ").Append(tier).Append('/').Append(weapon.TierCount)
                .Append(" (").Append(weapon.NameAt(tier)).Append(", x").Append(weapon.DamageMultiplierAt(tier).ToString("0.##"))
                .Append(" damage)   element: ").AppendLine(element != null ? element.DisplayName : "none");
            if (element != null)
                into.Append("  hits carry: ").Append(element.DamageType != null ? element.DamageType.name : "untyped")
                    .Append(" + ").AppendLine(element.OnHitDamageOverTime != null ? element.OnHitDamageOverTime.name : "no status");
            into.Append("  owned elements: ").Append(OwnedElements().Count)
                .Append("   (").Append(debugCycleElementKey).AppendLine(": cycle player 2's)");
        }
    }
}
