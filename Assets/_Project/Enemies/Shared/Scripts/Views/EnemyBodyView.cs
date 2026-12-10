using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Enemies
{
    /// <summary>
    /// Picks an enemy's clip from what it's doing: stunned = Hurt, attacking = Attack, else walk / idle.
    /// View only. Death is DeathAnimationView's.
    /// </summary>
    [RequireComponent(typeof(SpriteAnimatorView))]
    [DefaultExecutionOrder(-10)] // before SpriteAnimatorView reads Override
    public class EnemyBodyView : MonoBehaviour
    {
        private EnemyBase enemy;
        private SpriteAnimatorView animator;

        private void Awake()
        {
            enemy = GetComponent<EnemyBase>();
            animator = GetComponent<SpriteAnimatorView>();
        }

        private void LateUpdate()
        {
            if (enemy == null) return;
            animator.Override = enemy.IsStunned ? SpriteClipKey.Hurt
                : enemy.IsAttacking ? SpriteClipKey.Attack
                : (SpriteClipKey?)null;
        }
    }
}
