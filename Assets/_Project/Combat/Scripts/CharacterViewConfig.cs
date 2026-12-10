using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// Placeholder code animation for characters (CharacterView): walk hop, lean, squash, turn to face.
    /// Cosmetic only. One shared asset for player and enemies.
    /// </summary>
    [CreateAssetMenu(fileName = "CharacterViewConfig", menuName = "GarlicGame/Character View Config")]
    public class CharacterViewConfig : ScriptableObject
    {
        [Header("Walking hop")]
        [Tooltip("Walk hop height (fraction of body). 0 = none.")]
        [SerializeField, Min(0f)] private float hopHeight = 0.08f;
        [Tooltip("Hops per tile travelled. Higher = quicker little steps.")]
        [SerializeField, Min(0f)] private float hopsPerTile = 1.6f;
        [Tooltip("Below this speed (tiles/s) = standing still.")]
        [SerializeField, Min(0f)] private float minMoveSpeed = 0.4f;

        [Header("Lean")]
        [Tooltip("Lean at Lean Full Speed (degrees). 0 = upright.")]
        [SerializeField, Range(0f, 30f)] private float leanAngle = 8f;
        [Tooltip("Sideways speed (tiles/sec) that gives the full lean.")]
        [SerializeField, Min(0.1f)] private float leanFullSpeed = 6f;
        [Tooltip("Lean follow speed. Higher = snappier.")]
        [SerializeField, Min(0.1f)] private float leanResponse = 12f;

        [Header("Squash and stretch (a spring)")]
        [Tooltip("Springiness: higher = the wobble is faster.")]
        [SerializeField, Min(1f)] private float springStiffness = 260f;
        [Tooltip("Wobble damping. Low = jelly, high = one bounce.")]
        [SerializeField, Min(0f)] private float springDamping = 14f;
        [Tooltip("Max squash / stretch (0.4 = 40%).")]
        [SerializeField, Range(0f, 0.8f)] private float maxStretch = 0.4f;
        [Tooltip("Kick when hit. Negative = squashed flat.")]
        [SerializeField] private float hitKick = -6f;

        [Header("Player actions (PlayerBodyView)")]
        [Tooltip("Kick when an attack starts. Positive = stretched tall.")]
        [SerializeField] private float attackKick = 4f;
        [Tooltip("Kick when a dodge starts.")]
        [SerializeField] private float dodgeKick = -5f;
        [Tooltip("Kick when the guard goes up.")]
        [SerializeField] private float guardKick = -3f;

        [Header("Facing")]
        [Tooltip("Turn speed for pointy shapes (deg/s). 0 = snap.")]
        [SerializeField, Min(0f)] private float turnSpeed = 720f;

        public float HopHeight => hopHeight;
        public float HopsPerTile => hopsPerTile;
        public float MinMoveSpeed => minMoveSpeed;
        public float LeanAngle => leanAngle;
        public float LeanFullSpeed => leanFullSpeed;
        public float LeanResponse => leanResponse;
        public float SpringStiffness => springStiffness;
        public float SpringDamping => springDamping;
        public float MaxStretch => maxStretch;
        public float HitKick => hitKick;
        public float AttackKick => attackKick;
        public float DodgeKick => dodgeKick;
        public float GuardKick => guardKick;
        public float TurnSpeed => turnSpeed;
    }
}
