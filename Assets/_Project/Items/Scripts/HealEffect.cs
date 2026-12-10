using GarlicGame.Systems;
using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>Item effect: restore health.</summary>
    [CreateAssetMenu(fileName = "Effect_Heal", menuName = "GarlicGame/Items/Effects/Heal")]
    public class HealEffect : ItemEffect
    {
        [Tooltip("Health restored (HP).")]
        [SerializeField, Min(0f)] private float amount = 30f;

        public float Amount => amount;

        public override bool Apply(IInteractor user)
        {
            if (user?.Health == null) return false;
            user.Health.Heal(amount);
            return true;
        }

        public override string Describe() => $"Heals {amount:0.#}";
    }
}
