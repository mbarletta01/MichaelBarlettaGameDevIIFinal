using System.Collections.Generic;
using GarlicGame.Systems;
using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>Used up from the inventory: heals (Heal Amount) and / or runs its Effects (buffs, ...).</summary>
    [CreateAssetMenu(fileName = "Item", menuName = "GarlicGame/Items/Consumable")]
    public class ConsumableItem : ItemDefinition
    {
        [Tooltip("Health restored when used. 0 = no heal (effects only).")]
        [SerializeField, Min(0f)] private float healAmount = 30f;

        [Tooltip("Extra effects, run in order. Empty = heal only.")]
        [SerializeField] private List<ItemEffect> effects = new List<ItemEffect>();

        public float HealAmount => healAmount;
        public IReadOnlyList<ItemEffect> Effects => effects;

        public override bool CanUse => true;

        public override bool TryUse(IInteractor user)
        {
            if (user == null) return false;
            bool used = false;

            // The old heal-only path, unchanged: no Health = not used.
            if (healAmount > 0f || effects.Count == 0)
            {
                if (user.Health != null)
                {
                    user.Health.Heal(healAmount);
                    used = true;
                }
                else if (effects.Count == 0) return false;
            }

            foreach (ItemEffect effect in effects)
                if (effect != null && effect.Apply(user)) used = true;
            return used;
        }
    }
}
