using GarlicGame.Combat;
using UnityEngine;

namespace GarlicGame.Player
{
    /// <summary>
    /// Outlines who the ricochet goes to next: the first target while winding up (mid-chain optional: the ring marks it).
    /// Needs the target's sprite on the Character Sprite material (SpriteEffects). Never changes gameplay.
    /// </summary>
    public class RicochetTargetOutlineView : MonoBehaviour
    {
        [SerializeField] private PlayerRicochetSkill ricochet;
        [Tooltip("Outline while aiming the launch.")]
        [SerializeField] private Color windUpColor = new Color(1f, 1f, 1f, 0.9f);
        [Tooltip("Also outline the next hop mid-chain. Off = the approach ring marks it.")]
        [SerializeField] private bool outlineDuringChain;
        [Tooltip("Outline on the next hop during a chain (if on).")]
        [SerializeField] private Color chainColor = new Color(1f, 0.85f, 0.2f, 1f);

        private SpriteEffects outlined;

        private void Awake()
        {
            if (ricochet == null) ricochet = GetComponent<PlayerRicochetSkill>();
        }

        private void OnDisable() => Show(null, Color.clear);

        private void Update()
        {
            if (ricochet == null) return;
            if (ricochet.IsWindingUp && ricochet.PlannedRoute.Count > 0)
                Show(EffectsOf(ricochet.PlannedRoute[0]), windUpColor);
            else if (outlineDuringChain && ricochet.IsActive && ricochet.NextTarget != null)
                Show(EffectsOf(ricochet.NextTarget), chainColor);
            else
                Show(null, Color.clear);
        }

        private void Show(SpriteEffects next, Color color)
        {
            if (outlined != null && outlined != next) outlined.SetOutline(Color.clear, 0f);
            outlined = next;
            if (outlined != null) outlined.SetOutline(color, 1f); // every frame: another player may have cleared it
        }

        // Hurtboxes can sit on a child: look from the character's body down.
        private static SpriteEffects EffectsOf(Hurtbox target)
        {
            if (target == null) return null;
            Rigidbody2D body = target.GetComponentInParent<Rigidbody2D>();
            return SpriteEffects.On(body != null ? (Component)body : target);
        }
    }
}
