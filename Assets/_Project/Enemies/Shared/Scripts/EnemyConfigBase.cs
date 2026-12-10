using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// Numbers all enemy types share; each type's config adds its own.
    /// Health / knockback / hitstun live in CombatantStats. One asset per type, editable live.
    /// </summary>
    public abstract class EnemyConfigBase : ScriptableObject
    {
        [Header("Movement (tiles/sec, tiles/sec²)")]
        // Protected: subclasses set their own defaults.
        [SerializeField, Min(0f)] protected float moveSpeed = 2.5f;
        [SerializeField, Min(0f)] protected float acceleration = 20f;

        [Tooltip("Turn speed (deg/s). Low = easy to get behind.")]
        [SerializeField, Min(0f)] protected float turnSpeed = 360f;

        [Header("Awareness")]
        [Tooltip("Enemy ignores the player beyond this distance (tiles).")]
        [SerializeField, Min(0f)] protected float detectionRange = 10f;
        [Tooltip("Once noticed, keeps chasing up to this distance (tiles). Below Detection Range = Detection Range.")]
        [SerializeField, Min(0f)] protected float chaseRange = 20f;

        [Tooltip("Reaction beat on first sight ('!') (s). 0 = instant. Skipped if hit.")]
        [SerializeField, Min(0f)] protected float noticeDelay = 0.4f;

        [Header("Pacing")]
        [Tooltip("Random cooldown variation (0.25 = ±25%). Prevents lockstep. 0 = exact.")]
        [SerializeField, Range(0f, 0.9f)] protected float cooldownRandomness = 0.25f;

        [Tooltip("Needs an attack turn (Encounter Pacing). Off = attacks freely.")]
        [SerializeField] protected bool usesAttackTurns = true;

        [Header("Waiting (no attack turn, or on cooldown)")]
        [Tooltip("Waiting distance from the player (tiles).")]
        [SerializeField, Min(0f)] protected float waitDistance = 4f;
        [Tooltip("Circling speed while waiting (fraction of Move Speed). 0 = stands.")]
        [SerializeField, Min(0f)] protected float waitStrafeSpeedMultiplier = 0.45f;
        [Tooltip("Circling direction change interval (s, random x..y).")]
        [SerializeField] protected Vector2 strafeSwitchInterval = new Vector2(0.8f, 2f);
        [Tooltip("Chance per switch to stand and watch.")]
        [SerializeField, Range(0f, 1f)] protected float strafePauseChance = 0.3f;

        public float MoveSpeed => moveSpeed;
        public float Acceleration => acceleration;
        public float TurnSpeed => turnSpeed;
        public float DetectionRange => detectionRange;
        public float ChaseRange => Mathf.Max(chaseRange, detectionRange);
        public float NoticeDelay => noticeDelay;
        public float CooldownRandomness => cooldownRandomness;
        public bool UsesAttackTurns => usesAttackTurns;
        public float WaitDistance => waitDistance;
        public float WaitStrafeSpeedMultiplier => waitStrafeSpeedMultiplier;
        public Vector2 StrafeSwitchInterval => strafeSwitchInterval;
        public float StrafePauseChance => strafePauseChance;
    }
}
