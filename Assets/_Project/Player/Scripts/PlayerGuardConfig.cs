using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>Hold-to-guard. Hit within Perfect Window of pressing = perfect: no damage, no push, attacker staggered.</summary>
    [CreateAssetMenu(fileName = "PlayerGuardConfig", menuName = "GarlicGame/Player Guard Config")]
    public class PlayerGuardConfig : ScriptableObject
    {
        [Header("Perfect Guard")]
        [Tooltip("Perfect window after pressing (s).")]
        [SerializeField, Min(0f)] private float perfectWindow = 0.15f;

        [Tooltip("Anti-mash: re-press within this (s) gets no perfect window. 0 = off.")]
        [SerializeField, Min(0f)] private float perfectRearmTime = 0.3f;

        [Tooltip("Seconds the attacker is stunned when you perfect-guard them.")]
        [SerializeField, Min(0f)] private float attackerStunOnPerfect = 0.8f;

        [Tooltip("Freeze-frame on a perfect guard, in real seconds.")]
        [SerializeField, Min(0f)] private float perfectHitstop = 0.12f;

        [Header("Regular Guard")]
        [Tooltip("Damage through a regular guard (fraction). 0 = none.")]
        [SerializeField, Range(0f, 1f)] private float chipDamageFraction = 0.2f;

        [Tooltip("Knockback taken while guarding (fraction).")]
        [SerializeField, Range(0f, 2f)] private float blockKnockbackFraction = 0.5f;

        [Tooltip("Freeze-frame on a regular block, in real seconds.")]
        [SerializeField, Min(0f)] private float blockHitstop = 0.04f;

        [Header("Coverage & Movement")]
        [Tooltip("Guard arc (deg). 180 = front half.")]
        [SerializeField, Range(0f, 360f)] private float guardArc = 180f;

        [Tooltip("Walk speed while guarding (fraction). 0 = rooted.")]
        [SerializeField, Range(0f, 1f)] private float moveSpeedMultiplier = 0.4f;

        [Tooltip("On: shield keeps facing while walking (strafe). Off: turns with movement.")]
        [SerializeField] private bool lockFacing = true;

        [Tooltip("Input buffer (s). Perfect window starts when guard comes up.")]
        [SerializeField, Min(0f)] private float inputBuffer = 0.1f;

        [Header("Cancels")]
        [Tooltip("Skill press drops guard and starts the skill. Off = release first. Dodge always works.")]
        [SerializeField] private bool skillsCancelGuard = true;

        [Header("Energy")]
        [Tooltip("Energy per perfect guard.")]
        [SerializeField, Min(0f)] private float energyOnPerfectGuard = 15f;

        public float PerfectWindow => perfectWindow;
        public float PerfectRearmTime => perfectRearmTime;
        public float AttackerStunOnPerfect => attackerStunOnPerfect;
        public float PerfectHitstop => perfectHitstop;
        public float ChipDamageFraction => chipDamageFraction;
        public float BlockKnockbackFraction => blockKnockbackFraction;
        public float BlockHitstop => blockHitstop;
        public float GuardArc => guardArc;
        public float MoveSpeedMultiplier => moveSpeedMultiplier;
        public bool LockFacing => lockFacing;
        public float InputBuffer => inputBuffer;
        public bool SkillsCancelGuard => skillsCancelGuard;
        public float EnergyOnPerfectGuard => energyOnPerfectGuard;
    }
}
