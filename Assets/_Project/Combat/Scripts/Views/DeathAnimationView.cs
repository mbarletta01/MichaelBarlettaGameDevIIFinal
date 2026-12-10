using GarlicGame.Data;
using UnityEngine;
using UnityEngine.Rendering;

namespace GarlicGame.Combat
{
    /// <summary>
    /// On death, leaves a corpse that plays the Death clip, holds, then fades. View only.
    /// A separate object: the character itself is hidden at once (and may respawn).
    /// Timings: the animation set's Death Linger / Death Fade.
    /// </summary>
    [RequireComponent(typeof(SpriteAnimatorView))]
    public class DeathAnimationView : MonoBehaviour
    {
        private Health health;
        private SpriteAnimatorView animator;

        private void Awake()
        {
            health = GetComponent<Health>();
            animator = GetComponent<SpriteAnimatorView>();
        }

        private void OnEnable()
        {
            if (health != null) health.Died += OnDied;
        }

        private void OnDisable()
        {
            if (health != null) health.Died -= OnDied;
        }

        private void OnDied()
        {
            if (TryGetComponent(out World.PitFaller pit) && pit.FellIn) return; // gone down a hole: no corpse
            SpriteAnimationSet set = animator.Animations;
            SpriteRenderer body = animator.Body;
            SpriteAnimationSet.Clip clip = set != null ? set.Get(SpriteClipKey.Death) : null;
            if (clip == null || body == null) return; // no Death clip: vanish as before

            Sprite[] frames = clip.Frames(animator.CurrentFacing);
            if (frames.Length == 0) return;

            var go = new GameObject($"{name}_Corpse");
            go.transform.position = transform.position; // feet
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sharedMaterial = body.sharedMaterial;
            sr.color = body.color;
            CopySorting(body, sr);

            float spriteHeight = Mathf.Max(0.01f, frames[0].bounds.size.y);
            float scale = set.DrawSize / spriteHeight;
            go.transform.localScale = new Vector3(scale, scale, 1f);

            go.AddComponent<DeathCorpse>().Play(sr, frames, clip.FramesPerSecond, set.DeathLinger, set.DeathFade);
        }

        // Body sits under a Sorting Group: the corpse takes the group's place in the draw order.
        private static void CopySorting(SpriteRenderer from, SpriteRenderer to)
        {
            SortingGroup group = from.GetComponentInParent<SortingGroup>();
            to.sortingLayerID = group != null ? group.sortingLayerID : from.sortingLayerID;
            to.sortingOrder = group != null ? group.sortingOrder : from.sortingOrder;
            to.spriteSortPoint = SpriteSortPoint.Pivot;
        }
    }
}
