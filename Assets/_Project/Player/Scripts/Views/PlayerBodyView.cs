using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Player
{
    /// <summary>
    /// Player-specific body look on top of CharacterView:
    ///   - squash / stretch on action start (CharacterView.Kick)
    ///   - action animations (Attack, Dodge, Charge, Spin) via SpriteAnimatorView
    ///   - facing pointer (shapes only)
    /// Read-only. Kick sizes: CharacterViewConfig.
    /// </summary>
    [RequireComponent(typeof(CharacterView), typeof(PlayerStateController), typeof(PlayerMovement))]
    public class PlayerBodyView : MonoBehaviour
    {
        [Tooltip("Optional facing pointer sprite (child of Visual).")]
        [SerializeField] private Transform facingPointer;
        [Tooltip("Pointer distance from body center (body heights).")]
        [SerializeField, Min(0f)] private float pointerDistance = 0.62f;
        [Tooltip("Height of the body's centre above the feet, in body heights.")]
        [SerializeField] private float bodyCenterHeight = 0.5f;

        private CharacterView view;
        private SpriteAnimatorView animator; // optional: only with sprite art
        private PlayerStateController state;
        private PlayerMovement movement;

        private void Awake()
        {
            view = GetComponent<CharacterView>();
            animator = GetComponent<SpriteAnimatorView>();
            state = GetComponent<PlayerStateController>();
            movement = GetComponent<PlayerMovement>();
        }

        private void OnEnable() => state.StateChanged += OnStateChanged;
        private void OnDisable() => state.StateChanged -= OnStateChanged;

        private void OnStateChanged(PlayerState previous, PlayerState next)
        {
            CharacterViewConfig c = view.Config;
            if (c != null)
            {
                switch (next)
                {
                    case PlayerState.Attacking: view.Kick(c.AttackKick); break;
                    case PlayerState.Dodging: view.Kick(c.DodgeKick); break;
                    case PlayerState.Guarding: view.Kick(c.GuardKick); break;
                }
            }
            if (animator != null) animator.Override = ClipFor(next);
        }

        /// <summary>Animation for an action. Null = walk / idle.</summary>
        private static SpriteClipKey? ClipFor(PlayerState s)
        {
            switch (s)
            {
                case PlayerState.Attacking: return SpriteClipKey.Attack;
                case PlayerState.Dodging: return SpriteClipKey.Dodge;
                case PlayerState.Charging: return SpriteClipKey.Charge;
                case PlayerState.Gathering: return SpriteClipKey.Attack; // placeholder: a throw
                case PlayerState.Hitstun: return SpriteClipKey.Hurt;
                case PlayerState.Ricocheting:
                case PlayerState.Pinballing:
                case PlayerState.Spinning: return SpriteClipKey.Spin; // the garlic spins like a top
                default: return null;
            }
        }

        private void LateUpdate()
        {
            if (facingPointer == null || !facingPointer.gameObject.activeSelf) return;
            Vector2 facing = movement.Facing;
            // Local to Visual (at the feet, squashes with the body).
            facingPointer.localPosition = new Vector3(facing.x * pointerDistance, bodyCenterHeight + facing.y * pointerDistance, 0f);
            facingPointer.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg);
        }
    }
}
