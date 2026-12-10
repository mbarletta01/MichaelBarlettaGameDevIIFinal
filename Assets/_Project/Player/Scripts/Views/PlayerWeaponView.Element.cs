using GarlicGame.Combat;
using GarlicGame.Systems;
using GarlicGame.Weapons;
using UnityEngine;

namespace GarlicGame.Player
{
    // PlayerWeaponView, ELEMENT: a small burst where this player's element hit lands. Shape per element (never colour
    // alone), colour from its Damage Type. Fewer particles with Reduce Flashing. Look only.
    public partial class PlayerWeaponView
    {
        /// <summary>Element on the weapon in hand, or null.</summary>
        private ElementDefinition ElementInHand => weapons != null ? weapons.CurrentElement : null;

        private void OnElementHit(GameObject attacker, ElementDefinition element, Vector2 where)
        {
            if (attacker != gameObject || element == null) return;
            float amount = look.ElementBurstAmount * (PlayerOptions.ReduceFlashing ? look.ElementBurstReduced : 1f);
            int count = Mathf.RoundToInt(element.BurstCount * amount);
            if (count <= 0) return;

            (Vector2 direction, float spread, float speedScale) = element.ParticleShape switch
            {
                ElementParticleShape.Rising => (Vector2.up, 80f, 1f),
                ElementParticleShape.Drips => (Vector2.down, 60f, 0.7f),
                ElementParticleShape.Shards => (Vector2.zero, 360f, 1.6f),
                _ => (Vector2.zero, 360f, 1f),
            };
            SparkBurst.Spawn(where, direction, spread, count, element.BurstSpeed * speedScale, look.ElementBurstDrag,
                element.BurstLifetime, element.BurstSize, element.Color);
        }
    }
}
