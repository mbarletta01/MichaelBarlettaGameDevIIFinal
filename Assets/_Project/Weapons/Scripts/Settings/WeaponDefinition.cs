using System.Collections.Generic;
using GarlicGame.Data;
using GarlicGame.Systems;
using UnityEngine;

namespace GarlicGame.Weapons
{
    /// <summary>
    /// A weapon: light combo steps (tap) + heavy (hold) move assets. New weapon = new asset, no code.
    /// An item: found in chests / pickups / shops, kept in the bag, equipped one at a time (Equip in the bag).
    /// Never sold or dropped. What it can do in the world = its moves' Attack Tags (Smash, Cut, Pierce, Lash).
    /// </summary>
    [CreateAssetMenu(fileName = "Weapon", menuName = "GarlicGame/Weapons/Weapon")]
    public class WeaponDefinition : ItemDefinition
    {
        [Header("Moves")]
        [Tooltip("Tap combo, in order. Chained taps play the next; after the last, back to 1. One entry = no combo.")]
        [SerializeField] private List<AttackMoveSettings> lightSteps = new List<AttackMoveSettings>();
        [Tooltip("Heavy (hold). Empty = none.")]
        [SerializeField] private ChargedMoveSettings heavyAttack;

        [Header("Tiers (upgrades)")]
        [Tooltip("Tier 1, 2, 3... in order. Tier 1 = the weapon as authored (x1). Empty = one tier.")]
        [SerializeField] private List<WeaponTier> tiers = new List<WeaponTier>();

        /// <summary>Light combo steps (tap). Empty = no light attack.</summary>
        public IReadOnlyList<AttackMoveSettings> LightSteps => lightSteps;
        public ChargedMoveSettings HeavyAttack => heavyAttack;

        /// <summary>Tiers it can reach. At least 1.</summary>
        public int TierCount => Mathf.Max(1, tiers.Count);

        /// <summary>Tier `tier` (1-based, clamped). Null = no tiers authored.</summary>
        public WeaponTier TierAt(int tier) => tiers.Count == 0 ? null : tiers[Mathf.Clamp(tier, 1, tiers.Count) - 1];

        public string NameAt(int tier)
        {
            WeaponTier t = TierAt(tier);
            return t != null && !string.IsNullOrEmpty(t.DisplayName) ? t.DisplayName : DisplayName;
        }

        public Sprite IconAt(int tier)
        {
            WeaponTier t = TierAt(tier);
            return t != null && t.Icon != null ? t.Icon : Icon;
        }

        public float DamageMultiplierAt(int tier) => TierAt(tier)?.DamageMultiplier ?? 1f;

        public override bool CanBeTraded => false;
        public override bool CanUse => true;
        public override string UseLabel => "Equip";
        public override bool UsedUpOnUse => false;

        /// <summary>Equip on whoever opened the bag.</summary>
        public override bool TryUse(IInteractor user)
        {
            IWeaponHolder holder = user?.GameObject != null ? user.GameObject.GetComponent<IWeaponHolder>() : null;
            return holder != null && holder.Equip(this);
        }
    }
}
