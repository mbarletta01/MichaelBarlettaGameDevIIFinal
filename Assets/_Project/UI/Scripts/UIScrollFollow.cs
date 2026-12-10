using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace GarlicGame.UI
{
    /// <summary>
    /// On a ScrollRect: keeps the gamepad / key selection in view, and scrolls smoothly with the mouse wheel.
    /// Wheel wins until the selection changes; then following resumes.
    /// </summary>
    [RequireComponent(typeof(ScrollRect))]
    public class UIScrollFollow : MonoBehaviour, IScrollHandler
    {
        [Tooltip("Space kept above / below the selection (reference px).")]
        [SerializeField, Min(0f)] private float margin = 4f;
        [Tooltip("Distance per wheel notch (reference px). One row is about 21.")]
        [SerializeField, Min(0f)] private float wheelSpeed = 42f;
        [Tooltip("Wheel glide time (seconds). 0 = jump.")]
        [SerializeField, Min(0f)] private float wheelSmoothing = 0.08f;

        private ScrollRect scroll;
        private GameObject lastSelected;
        private bool wheelInControl; // until the selection changes
        private bool gliding;
        private float wheelTarget; // verticalNormalizedPosition, 1 = top

        private void Awake()
        {
            scroll = GetComponent<ScrollRect>();
            scroll.scrollSensitivity = 0f; // wheel handled here, smoothed
        }

        private void OnDisable() => wheelInControl = gliding = false;

        public void OnScroll(PointerEventData data)
        {
            float scrollable = ScrollableHeight();
            if (scrollable <= 0f) return;
            if (!gliding) wheelTarget = scroll.verticalNormalizedPosition;
            wheelInControl = gliding = true;
            wheelTarget = Mathf.Clamp01(wheelTarget + Notches(data.scrollDelta.y) * wheelSpeed / scrollable);
        }

        private void LateUpdate()
        {
            GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (selected != lastSelected)
            {
                lastSelected = selected;
                wheelInControl = gliding = false; // keys / pad / click moved: follow the selection again
            }

            if (gliding) GlideToWheelTarget();
            else if (!wheelInControl) KeepInView(selected);
        }

        // Stops once there, so other scrolling (Journal's stick) isn't fought.
        private void GlideToWheelTarget()
        {
            float t = wheelSmoothing <= 0f ? 1f : 1f - Mathf.Exp(-Time.unscaledDeltaTime / wheelSmoothing);
            float position = Mathf.Lerp(scroll.verticalNormalizedPosition, wheelTarget, t);
            gliding = Mathf.Abs(position - wheelTarget) * ScrollableHeight() > 0.5f; // within half a reference px
            scroll.verticalNormalizedPosition = gliding ? position : wheelTarget;
        }

        private void KeepInView(GameObject selected)
        {
            RectTransform content = scroll.content, viewport = scroll.viewport;
            if (selected == null || content == null || viewport == null || !selected.transform.IsChildOf(content)) return;

            Bounds item = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, selected.transform);
            Rect view = viewport.rect;
            float below = view.yMin - (item.min.y - margin); // > 0: selection hangs off the bottom
            float above = item.max.y + margin - view.yMax;   // > 0: selection is above the top
            if (below > 0f) content.anchoredPosition += new Vector2(0f, below);
            else if (above > 0f) content.anchoredPosition -= new Vector2(0f, above);
        }

        /// <summary>Content height beyond the viewport (reference px).</summary>
        private float ScrollableHeight()
        {
            if (scroll.content == null || scroll.viewport == null) return 0f;
            return scroll.content.rect.height - scroll.viewport.rect.height;
        }

        /// <summary>Wheel delta in notches; trackpads give fractions.</summary>
        private static float Notches(float delta)
        {
            var module = EventSystem.current != null ? EventSystem.current.currentInputModule as InputSystemUIInputModule : null;
            float perTick = module != null ? module.scrollDeltaPerTick : 1f;
            return Mathf.Approximately(perTick, 0f) ? 0f : delta / perTick;
        }
    }
}
