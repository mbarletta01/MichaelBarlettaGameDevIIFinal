using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>Shared breakable feel. What breaks it and how many hits are per object (Breakable).</summary>
    [CreateAssetMenu(fileName = "Breakable", menuName = "GarlicGame/World/Breakable Config")]
    public class BreakableConfig : ScriptableObject
    {
        [Header("Timing (game seconds)")]
        [Tooltip("Hits closer than this count once (s). Stops one multi-hit swing breaking a 2-hit wall.")]
        [SerializeField, Min(0f)] private float rehitCooldown = 0.3f;

        [Header("Look (the view reads these)")]
        [Tooltip("Shake on a counted hit (tiles).")]
        [SerializeField, Min(0f)] private float hitShakeDistance = 0.06f;
        [Tooltip("Shake length (real s).")]
        [SerializeField, Min(0f)] private float hitShakeDuration = 0.15f;
        [Tooltip("Darkening per hit taken. 0 = none, 1 = black when one hit from breaking.")]
        [SerializeField, Range(0f, 1f)] private float crackDarken = 0.35f;
        [Tooltip("Growth while breaking (0.2 = 20%).")]
        [SerializeField, Min(0f)] private float breakPopScale = 0.2f;
        [Tooltip("Fade out when broken (real s). 0 = vanish.")]
        [SerializeField, Min(0f)] private float breakFadeTime = 0.2f;

        public float RehitCooldown => rehitCooldown;
        public float HitShakeDistance => hitShakeDistance;
        public float HitShakeDuration => hitShakeDuration;
        public float CrackDarken => crackDarken;
        public float BreakPopScale => breakPopScale;
        public float BreakFadeTime => breakFadeTime;
    }
}
