using System;
using UnityEngine;

namespace GarlicGame.Weapons
{
    /// <summary>One upgrade tier of a weapon: name, icon, look, damage. Element-neutral. Tiers change damage only.</summary>
    [Serializable]
    public class WeaponTier
    {
        [Tooltip("Name at this tier. Empty = the weapon's Display Name.")]
        [SerializeField] private string displayName = "";
        [Tooltip("Bag / HUD icon at this tier. Empty = the weapon's Icon.")]
        [SerializeField] private Sprite icon;
        [Tooltip("x damage of every light and heavy move. 1 = as authored. Guard damage, knockback, energy unchanged.")]
        [SerializeField, Min(0f)] private float damageMultiplier = 1f;
        [Tooltip("Weapon art at this tier. Empty = none yet.")]
        [SerializeField] private Sprite look;

        public WeaponTier() { }

        /// <summary>For tests.</summary>
        public WeaponTier(string displayName, float damageMultiplier)
        {
            this.displayName = displayName;
            this.damageMultiplier = damageMultiplier;
        }

        public string DisplayName => displayName;
        public Sprite Icon => icon;
        public float DamageMultiplier => damageMultiplier;
        public Sprite Look => look;
    }
}
