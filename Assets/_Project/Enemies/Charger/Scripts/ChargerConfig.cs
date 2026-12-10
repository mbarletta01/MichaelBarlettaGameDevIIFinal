using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// Charger: approach, wind up (aim tracks then locks), charge straight, bounce off walls a few times, recover.
    /// Hits anything it runs through. Perfect guard stuns it dead.
    /// </summary>
    [CreateAssetMenu(fileName = "ChargerConfig", menuName = "GarlicGame/Enemies/Charger Config")]
    public class ChargerConfig : EnemyConfigBase
    {
        [Header("When to charge")]
        [Tooltip("Wind-up trigger distance (tiles).")]
        [SerializeField, Min(0f)] private float chargeTriggerRange = 6f;
        [Tooltip("Pause between charges (s).")]
        [SerializeField, Min(0f)] private float cooldown = 1.5f;

        [Header("Windup (telegraph)")]
        [SerializeField, Min(0f)] private float windup = 0.7f;
        [Tooltip("Share of wind-up the aim tracks. Then locked: sidestep window. 0 = locks at once, 1 = tracks to launch.")]
        [SerializeField, Range(0f, 1f)] private float aimTrackFraction = 0.6f;

        [Header("Charge")]
        [SerializeField, Min(0f)] private float chargeSpeed = 12f;
        [Tooltip("Acceleration to Charge Speed (tiles/s²). 1000 = instant.")]
        [SerializeField, Min(0f)] private float chargeAcceleration = 60f;
        [Tooltip("Distance at speed before skidding (bounces included).")]
        [SerializeField, Min(0f)] private float maxChargeDistance = 10f;
        [Tooltip("Missed (ran past the player): skid this far past them (tiles). Large = always runs full distance.")]
        [SerializeField, Min(0f)] private float overshootAfterMiss = 1.5f;

        [Header("Skid (end of charge)")]
        [Tooltip("Skid deceleration (tiles/s²). Lower = longer skid.")]
        [SerializeField, Min(0.01f)] private float skidDeceleration = 25f;
        [Tooltip("Skid still hits above this fraction of Charge Speed.")]
        [SerializeField, Range(0f, 1f)] private float skidHitSpeedFraction = 0.5f;

        [Header("Walls")]
        [Tooltip("Wall bounces before crashing. 0 = always crash.")]
        [SerializeField, Min(0)] private int maxWallBounces = 1;
        [Tooltip("Speed kept per bounce. 1 = pinball; 0.4 = heavy.")]
        [SerializeField, Range(0f, 1f)] private float bounceSpeedRetention = 0.4f;
        [Tooltip("Crash knockback (fraction of impact speed). 0 = stops dead.")]
        [SerializeField, Range(0f, 1f)] private float crashRecoilFraction = 0.25f;
        [Tooltip("Stun after a crash (s). 0 = none.")]
        [SerializeField, Min(0f)] private float wallCrashStun = 1f;

        [Header("Hit")]
        [SerializeField, Min(0f)] private float damage = 20f;
        [SerializeField, Min(0f)] private float knockbackSpeed = 12f;
        [Tooltip("Charge hit radius (tiles).")]
        [SerializeField, Min(0.05f)] private float hitRadius = 0.6f;
        [Tooltip("Damage multiplier vs other enemies. 0 = no friendly fire.")]
        [SerializeField, Min(0f)] private float allyDamageMultiplier = 1f;
        [Tooltip("Freeze-frame when the charge hits the player unguarded.")]
        [SerializeField, Min(0f)] private float hitstop = 0.08f;

        [Header("After")]
        [Tooltip("Stands still after the charge ends — the punish window.")]
        [SerializeField, Min(0f)] private float recovery = 0.8f;

        public ChargerConfig()
        {
            moveSpeed = 2f;
            turnSpeed = 240f;
        }

        public float ChargeTriggerRange => chargeTriggerRange;
        public float Cooldown => cooldown;
        public float Windup => windup;
        public float AimTrackFraction => aimTrackFraction;
        public float ChargeSpeed => chargeSpeed;
        public float ChargeAcceleration => chargeAcceleration;
        public float MaxChargeDistance => maxChargeDistance;
        public float OvershootAfterMiss => overshootAfterMiss;
        public float SkidDeceleration => skidDeceleration;
        public float SkidHitSpeedFraction => skidHitSpeedFraction;
        public int MaxWallBounces => maxWallBounces;
        public float BounceSpeedRetention => bounceSpeedRetention;
        public float CrashRecoilFraction => crashRecoilFraction;
        public float WallCrashStun => wallCrashStun;
        public float Damage => damage;
        public float KnockbackSpeed => knockbackSpeed;
        public float HitRadius => hitRadius;
        public float AllyDamageMultiplier => allyDamageMultiplier;
        public float Hitstop => hitstop;
        public float Recovery => recovery;
    }
}
