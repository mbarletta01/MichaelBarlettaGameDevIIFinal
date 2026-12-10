using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Weapons
{
    /// <summary>
    /// Heavy attack: hold to charge, release. Adds charge time, Charge Curve, full-power values, charge walk speed.
    /// Subclass per weapon heavy.
    /// </summary>
    public abstract class ChargedMoveSettings : AttackMoveSettings
    {
        [Header("Charge (hold the attack button)")]
        [Tooltip("Min charge (s). Earlier release fizzles.")]
        [SerializeField, Min(0f)] private float minChargeTime = 0.2f;
        [Tooltip("Seconds of charging for full power.")]
        [SerializeField, Min(0.01f)] private float fullChargeTime = 0.8f;
        [Tooltip("Hold -> power (see guide: Charge curves).")]
        [SerializeField] private ChargeCurve chargeCurve = new ChargeCurve();
        [Tooltip("Damage at full charge (Damage above is at minimum charge).")]
        [SerializeField, Min(0f)] private float damageAtFullCharge = 25f;
        [Tooltip("Knockback at full charge.")]
        [SerializeField, Min(0f)] private float knockbackAtFullCharge = 12f;
        [Tooltip("Walk speed while charging (fraction). 0 = stand and aim.")]
        [SerializeField, Range(0f, 1f)] private float chargeMoveSpeedMultiplier = 0.4f;

        [Header("Guard (enemy shields)")]
        [Tooltip("Guard worn off per blocked hit at full charge (Guard Damage above is at minimum charge).")]
        [SerializeField, Min(0f)] private float guardDamageAtFullCharge = 25f;
        [Tooltip("Breaks a guard outright (empties it) from Guard Break Min Charge up. Off = only wears it down.")]
        [SerializeField] private bool breaksGuard;
        [Tooltip("Charge (0..1) needed to break guards. 1 = full charge only.")]
        [SerializeField, Range(0f, 1f)] private float guardBreakMinCharge = 1f;

        public float MinChargeTime => minChargeTime;
        public float FullChargeTime => fullChargeTime;
        public float ChargeMoveSpeedMultiplier => chargeMoveSpeedMultiplier;
        public bool BreaksGuard => breaksGuard;
        public float GuardBreakMinCharge => guardBreakMinCharge;

        /// <summary>Power (0..1) after `seconds`.</summary>
        public float PowerFor(float seconds) => chargeCurve.Power(ChargeCurve.Progress(seconds, minChargeTime, fullChargeTime));

        public override float GuardDamageFor(float power) => Mathf.Lerp(GuardDamage, guardDamageAtFullCharge, power);
        public override bool BreaksGuardAt(float power) => breaksGuard && power >= guardBreakMinCharge - 0.0001f;

        public override float DamageFor(float power) => Mathf.Lerp(Damage, damageAtFullCharge, power);
        public override float KnockbackFor(float power) => Mathf.Lerp(KnockbackSpeed, knockbackAtFullCharge, power);
    }
}
