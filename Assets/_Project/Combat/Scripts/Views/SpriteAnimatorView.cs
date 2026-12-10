using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>
    /// Plays a SpriteAnimationSet on the Body sprite. View only; CharacterView adds bounce on top.
    /// Clip:   Override if present, else Walk while moving, Idle standing.
    /// Facing: nearest of down / up / left / right to IFacing (else movement).
    /// Speed:  clip fps in game time; Walk follows walk speed.
    /// Drawn at the set's Draw Size regardless of gameplay scale.
    /// </summary>
    [RequireComponent(typeof(CharacterView))]
    public class SpriteAnimatorView : MonoBehaviour
    {
        [SerializeField] private SpriteAnimationSet animations;
        [Tooltip("Body sprite (Visual/Body).")]
        [SerializeField] private SpriteRenderer body;

        private Rigidbody2D rb;
        private IFacing facingSource;
        private CharacterView view;

        private SpriteAnimationSet.Clip current;
        private float clipTime;
        private FacingDirection facing = FacingDirection.Down;

        /// <summary>Clip requested by another view. Null = from movement. Ignored if no such clip.</summary>
        public SpriteClipKey? Override { get; set; }

        public SpriteAnimationSet Animations => animations;
        public SpriteRenderer Body => body;
        /// <summary>Facing of the frames shown now.</summary>
        public FacingDirection CurrentFacing => facing;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            facingSource = GetComponent<IFacing>();
            view = GetComponent<CharacterView>();
        }

        private void LateUpdate()
        {
            if (animations == null || body == null) return;

            Vector2 velocity = rb != null ? rb.linearVelocity : Vector2.zero;
            UpdateFacing(velocity);

            SpriteAnimationSet.Clip wanted = PickClip(velocity);
            if (wanted != current)
            {
                current = wanted;
                clipTime = 0f;
            }
            if (current == null) return;

            float speed = 1f;
            if (current.Key == SpriteClipKey.Walk && animations.WalkReferenceSpeed > 0f)
                speed = Mathf.Clamp(velocity.magnitude / animations.WalkReferenceSpeed, 0.5f, 1.5f);
            clipTime += Time.deltaTime * speed;

            Sprite[] frames = current.Frames(facing);
            if (frames.Length == 0) return;
            int frame = Mathf.FloorToInt(clipTime * current.FramesPerSecond);
            frame = current.Loop ? frame % frames.Length : Mathf.Min(frame, frames.Length - 1);
            body.sprite = frames[frame];

            // Crisp pixels: undo root scale.
            float rootScale = Mathf.Max(0.01f, transform.lossyScale.y);
            float spriteHeight = body.sprite != null ? body.sprite.bounds.size.y : 1f;
            float scale = animations.DrawSize / (rootScale * Mathf.Max(0.01f, spriteHeight));
            body.transform.localScale = new Vector3(scale, scale, 1f);
        }

        private void UpdateFacing(Vector2 velocity)
        {
            Vector2 direction = facingSource != null ? facingSource.Facing : velocity;
            if (direction.sqrMagnitude > 0.0001f) facing = SpriteAnimationSet.ToFacing(direction);
        }

        private SpriteAnimationSet.Clip PickClip(Vector2 velocity)
        {
            if (Override.HasValue)
            {
                SpriteAnimationSet.Clip requested = animations.Get(Override.Value);
                if (requested != null) return requested;
            }
            // Same walking test as CharacterView's hop.
            float minSpeed = view != null && view.Config != null ? view.Config.MinMoveSpeed : 0.4f;
            bool moving = velocity.sqrMagnitude > minSpeed * minSpeed;
            return moving
                ? animations.Get(SpriteClipKey.Walk) ?? animations.Get(SpriteClipKey.Idle)
                : animations.Get(SpriteClipKey.Idle) ?? animations.Get(SpriteClipKey.Walk);
        }
    }
}
