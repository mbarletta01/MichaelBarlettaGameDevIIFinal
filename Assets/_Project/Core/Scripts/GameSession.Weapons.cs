using System;
using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Weapons;

namespace GarlicGame.Systems
{
    // GameSession, WEAPONS: upgrade tiers (shared by the whole group) and the lead player's element per weapon (save v9).
    // Other players keep their elements on their own PlayerWeapons for the session.
    public partial class GameSession
    {
        private Dictionary<string, int> weaponTiers = new Dictionary<string, int>();         // weapon Id -> tier
        private Dictionary<string, string> leadWeaponElements = new Dictionary<string, string>(); // weapon Id -> element Id

        /// <summary>A weapon's tier changed: (weapon, new tier). Shared: every player sees it.</summary>
        public event Action<WeaponDefinition, int> WeaponTierChanged;

        /// <summary>Tier of `weapon` (1 = not upgraded), clamped to what it has.</summary>
        public int TierOf(WeaponDefinition weapon)
        {
            if (weapon == null) return 1;
            int tier = weaponTiers.TryGetValue(weapon.Id, out int saved) ? saved : 1;
            return WeaponUpgradeRules.Clamp(tier, weapon.TierCount);
        }

        public void SetTier(WeaponDefinition weapon, int tier)
        {
            if (weapon == null) return;
            tier = WeaponUpgradeRules.Clamp(tier, weapon.TierCount);
            if (TierOf(weapon) == tier) return;
            weaponTiers[weapon.Id] = tier;
            SafeEvent.Raise(WeaponTierChanged, weapon, tier, this);
        }

        /// <summary>Lead player's saved element Id on `weapon`, or "".</summary>
        public string LeadElementIdOf(WeaponDefinition weapon) =>
            weapon != null && leadWeaponElements.TryGetValue(weapon.Id, out string id) ? id : "";

        /// <summary>Remember the lead player's element on `weapon` (null clears).</summary>
        public void SetLeadElement(WeaponDefinition weapon, ElementDefinition element)
        {
            if (weapon == null) return;
            if (element == null) leadWeaponElements.Remove(weapon.Id);
            else leadWeaponElements[weapon.Id] = element.Id;
        }

        private void ClearWeaponProgress()
        {
            weaponTiers.Clear();
            leadWeaponElements.Clear();
        }

        private void ExportWeaponProgress(SaveData data)
        {
            data.WeaponTiers = WeaponSaveRules.ExportTiers(weaponTiers);
            data.WeaponElements = WeaponSaveRules.ExportElements(leadWeaponElements);
        }

        // v8 and older: every weapon tier 1, no elements.
        private void ImportWeaponProgress(SaveData data)
        {
            weaponTiers = WeaponSaveRules.ImportTiers(data);
            leadWeaponElements = WeaponSaveRules.ImportElements(data);
        }
    }
}
