using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// Stationary boss: gap -> cast tell -> attack.
    /// Add Wave when no adds alive and off cooldown; else alternate Meteor Rain / Crusher. Immune while adds live.
    /// </summary>
    [CreateAssetMenu(fileName = "StationaryBossConfig", menuName = "GarlicGame/Enemies/Stationary Boss Config")]
    public class StationaryBossConfig : EnemyConfigBase
    {
        [Header("Rhythm")]
        [Tooltip("Delay before the first attack (s).")]
        [SerializeField, Min(0f)] private float startDelay = 1.5f;
        [Tooltip("Gap between attacks (s).")]
        [SerializeField, Min(0f)] private float attackGap = 1.2f;
        [Tooltip("Cast tell length (s).")]
        [SerializeField, Min(0f)] private float castTime = 0.6f;

        [Header("Immunity")]
        [Tooltip("Immune while adds are alive or airborne.")]
        [SerializeField] private bool invulnerableWhileAddsAlive = true;
        [Tooltip("Freeze-frame when a hit clangs off the immune boss.")]
        [SerializeField, Min(0f)] private float immuneHitstop = 0.03f;

        [Header("Add Wave")]
        [Tooltip("Wave cooldown after the last add dies (s).")]
        [SerializeField, Min(0f)] private float addWaveCooldown = 6f;
        [SerializeField, Min(1)] private int addsPerWave = 4;
        [Tooltip("Max adds alive.")]
        [SerializeField, Min(1)] private int maxAliveAdds = 6;
        [SerializeField, Min(0f)] private float addLaunchInterval = 0.25f;
        [SerializeField, Min(0.05f)] private float addFlightTime = 0.8f;
        [Tooltip("Adds land between these distances from the boss (tiles).")]
        [SerializeField, Min(0f)] private float addLandingMinRadius = 3.5f;
        [SerializeField, Min(0f)] private float addLandingMaxRadius = 8f;
        [SerializeField, Min(0f)] private float addImpactRadius = 0.8f;
        [Tooltip("Damage if an add lands on you.")]
        [SerializeField, Min(0f)] private float addImpactDamage = 8f;
        [SerializeField, Min(0f)] private float addImpactKnockback = 5f;
        [Tooltip("Clear space needed at an add's landing spot (tiles).")]
        [SerializeField, Min(0f)] private float addLandingClearance = 0.5f;
        [Tooltip("Landing spot tries per add; none clear = not thrown.")]
        [SerializeField, Min(1)] private int addLandingTries = 8;
        [Tooltip("Remove adds outside the arena (safety net).")]
        [SerializeField] private bool removeAddsOutsideArena = true;

        [Header("Meteor Rain")]
        [SerializeField, Min(0f)] private float meteorCooldown = 5f;
        [SerializeField, Min(1)] private int meteorCount = 6;
        [Tooltip("Seconds between each meteor's warning circle appearing.")]
        [SerializeField, Min(0f)] private float meteorSpawnInterval = 0.2f;
        [Tooltip("Meteors aimed at the player; rest random.")]
        [SerializeField, Min(0)] private int meteorsAimedAtPlayer = 2;
        [Tooltip("Aimed meteors land up to this far from the player (tiles).")]
        [SerializeField, Min(0f)] private float meteorAimScatter = 1.5f;
        [SerializeField, Min(0.1f)] private float meteorRadius = 1.8f;
        [Tooltip("Warning to impact (s). Reaction time.")]
        [SerializeField, Min(0.05f)] private float meteorWarningTime = 1.8f;
        [Tooltip("Visual only: falling object lead time.")]
        [SerializeField, Min(0f)] private float meteorFallTime = 0.45f;
        [SerializeField, Min(0f)] private float meteorDamage = 18f;
        [SerializeField, Min(0f)] private float meteorKnockback = 9f;
        [Tooltip("Freeze-frame when a meteor hits the player unguarded.")]
        [SerializeField, Min(0f)] private float meteorHitstop = 0.08f;
        [SerializeField] private bool meteorsUnblockable = true;
        [SerializeField] private bool meteorsHitAdds = true;

        [Header("Crusher")]
        [SerializeField, Min(0f)] private float crusherCooldown = 7f;
        [Tooltip("Crushers per attack.")]
        [SerializeField, Min(1)] private int crusherCount = 1;
        [SerializeField, Min(0f)] private float crusherInterval = 1f;
        [SerializeField, Min(0.1f)] private float crusherRadius = 1.6f;
        [Tooltip("Seconds the shadow follows the player.")]
        [SerializeField, Min(0f)] private float crusherTrackDuration = 2f;
        [Tooltip("Shadow follow speed (tiles/s). Below walk speed = outrunnable.")]
        [SerializeField, Min(0f)] private float crusherTrackSpeed = 4f;
        [Tooltip("Lock time before dropping (s).")]
        [SerializeField, Min(0f)] private float crusherLockDuration = 0.5f;
        [SerializeField, Min(0f)] private float crusherFallTime = 0.15f;
        [SerializeField, Min(0f)] private float crusherDamage = 30f;
        [SerializeField, Min(0f)] private float crusherKnockback = 14f;
        [Tooltip("Freeze-frame when the crusher hits the player unguarded.")]
        [SerializeField, Min(0f)] private float crusherHitstop = 0.08f;
        [SerializeField] private bool crusherUnblockable = true;
        [SerializeField] private bool crusherHitsAdds = true;

        public StationaryBossConfig()
        {
            moveSpeed = 0f;
            turnSpeed = 0f;
            detectionRange = 60f; // always engaged
            noticeDelay = 0f;       // has its own Start Delay
            usesAttackTurns = false; // the boss never waits for its own adds
        }

        public float StartDelay => startDelay;
        public float AttackGap => attackGap;
        public float CastTime => castTime;
        public bool InvulnerableWhileAddsAlive => invulnerableWhileAddsAlive;
        public float ImmuneHitstop => immuneHitstop;

        public float AddWaveCooldown => addWaveCooldown;
        public int AddsPerWave => addsPerWave;
        public int MaxAliveAdds => maxAliveAdds;
        public float AddLaunchInterval => addLaunchInterval;
        public float AddFlightTime => addFlightTime;
        public float AddLandingMinRadius => addLandingMinRadius;
        public float AddLandingMaxRadius => addLandingMaxRadius;
        public float AddImpactRadius => addImpactRadius;
        public float AddImpactDamage => addImpactDamage;
        public float AddImpactKnockback => addImpactKnockback;
        public float AddLandingClearance => addLandingClearance;
        public int AddLandingTries => addLandingTries;
        public bool RemoveAddsOutsideArena => removeAddsOutsideArena;

        public float MeteorCooldown => meteorCooldown;
        public int MeteorCount => meteorCount;
        public float MeteorSpawnInterval => meteorSpawnInterval;
        public int MeteorsAimedAtPlayer => meteorsAimedAtPlayer;
        public float MeteorAimScatter => meteorAimScatter;
        public float MeteorRadius => meteorRadius;
        public float MeteorWarningTime => meteorWarningTime;
        public float MeteorFallTime => meteorFallTime;
        public float MeteorDamage => meteorDamage;
        public float MeteorKnockback => meteorKnockback;
        public float MeteorHitstop => meteorHitstop;
        public bool MeteorsUnblockable => meteorsUnblockable;
        public bool MeteorsHitAdds => meteorsHitAdds;

        public float CrusherCooldown => crusherCooldown;
        public int CrusherCount => crusherCount;
        public float CrusherInterval => crusherInterval;
        public float CrusherRadius => crusherRadius;
        public float CrusherTrackDuration => crusherTrackDuration;
        public float CrusherTrackSpeed => crusherTrackSpeed;
        public float CrusherLockDuration => crusherLockDuration;
        public float CrusherFallTime => crusherFallTime;
        public float CrusherDamage => crusherDamage;
        public float CrusherKnockback => crusherKnockback;
        public float CrusherHitstop => crusherHitstop;
        public bool CrusherUnblockable => crusherUnblockable;
        public bool CrusherHitsAdds => crusherHitsAdds;
    }
}
