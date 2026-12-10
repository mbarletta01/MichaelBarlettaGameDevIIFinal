using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>Player locomotion tuning; edits apply live. 1 unit = 1 tile = 32 px.</summary>
    // Private fields, read-only properties: no runtime changes to tuning.
    [CreateAssetMenu(fileName = "PlayerMovementConfig", menuName = "GarlicGame/Player Movement Config")]
    public class PlayerMovementConfig : ScriptableObject
    {
        [Header("Speed")]
        [Tooltip("Top walking speed in tiles per second.")]
        [SerializeField, Min(0f)] private float maxSpeed = 5f;

        [Header("Acceleration (tiles/sec²)")]
        [Tooltip("Acceleration. Higher = snappier start. 1000 = instant.")]
        [SerializeField, Min(0f)] private float acceleration = 60f;

        [Tooltip("Deceleration on release. Higher = less slide.")]
        [SerializeField, Min(0f)] private float deceleration = 80f;

        [Tooltip("Acceleration when turning / reversing. Higher = crisper turns.")]
        [SerializeField, Min(0f)] private float turnAcceleration = 120f;

        [Header("Direction")]
        [Tooltip("Off = 4-way movement. On = 8-way / analog (facing stays 4-way).")]
        [SerializeField] private bool allowDiagonals = true;

        [Tooltip("Stick/axis values below this are ignored.")]
        [SerializeField, Range(0f, 0.9f)] private float inputDeadzone = 0.2f;

        [Tooltip("4-dir only: axes within this = newest press wins (keyboard); else stronger axis (stick).")]
        [SerializeField, Range(0f, 1f)] private float axisTieThreshold = 0.15f;

        public float MaxSpeed => maxSpeed;
        public float Acceleration => acceleration;
        public float Deceleration => deceleration;
        public float TurnAcceleration => turnAcceleration;
        public bool AllowDiagonals => allowDiagonals;
        public float InputDeadzone => inputDeadzone;
        public float AxisTieThreshold => axisTieThreshold;
    }
}
