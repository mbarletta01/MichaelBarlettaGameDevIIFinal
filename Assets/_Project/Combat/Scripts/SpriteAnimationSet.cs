using System;
using System.Collections.Generic;
using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>Animation clip keys.</summary>
    public enum SpriteClipKey
    {
        Idle,
        Walk,
        Attack,
        Dodge,
        Charge, // holding a charged skill
        Spin,   // a spinning-top skill is running
        Hurt,
        Death,  // played by a left-behind corpse (DeathAnimationView); add new keys at the end only
    }

    /// <summary>Frame facing.</summary>
    public enum FacingDirection { Down, Up, Left, Right }

    /// <summary>
    /// Frame animations per clip and facing (SpriteAnimatorView).
    /// Missing directions fall back to Down; missing clips to Walk / Idle.
    /// Placeholder Ninja Adventure frames; real art replaces them. Gameplay timings never come from here.
    /// </summary>
    [CreateAssetMenu(fileName = "SpriteAnimationSet", menuName = "GarlicGame/Sprite Animation Set")]
    public class SpriteAnimationSet : ScriptableObject
    {
        [Serializable]
        public class Clip
        {
            public SpriteClipKey Key;
            [Tooltip("Frames per second (game time, so a freeze-frame pauses it).")]
            [Min(0.1f)] public float FramesPerSecond = 8f;
            [Tooltip("Off: hold the last frame.")]
            public bool Loop = true;
            public Sprite[] Down = Array.Empty<Sprite>();
            public Sprite[] Up = Array.Empty<Sprite>();
            public Sprite[] Left = Array.Empty<Sprite>();
            public Sprite[] Right = Array.Empty<Sprite>();

            /// <summary>Frames for a facing; Down's if none.</summary>
            public Sprite[] Frames(FacingDirection facing)
            {
                Sprite[] frames = facing switch
                {
                    FacingDirection.Up => Up,
                    FacingDirection.Left => Left,
                    FacingDirection.Right => Right,
                    _ => Down,
                };
                return frames != null && frames.Length > 0 ? frames : Down;
            }
        }

        [Tooltip("Draw height (tiles). Multiples of 0.5 for 16-px art. Independent of gameplay Size.")]
        [SerializeField, Min(0.1f)] private float drawSize = 1f;

        [Tooltip("Walk speed (tiles/s) at which Walk plays at its own speed (0.5x-1.5x). 0 = fixed.")]
        [SerializeField, Min(0f)] private float walkReferenceSpeed = 5f;

        [Header("Death")]
        [Tooltip("Corpse holds the last Death frame (s) before fading.")]
        [SerializeField, Min(0f)] private float deathLinger = 0.6f;
        [Tooltip("Corpse fade-out (s). 0 = vanish.")]
        [SerializeField, Min(0f)] private float deathFade = 0.4f;

        [SerializeField] private List<Clip> clips = new List<Clip>();

        public float DrawSize => drawSize;
        public float WalkReferenceSpeed => walkReferenceSpeed;
        public float DeathLinger => deathLinger;
        public float DeathFade => deathFade;
        public IReadOnlyList<Clip> Clips => clips;

        /// <summary>Clip for a key, or null.</summary>
        public Clip Get(SpriteClipKey key)
        {
            foreach (Clip clip in clips)
                if (clip != null && clip.Key == key) return clip;
            return null;
        }

        /// <summary>Nearest facing; sideways wins diagonals.</summary>
        public static FacingDirection ToFacing(Vector2 direction)
        {
            if (Mathf.Abs(direction.x) >= Mathf.Abs(direction.y))
                return direction.x < 0f ? FacingDirection.Left : FacingDirection.Right;
            return direction.y > 0f ? FacingDirection.Up : FacingDirection.Down;
        }
    }
}
