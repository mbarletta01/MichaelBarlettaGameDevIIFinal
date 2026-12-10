using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// Pinball tuning (PlayerPinballSkill). Cost and wind-up: WindUpSkillConfig, above.
    /// Wind-up (slow-mo, aim, preview) -> launch -> bounce off walls / enemies, slowing -> land -> cooldown.
    /// </summary>
    [CreateAssetMenu(fileName = "PinballSkillConfig", menuName = "GarlicGame/Skills/Pinball")]
    public class PinballSkillConfig : WindUpSkillConfig
    {
        [Header("Launch (tiles/sec)")]
        [Tooltip("Launch speed at the minimum wind-up.")]
        [SerializeField, Min(0.1f)] private float launchSpeedMin = 14f;
        [Tooltip("Launch speed at full wind-up.")]
        [SerializeField, Min(0.1f)] private float launchSpeedMax = 26f;
        [Tooltip("Flips can't push you faster than this.")]
        [SerializeField, Min(0.1f)] private float maxSpeed = 32f;

        [Header("Slowing Down")]
        [Tooltip("Speed lost per second in flight (tiles/s²), on top of bounces.")]
        [SerializeField, Min(0f)] private float friction = 6f;
        [Tooltip("Speed kept per wall bounce (0.85 = lose 15%).")]
        [SerializeField, Range(0f, 1.5f)] private float wallBounceKeep = 0.85f;
        [Tooltip("Share of your speed kept when you bounce off an enemy.")]
        [SerializeField, Range(0f, 1.5f)] private float enemyBounceKeep = 0.8f;
        [Tooltip("Below this speed you land and get control back.")]
        [SerializeField, Min(0f)] private float stopSpeed = 5f;
        [Tooltip("Max flight time (s), safety net.")]
        [SerializeField, Min(0.1f)] private float maxDuration = 4f;
        [Tooltip("The flight ends after this many bounces. 0 = no limit.")]
        [SerializeField, Min(0)] private int maxBounces = 0;

        [Header("Flipper (press the button again as you bounce)")]
        [Tooltip("Off: no timed presses; bounces just slow you.")]
        [SerializeField] private bool useFlipper = true;
        [Tooltip("A press up to this many seconds BEFORE a bounce flips it.")]
        [SerializeField, Min(0f)] private float windowBefore = 0.1f;
        [Tooltip("Late press window after a bounce (s). Also the cancel window.")]
        [SerializeField, Min(0f)] private float windowAfter = 0.12f;
        [Tooltip("Flipped bounce speed multiplier (1.1 = +10%).")]
        [SerializeField, Min(0f)] private float flipSpeedBoost = 1.1f;
        [Tooltip("Max flip bend toward aim (deg). 0 = no bend.")]
        [SerializeField, Range(0f, 90f)] private float flipAimAngle = 30f;
        [Tooltip("Pressing long before a bounce = no flip ('EARLY').")]
        [SerializeField] private bool earlyPressFails = true;

        [Header("Hits")]
        [Tooltip("Damage per enemy bounce, min wind-up, at launch speed.")]
        [SerializeField, Min(0f)] private float damageMin = 12f;
        [Tooltip("Damage per enemy bounce, full wind-up, at launch speed.")]
        [SerializeField, Min(0f)] private float damageMax = 24f;
        [Tooltip("On: damage scales with speed vs launch. Off: full damage.")]
        [SerializeField] private bool speedScalesDamage = true;
        [Tooltip("Knockback on bounced enemies (tiles/s). Low = keep targets for bank shots.")]
        [SerializeField, Min(0f)] private float knockback = 4f;
        [Tooltip("Freeze-frame on each enemy hit (real seconds).")]
        [SerializeField, Min(0f)] private float hitstop = 0.05f;
        [Tooltip("Freeze-frame on each wall bounce (real seconds). 0 = none.")]
        [SerializeField, Min(0f)] private float wallHitstop = 0f;
        [Tooltip("Same-enemy re-bounce lockout (s).")]
        [SerializeField, Min(0f)] private float sameTargetRehitDelay = 0.12f;
        [Tooltip("Breaks shields outright from Guard Break Min Charge. Off = only wears guards down (by damage).")]
        [SerializeField] private bool breaksGuard;
        [Tooltip("Wind-up (0..1) needed to break shields. 1 = full only.")]
        [SerializeField, Range(0f, 1f)] private float guardBreakMinCharge = 1f;
        [Tooltip("For resistances. Empty = untyped.")]
        [SerializeField] private DamageType damageType;
        [Tooltip("Optional DoT on unguarded hits. Empty = none.")]
        [SerializeField] private DamageOverTimeConfig onHitDamageOverTime;
        [Tooltip("Attack tag for world objects. Empty = untagged.")]
        [SerializeField] private AttackTag attackTag;

        [Header("Preview (while winding up)")]
        [Tooltip("How many bounces the aiming line shows.")]
        [SerializeField, Min(0)] private int previewBounces = 3;
        [Tooltip("Longest the aiming line can be, in tiles.")]
        [SerializeField, Min(0.5f)] private float previewLength = 14f;

        [Header("Ending")]
        [Tooltip("Max speed kept on landing (tiles/s); control returns at once.")]
        [SerializeField, Min(0f)] private float exitSpeed = 6f;
        [Tooltip("Invulnerable in flight. Off = hits cancel it.")]
        [SerializeField] private bool invulnerableDuringFlight = true;

        [Header("Cancels (the wind-up's dodge cancel is under Wind-up)")]
        [Tooltip("A dodge can take over during the flight.")]
        [SerializeField] private bool dodgeCancelsFlight = true;
        [Tooltip("The basic attack can take over during the flight.")]
        [SerializeField] private bool attackCancelsFlight = true;
        [Tooltip("Other skills can take over during the flight.")]
        [SerializeField] private bool skillsCancelFlight = true;
        [Tooltip("On: cancels only right after a bounce (Window After). Off: any time.")]
        [SerializeField] private bool cancelOnlyAfterBounce = true;

        public PinballSkillConfig()
        {
            // Defaults for the shared wind-up fields.
            energyCost = 30f;
            cooldown = 3f;
            fullWindUpTime = 0.7f;
            windUpTimeScale = 0.25f;
        }

        public float LaunchSpeedMin => launchSpeedMin;
        public float LaunchSpeedMax => launchSpeedMax;
        public float MaxSpeed => maxSpeed;
        public float Friction => friction;
        public float WallBounceKeep => wallBounceKeep;
        public float EnemyBounceKeep => enemyBounceKeep;
        public float StopSpeed => stopSpeed;
        public float MaxDuration => maxDuration;
        public int MaxBounces => maxBounces;
        public bool UseFlipper => useFlipper;
        public float WindowBefore => windowBefore;
        public float WindowAfter => windowAfter;
        public float FlipSpeedBoost => flipSpeedBoost;
        public float FlipAimAngle => flipAimAngle;
        public bool EarlyPressFails => earlyPressFails;
        public float DamageMin => damageMin;
        public float DamageMax => damageMax;
        public bool SpeedScalesDamage => speedScalesDamage;
        public float Knockback => knockback;
        public float Hitstop => hitstop;
        public float WallHitstop => wallHitstop;
        public float SameTargetRehitDelay => sameTargetRehitDelay;
        public bool BreaksGuard => breaksGuard;
        public float GuardBreakMinCharge => guardBreakMinCharge;
        public DamageType DamageType => damageType;
        public DamageOverTimeConfig OnHitDamageOverTime => onHitDamageOverTime;
        public AttackTag AttackTag => attackTag;
        public int PreviewBounces => previewBounces;
        public float PreviewLength => previewLength;
        public float ExitSpeed => exitSpeed;
        public bool InvulnerableDuringFlight => invulnerableDuringFlight;
        public bool DodgeCancelsFlight => dodgeCancelsFlight;
        public bool AttackCancelsFlight => attackCancelsFlight;
        public bool SkillsCancelFlight => skillsCancelFlight;
        public bool CancelOnlyAfterBounce => cancelOnlyAfterBounce;
    }
}
