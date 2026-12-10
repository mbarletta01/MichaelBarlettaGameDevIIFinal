using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// Lobber: keeps distance, lobs at the player's spot. Warning circle for the whole flight.
    /// Landing: impact hit (blockable, no perfect-guard stun) + hazard zone that ticks on everyone, unguardable.
    /// </summary>
    [CreateAssetMenu(fileName = "LobberConfig", menuName = "GarlicGame/Enemies/Lobber Config")]
    public class LobberConfig : EnemyConfigBase
    {
        [Header("Spacing (tiles)")]
        [Tooltip("Backs away if the player gets closer than this.")]
        [SerializeField, Min(0f)] private float fleeRange = 3f;
        [Tooltip("Walks closer if the player is farther than this.")]
        [SerializeField, Min(0f)] private float preferredMaxRange = 6f;
        [Tooltip("Backing-away speed as a multiple of Move Speed.")]
        [SerializeField, Min(0f)] private float fleeSpeedMultiplier = 1.2f;

        [Header("Attack")]
        [Tooltip("Only fires when the player is within this distance.")]
        [SerializeField, Min(0f)] private float attackRange = 8f;
        [SerializeField, Min(0f)] private float cooldown = 2.5f;
        [Tooltip("Stands still before throwing (small tell).")]
        [SerializeField, Min(0f)] private float windup = 0.4f;
        [Tooltip("0 = aim at the player; 1 = lead them for the whole flight.")]
        [SerializeField, Range(0f, 1f)] private float leadTarget = 0f;
        [Tooltip("Flight time (s) = warning circle time.")]
        [SerializeField, Min(0.05f)] private float flightTime = 0.9f;

        [Header("Impact")]
        [SerializeField, Min(0f)] private float impactRadius = 1f;
        [SerializeField, Min(0f)] private float impactDamage = 10f;
        [SerializeField, Min(0f)] private float impactKnockback = 6f;

        [Header("Hazard Zone")]
        [SerializeField, Min(0f)] private float hazardRadius = 1.3f;
        [SerializeField, Min(0f)] private float hazardDuration = 3f;
        [SerializeField, Min(0.05f)] private float hazardTickInterval = 0.5f;
        [SerializeField, Min(0f)] private float hazardTickDamage = 4f;
        [Tooltip("Hazard ticks also damage enemies standing in it.")]
        [SerializeField] private bool hazardHurtsEnemies = true;
        [Tooltip("Max hazards; oldest removed first.")]
        [SerializeField, Min(1)] private int maxActiveHazards = 3;

        public LobberConfig()
        {
            moveSpeed = 2.2f;
            detectionRange = 11f;
        }

        public float FleeRange => fleeRange;
        public float PreferredMaxRange => preferredMaxRange;
        public float FleeSpeedMultiplier => fleeSpeedMultiplier;
        public float AttackRange => attackRange;
        public float Cooldown => cooldown;
        public float Windup => windup;
        public float LeadTarget => leadTarget;
        public float FlightTime => flightTime;
        public float ImpactRadius => impactRadius;
        public float ImpactDamage => impactDamage;
        public float ImpactKnockback => impactKnockback;
        public float HazardRadius => hazardRadius;
        public float HazardDuration => hazardDuration;
        public float HazardTickInterval => hazardTickInterval;
        public float HazardTickDamage => hazardTickDamage;
        public bool HazardHurtsEnemies => hazardHurtsEnemies;
        public int MaxActiveHazards => maxActiveHazards;
    }
}
