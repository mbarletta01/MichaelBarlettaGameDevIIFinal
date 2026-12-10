using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// Ricochet camera (RicochetCameraView). Presentation only.
    /// Zoom 1 = normal. Lean 0 = on you, 1 = on the target, capped at Max Lean. Shake in tiles (0.03 = 1 px). Real seconds.
    /// </summary>
    [CreateAssetMenu(fileName = "RicochetCamera", menuName = "GarlicGame/Camera/Ricochet Camera")]
    public class RicochetCameraConfig : ScriptableObject
    {
        [Header("Wind-up")]
        [Tooltip("Zoom at full wind-up. Grows with charge.")]
        [SerializeField, Min(1f)] private float windUpZoom = 1.15f;
        [Tooltip("Lean toward the first target.")]
        [SerializeField, Range(0f, 1f)] private float windUpLean = 0.3f;
        [Tooltip("Ease time. Lower = snappier.")]
        [SerializeField, Min(0f)] private float windUpEase = 0.25f;

        [Header("Chain")]
        [Tooltip("Zoom during the chain.")]
        [SerializeField, Min(1f)] private float chainZoom = 1.06f;
        [Tooltip("Lean toward the next target.")]
        [SerializeField, Range(0f, 1f)] private float chainLean = 0.2f;
        [Tooltip("Wind-up to chain framing ease. Low = sharp snap.")]
        [SerializeField, Min(0f)] private float chainEase = 0.08f;

        [Header("Puzzle Segment")]
        [Tooltip("Zoom during the frozen beats.")]
        [SerializeField, Min(1f)] private float segmentZoom = 1.12f;
        [Tooltip("Lean toward the route's middle.")]
        [SerializeField, Range(0f, 1f)] private float segmentLean = 0.35f;

        [Header("Puzzle Replay")]
        [Tooltip("Hold still on the puzzle's middle. Off = follow you.")]
        [SerializeField] private bool quickReplayHoldsCamera = true;
        [Tooltip("Zoom while holding. = Segment Zoom: no change after the beats.")]
        [SerializeField, Min(1f)] private float quickReplayZoom = 1.12f;
        [Tooltip("Hit punch + shake scale. Low = calm.")]
        [SerializeField, Range(0f, 1f)] private float quickReplayHitScale = 0.25f;

        [Header("Each Hit")]
        [Tooltip("Zoom punch per hit. 0.04 = 4%.")]
        [SerializeField, Min(0f)] private float hitPunch = 0.04f;
        [Tooltip("Extra punch on PERFECT.")]
        [SerializeField, Min(0f)] private float perfectExtraPunch = 0.03f;
        [Tooltip("Punch on the last hit.")]
        [SerializeField, Min(0f)] private float finalHitPunch = 0.08f;
        [Tooltip("Punch spring-back time.")]
        [SerializeField, Min(0.01f)] private float hitPunchTime = 0.18f;
        [Tooltip("Shake per hit (tiles), along the hit.")]
        [SerializeField, Min(0f)] private float hitShake = 0.1f;
        [Tooltip("Shake on the last hit.")]
        [SerializeField, Min(0f)] private float finalHitShake = 0.22f;
        [Tooltip("Shake duration.")]
        [SerializeField, Min(0.02f)] private float shakeTime = 0.15f;
        [Tooltip("1 = along the hit, 0 = random.")]
        [SerializeField, Range(0f, 1f)] private float shakeDirectionality = 0.8f;

        [Header("Escalation (fight chains)")]
        [Tooltip("Hit punch and shake grow this much per hit before it (0.12 = +12% each). 0 = flat.")]
        [SerializeField, Min(0f)] private float escalationPerHit = 0.12f;
        [Tooltip("Biggest escalated punch / shake, as a multiple of the normal one.")]
        [SerializeField, Min(1f)] private float escalationMax = 2f;
        [Tooltip("Chain ended on a miss: sideways shake (tiles). 0 = none.")]
        [SerializeField, Min(0f)] private float missShake = 0.14f;

        [Header("Ending")]
        [Tooltip("Settle-back ease.")]
        [SerializeField, Min(0f)] private float settleEase = 0.3f;
        [Tooltip("Max lean (tiles).")]
        [SerializeField, Min(0f)] private float maxLean = 2f;

        public float WindUpZoom => windUpZoom;
        public float WindUpLean => windUpLean;
        public float WindUpEase => windUpEase;
        public float ChainZoom => chainZoom;
        public float ChainLean => chainLean;
        public float ChainEase => chainEase;
        public float SegmentZoom => segmentZoom;
        public float SegmentLean => segmentLean;
        public bool QuickReplayHoldsCamera => quickReplayHoldsCamera;
        public float QuickReplayZoom => quickReplayZoom;
        public float QuickReplayHitScale => quickReplayHitScale;
        public float HitPunch => hitPunch;
        public float PerfectExtraPunch => perfectExtraPunch;
        public float FinalHitPunch => finalHitPunch;
        public float HitPunchTime => hitPunchTime;
        public float HitShake => hitShake;
        public float FinalHitShake => finalHitShake;
        public float ShakeTime => shakeTime;
        public float ShakeDirectionality => shakeDirectionality;
        public float SettleEase => settleEase;
        public float MaxLean => maxLean;
        public float EscalationPerHit => escalationPerHit;
        public float EscalationMax => escalationMax;
        public float MissShake => missShake;
    }
}
