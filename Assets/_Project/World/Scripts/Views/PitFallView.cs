using GarlicGame.Combat;
using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>
    /// The drop into a pit: the body shrinks and sinks. View only; runs after CharacterView and scales on top of it.
    /// </summary>
    [RequireComponent(typeof(PitFaller))]
    [DefaultExecutionOrder(100)]
    public class PitFallView : MonoBehaviour
    {
        [Tooltip("What shrinks. Empty = CharacterView's Visual.")]
        [SerializeField] private Transform visual;
        [Tooltip("Size at the bottom (1 = no shrink).")]
        [SerializeField, Range(0f, 1f)] private float endScale = 0.1f;
        [Tooltip("How far it sinks (tiles).")]
        [SerializeField, Min(0f)] private float sinkDepth = 0.3f;
        [Tooltip("Shape of the drop over time.")]
        [SerializeField] private AnimationCurve drop = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        private PitFaller faller;
        private bool resetEachFrame; // CharacterView rewrites the Visual every frame: scale on top of it
        private Vector3 restScale, restPosition;
        private bool wasFalling;

        private void Awake()
        {
            faller = GetComponent<PitFaller>();
            if (TryGetComponent(out CharacterView view) && (visual == null || visual == view.Visual))
            {
                visual = view.Visual;
                resetEachFrame = true;
            }
        }

        private void LateUpdate()
        {
            if (visual == null) return;
            if (!faller.IsFalling)
            {
                if (wasFalling && !resetEachFrame) { visual.localScale = restScale; visual.localPosition = restPosition; }
                wasFalling = false;
                return;
            }
            if (!wasFalling && !resetEachFrame) { restScale = visual.localScale; restPosition = visual.localPosition; }
            wasFalling = true;

            float t = drop.Evaluate(faller.FallProgress);
            Vector3 scale = resetEachFrame ? visual.localScale : restScale;
            Vector3 position = resetEachFrame ? visual.localPosition : restPosition;
            visual.localScale = scale * Mathf.Lerp(1f, endScale, t);
            visual.localPosition = position + Vector3.down * (sinkDepth * t);
        }
    }
}
