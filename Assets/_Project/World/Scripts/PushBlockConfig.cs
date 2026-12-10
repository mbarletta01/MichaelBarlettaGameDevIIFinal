using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>Shared push block feel. What pushes it is per block (PushBlock's Hit Filter).</summary>
    [CreateAssetMenu(fileName = "PushBlock", menuName = "GarlicGame/World/Push Block Config")]
    public class PushBlockConfig : ScriptableObject
    {
        [Header("Moving")]
        [Tooltip("Light hit: time to move its one tile (s).")]
        [SerializeField, Min(0.02f)] private float nudgeTime = 0.22f;
        [Tooltip("Light hit: progress over time, 0..1 both ways. Steep start = punchy, flat end = soft stop.")]
        [SerializeField] private AnimationCurve nudgeEase = new AnimationCurve(
            new Keyframe(0f, 0f, 0f, 3f), new Keyframe(1f, 1f, 0f, 0f));
        [Tooltip("Heavy hit: slides at this speed (tiles/s) until something stops it.")]
        [SerializeField, Min(0.1f)] private float slideSpeed = 14f;
        [Tooltip("Pulled toward the puller at this speed (tiles/s).")]
        [SerializeField, Min(0.1f)] private float pullSpeed = 12f;
        [Tooltip("Heavy hits pull too. Off = only the light crack pulls (the whirl has no direction).")]
        [SerializeField] private bool heavyHitsPull;
        [Tooltip("Longest slide (tiles). Safety cap.")]
        [SerializeField, Min(1)] private int maxSlideTiles = 30;
        [Tooltip("Hits closer than this count once (s).")]
        [SerializeField, Min(0f)] private float rehitCooldown = 0.25f;
        [Tooltip("Free-cell check size (fraction of a tile). Lower = squeezes past more.")]
        [SerializeField, Range(0.5f, 1f)] private float clearance = 0.9f;

        [Header("Running into enemies (after moving at least a tile)")]
        [Tooltip("Damage to an enemy a moving block runs into. 0 = off.")]
        [SerializeField, Min(0f)] private float impactDamage = 4f;
        [Tooltip("Knockback on that enemy (tiles/s).")]
        [SerializeField, Min(0f)] private float impactKnockback = 7f;

        [Header("Look (the view reads these)")]
        [Tooltip("Shake when a push can't move it (tiles).")]
        [SerializeField, Min(0f)] private float blockedShakeDistance = 0.05f;
        [Tooltip("Shake length (real s).")]
        [SerializeField, Min(0f)] private float blockedShakeDuration = 0.15f;

        public float NudgeTime => nudgeTime;

        /// <summary>Light-hit progress (0..1) at fraction `t` of Nudge Time.</summary>
        public float NudgeProgress(float t) => Mathf.Clamp01(nudgeEase.Evaluate(Mathf.Clamp01(t)));
        public float SlideSpeed => slideSpeed;
        public float PullSpeed => pullSpeed;
        public bool HeavyHitsPull => heavyHitsPull;
        public int MaxSlideTiles => maxSlideTiles;
        public float RehitCooldown => rehitCooldown;
        public float Clearance => clearance;
        public float ImpactDamage => impactDamage;
        public float ImpactKnockback => impactKnockback;
        public float BlockedShakeDistance => blockedShakeDistance;
        public float BlockedShakeDuration => blockedShakeDuration;
    }
}
