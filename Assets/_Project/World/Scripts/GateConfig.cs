using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>Shared gate feel: reaction and motion. What opens a gate is set per gate.</summary>
    [CreateAssetMenu(fileName = "Gate", menuName = "GarlicGame/World/Gate Config")]
    public class GateConfig : ScriptableObject
    {
        [Header("Timing (game seconds)")]
        [Tooltip("Delay before opening (s); lets the last switch read.")]
        [SerializeField, Min(0f)] private float openDelay = 0.3f;
        [Tooltip("Delay before closing again (s).")]
        [SerializeField, Min(0f)] private float closeDelay = 0.2f;
        [Tooltip("Never closes on someone; waits until clear.")]
        [SerializeField] private bool waitWhileBlocked = true;

        [Header("Look (the view reads these)")]
        [Tooltip("Open / close animation (s). Blocking switches at the start.")]
        [SerializeField, Min(0f)] private float moveDuration = 0.35f;
        [Tooltip("Open opacity (0 = invisible, 1 = solid).")]
        [SerializeField, Range(0f, 1f)] private float openAlpha = 0.15f;
        [Tooltip("Open height vs closed (0.2 = a fifth).")]
        [SerializeField, Range(0f, 1f)] private float openHeight = 0.2f;

        public float OpenDelay => openDelay;
        public float CloseDelay => closeDelay;
        public bool WaitWhileBlocked => waitWhileBlocked;
        public float MoveDuration => moveDuration;
        public float OpenAlpha => openAlpha;
        public float OpenHeight => openHeight;
    }
}
