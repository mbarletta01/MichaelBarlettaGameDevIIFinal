using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// Spin tuning (PlayerSpinSkill). Cost and wind-up: WindUpSkillConfig, above.
    /// Wind-up -> spin (steer, hit, whip to keep going) -> runs out -> topple -> cooldown.
    /// Spin 0..1 drives speed and damage.
    /// </summary>
    [CreateAssetMenu(fileName = "SpinSkillConfig", menuName = "GarlicGame/Skills/Spin")]
    public class SpinSkillConfig : WindUpSkillConfig
    {
        [Header("Spin (1 = full)")]
        [Tooltip("Start spin at min wind-up. Full wind-up = full spin.")]
        [SerializeField, Range(0.05f, 1f)] private float spinAtMinWindUp = 0.5f;
        [Tooltip("Spin decay per second (0.35 ≈ 3 s).")]
        [SerializeField, Min(0.01f)] private float spinDecayPerSecond = 0.35f;

        [Header("Movement (tiles/sec)")]
        [Tooltip("Speed at full spin.")]
        [SerializeField, Min(0f)] private float speedAtFullSpin = 11f;
        [Tooltip("Speed as the spin runs out.")]
        [SerializeField, Min(0f)] private float speedAtNoSpin = 4f;
        [Tooltip("Steering acceleration (tiles/s²). Low = icy.")]
        [SerializeField, Min(0f)] private float steering = 18f;
        [Tooltip("Share of your speed kept when you bounce off a wall.")]
        [SerializeField, Range(0f, 1.5f)] private float wallBounceKeep = 0.8f;

        [Header("Contact")]
        [Tooltip("How far past your body's edge you hit things (tiles).")]
        [SerializeField, Min(0f)] private float hitReach = 0.15f;
        [Tooltip("Damage per touch at full spin.")]
        [SerializeField, Min(0f)] private float damageAtFullSpin = 8f;
        [Tooltip("Damage per touch as the spin runs out.")]
        [SerializeField, Min(0f)] private float damageAtNoSpin = 3f;
        [Tooltip("The same enemy can only be hit once every this many seconds.")]
        [SerializeField, Min(0.01f)] private float rehitInterval = 0.35f;
        [Tooltip("Knockback on enemies you touch, away from you (tiles/sec).")]
        [SerializeField, Min(0f)] private float knockback = 7f;
        [Tooltip("Speed kept when rebounding off an enemy (0 = stop, 1 = no loss).")]
        [SerializeField, Range(0f, 1.5f)] private float reboundKeep = 0.75f;
        [Tooltip("Spin lost per hit.")]
        [SerializeField, Min(0f)] private float spinLostPerHit = 0.05f;
        [Tooltip("Freeze-frame per hit (real s). Keep tiny.")]
        [SerializeField, Min(0f)] private float hitstop = 0.02f;
        [Tooltip("For resistances. Empty = untyped.")]
        [SerializeField] private DamageType damageType;
        [Tooltip("Optional DoT on unguarded hits. Empty = none.")]
        [SerializeField] private DamageOverTimeConfig onHitDamageOverTime;
        [Tooltip("Attack tag for world objects. Empty = untagged.")]
        [SerializeField] private AttackTag attackTag;

        [Header("Whip (press the button again to keep spinning)")]
        [Tooltip("Off: no whipping — the spin simply runs down.")]
        [SerializeField] private bool useWhip = true;
        [Tooltip("Whip allowed at or below this spin (meter mark).")]
        [SerializeField, Range(0f, 1f)] private float whipZone = 0.35f;
        [Tooltip("Spin added by a whip (capped at full).")]
        [SerializeField, Min(0f)] private float whipBoost = 0.5f;
        [Tooltip("Energy each whip costs (0 = free).")]
        [SerializeField, Min(0f)] private float whipEnergyCost = 8f;
        [Tooltip("Early whip spin penalty ('EARLY'). Stops mashing.")]
        [SerializeField, Min(0f)] private float earlyWhipPenalty = 0.1f;

        [Header("Drilling (through Soft Ground)")]
        [Tooltip("Digs through soft ground. Off: it's a wall.")]
        [SerializeField] private bool canDrill = true;
        [Tooltip("Extra hole width beyond the body (tiles).")]
        [SerializeField, Min(0f)] private float drillPadding = 0.1f;
        [Tooltip("Hole lead in physics steps (1 = one step ahead).")]
        [SerializeField, Min(0f)] private float drillLead = 1.5f;
        [Tooltip("Dig speed (fraction). 0.7 = heavy ground.")]
        [SerializeField, Range(0.1f, 1.5f)] private float drillSpeedMultiplier = 0.85f;
        [Tooltip("Extra spin decay per second while digging. 0 = free.")]
        [SerializeField, Min(0f)] private float drillSpinCostPerSecond = 0f;

        [Header("Ending")]
        [Tooltip("Topple time when spin runs out (s). 0 = instant control.")]
        [SerializeField, Min(0f)] private float toppleTime = 0.25f;
        [Tooltip("How fast you slide to a stop while toppling (tiles/sec²).")]
        [SerializeField, Min(0f)] private float toppleDeceleration = 25f;
        [Tooltip("Invulnerable while spinning. Off by default: hits knock you out.")]
        [SerializeField] private bool invulnerableWhileSpinning = false;

        [Header("Cancels (the wind-up's dodge cancel is under Wind-up)")]
        [Tooltip("A dodge can cut out of the spin at any time.")]
        [SerializeField] private bool dodgeCancelsSpin = true;
        [Tooltip("The basic attack can cut out of the spin at any time.")]
        [SerializeField] private bool attackCancelsSpin = true;
        [Tooltip("Other skills can cut out of the spin at any time.")]
        [SerializeField] private bool skillsCancelSpin = true;
        [Tooltip("Dodge out of the topple.")]
        [SerializeField] private bool dodgeCancelsTopple = false;

        public SpinSkillConfig()
        {
            // Defaults for the shared wind-up fields.
            energyCost = 20f;
            cooldown = 2.5f;
            minWindUpTime = 0.1f;
            fullWindUpTime = 0.6f;
            windUpTimeScale = 1f; // nothing to plan here: no slow motion by default
        }

        public bool CanDrill => canDrill;
        public float DrillPadding => drillPadding;
        public float DrillLead => drillLead;
        public float DrillSpeedMultiplier => drillSpeedMultiplier;
        public float DrillSpinCostPerSecond => drillSpinCostPerSecond;
        public float SpinAtMinWindUp => spinAtMinWindUp;
        public float SpinDecayPerSecond => spinDecayPerSecond;
        public float SpeedAtFullSpin => speedAtFullSpin;
        public float SpeedAtNoSpin => speedAtNoSpin;
        public float Steering => steering;
        public float WallBounceKeep => wallBounceKeep;
        public float HitReach => hitReach;
        public float DamageAtFullSpin => damageAtFullSpin;
        public float DamageAtNoSpin => damageAtNoSpin;
        public float RehitInterval => rehitInterval;
        public float Knockback => knockback;
        public float ReboundKeep => reboundKeep;
        public float SpinLostPerHit => spinLostPerHit;
        public float Hitstop => hitstop;
        public DamageType DamageType => damageType;
        public DamageOverTimeConfig OnHitDamageOverTime => onHitDamageOverTime;
        public AttackTag AttackTag => attackTag;
        public bool UseWhip => useWhip;
        public float WhipZone => whipZone;
        public float WhipBoost => whipBoost;
        public float WhipEnergyCost => whipEnergyCost;
        public float EarlyWhipPenalty => earlyWhipPenalty;
        public float ToppleTime => toppleTime;
        public float ToppleDeceleration => toppleDeceleration;
        public bool InvulnerableWhileSpinning => invulnerableWhileSpinning;
        public bool DodgeCancelsSpin => dodgeCancelsSpin;
        public bool AttackCancelsSpin => attackCancelsSpin;
        public bool SkillsCancelSpin => skillsCancelSpin;
        public bool DodgeCancelsTopple => dodgeCancelsTopple;
    }
}
