using GarlicGame.Player;
using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// Shared spinning-top skill settings: cost and wind-up (hold, slow-mo, aim, release).
    /// Ricochet / Pinball / Spin configs add their own sections. Protected fields: subclasses set defaults.
    /// Real seconds ignore slow motion (wind-up, hitstop); plain seconds are game time.
    /// </summary>
    public abstract class WindUpSkillConfig : ScriptableObject
    {
        [Header("Cost")]
        [Tooltip("Energy on launch. Wind-up / fizzle free.")]
        [SerializeField, Min(0f)] protected float energyCost = 35f;
        [Tooltip("Seconds after the skill ends before you can wind up again.")]
        [SerializeField, Min(0f)] protected float cooldown = 3f;

        [Header("Wind-up (hold the button)")]
        [Tooltip("Min hold to launch (real s). Earlier = fizzle, no cost.")]
        [SerializeField, Min(0f)] protected float minWindUpTime = 0.15f;
        [Tooltip("Hold for full power (real s).")]
        [SerializeField, Min(0.01f)] protected float fullWindUpTime = 0.8f;
        [Tooltip("Game speed while winding up. 1 = none; 0.2 = a fifth.")]
        [SerializeField, Range(0.05f, 1f)] protected float windUpTimeScale = 0.2f;
        [Tooltip("Real seconds to ease into the slow motion. 0 = instant.")]
        [SerializeField, Min(0f)] protected float slowMotionEase = 0.1f;
        [Tooltip("Ease shape (0 = normal speed, 1 = full slow-mo). Default S-curve.")]
        [SerializeField] protected AnimationCurve slowMotionEaseCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [Tooltip("Max slow-mo while held (real s), then eases back. Not a free pause.")]
        [SerializeField, Min(0f)] protected float maxSlowMotionTime = 2.5f;
        [Tooltip("Ease back to normal after Max Slow Motion Time (real s).")]
        [SerializeField, Min(0f)] protected float slowMotionReleaseTime = 0.8f;
        [Tooltip("Stop deceleration at wind-up start (tiles/s²). Rooted while winding up.")]
        [SerializeField, Min(0f)] protected float windUpDeceleration = 60f;
        [Tooltip("Input buffer (s), while held.")]
        [SerializeField, Min(0f)] protected float inputBuffer = 0.12f;
        [Tooltip("Aim with the cursor. Mouse-started = cursor; key / pad = stick, mouse movement switches. Fine Aim: keyboard too.")]
        [SerializeField] protected bool mouseAim = true;
        [Tooltip("Stick / key aim turn speed (deg per real s). 0 = instant. Mouse is always direct.")]
        [SerializeField, Min(0f)] protected float aimTurnSpeed = 540f;
        [Tooltip("A dodge can cancel the wind-up (free: no cost, no cooldown).")]
        [SerializeField] protected bool dodgeCancelsWindUp = true;

        [Header("Fine aim (A / D, ← / →, d-pad nudge the aim)")]
        [Tooltip("Cursor / sticks set the direction, nudges turn it a little. Moving the mouse keeps the nudges.")]
        [SerializeField] protected bool fineAim;
        [Tooltip("Turn per tap (deg).")]
        [SerializeField, Min(0f)] protected float nudgeStep = 1f;
        [Tooltip("Hold this long before it keeps turning (real s).")]
        [SerializeField, Min(0f)] protected float nudgeRepeatDelay = 0.25f;
        [Tooltip("Held turn speed at first (deg per real s).")]
        [SerializeField, Min(0f)] protected float nudgeHoldSpeed = 30f;
        [Tooltip("Held turn speed after the ramp (deg per real s).")]
        [SerializeField, Min(0f)] protected float nudgeHoldMaxSpeed = 120f;
        [Tooltip("First to max held speed (real s). 0 = max at once.")]
        [SerializeField, Min(0f)] protected float nudgeRampTime = 0.8f;

        [Header("Charge Curve (hold progress -> power)")]
        [SerializeField] protected ChargeCurve chargeCurve = new ChargeCurve();

        [Header("Pits")]
        [Tooltip("Airborne once launched: crosses pits.")]
        [SerializeField] protected bool crossesPits;

        public float EnergyCost => energyCost;
        public bool CrossesPits => crossesPits;
        public float Cooldown => cooldown;
        public float MinWindUpTime => minWindUpTime;
        public float FullWindUpTime => fullWindUpTime;
        public float WindUpTimeScale => windUpTimeScale;
        public float SlowMotionEase => slowMotionEase;

        /// <summary>Slow-mo amount (0..1) at ease point (0..1).</summary>
        public float SlowMotionEaseAmount(float linear)
        {
            linear = Mathf.Clamp01(linear);
            if (slowMotionEaseCurve == null || slowMotionEaseCurve.length == 0) return linear;
            return Mathf.Clamp01(slowMotionEaseCurve.Evaluate(linear));
        }
        public float MaxSlowMotionTime => maxSlowMotionTime;
        public float SlowMotionReleaseTime => slowMotionReleaseTime;
        public float WindUpDeceleration => windUpDeceleration;
        public float InputBuffer => inputBuffer;
        public bool MouseAim => mouseAim;
        public float AimTurnSpeed => aimTurnSpeed;
        public bool DodgeCancelsWindUp => dodgeCancelsWindUp;
        public bool FineAim => fineAim;
        public FineAimRules.Settings Nudge => new FineAimRules.Settings
        {
            Step = nudgeStep, RepeatDelay = nudgeRepeatDelay,
            HoldSpeed = nudgeHoldSpeed, HoldMaxSpeed = nudgeHoldMaxSpeed, RampTime = nudgeRampTime,
        };

        /// <summary>Wind-up progress: 0 at Min, 1 at Full (real s).</summary>
        public float HoldProgress(float heldSeconds) => ChargeCurve.Progress(heldSeconds, minWindUpTime, fullWindUpTime);

        /// <summary>Wind-up power (0..1), shaped by the Charge Curve.</summary>
        public float ChargeFraction(float heldSeconds) => chargeCurve.Power(HoldProgress(heldSeconds));
    }
}
