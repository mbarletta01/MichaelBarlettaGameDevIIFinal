using GarlicGame.Data;
using UnityEngine;
using UnityEngine.UI;

namespace GarlicGame.UI
{
    /// <summary>A bordered bar with a fill growing right (health, energy, boss). Built at runtime by HUD views.</summary>
    public class HudMeter
    {
        public RectTransform Root { get; }
        private readonly RectTransform back, fill;
        private readonly Image rootImage, backImage, fillImage;

        public HudMeter(string name, Transform parent, Vector2 anchor)
        {
            Root = NewImage(name, parent, out rootImage);
            Root.anchorMin = Root.anchorMax = Root.pivot = anchor;
            back = NewImage("Back", Root, out backImage);
            back.anchorMin = Vector2.zero;
            back.anchorMax = Vector2.one;
            fill = NewImage("Fill", back, out fillImage);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0f, 1f);
            fill.pivot = Vector2.zero;
        }

        /// <summary>Inside of the bar (notches go here).</summary>
        public RectTransform Inside => back;

        public void SetShown(bool shown)
        {
            if (Root.gameObject.activeSelf != shown) Root.gameObject.SetActive(shown);
        }

        /// <summary>Place by its anchor corner; `size` is the inside, the border goes round it.</summary>
        public void Place(Vector2 position, Vector2 size, float fraction, Color color, HudConfig config)
        {
            float border = config.Border;
            Vector2 outward = new Vector2(Outward(Root.pivot.x, border), Outward(Root.pivot.y, border));
            Root.anchoredPosition = position + outward;
            Root.sizeDelta = size + Vector2.one * border * 2f;
            rootImage.color = config.BorderColor;
            back.offsetMin = Vector2.one * border;
            back.offsetMax = -Vector2.one * border;
            backImage.color = config.BackColor;
            // Whole pixels: no blurry fill edge.
            fill.sizeDelta = new Vector2(Mathf.Round(size.x * Mathf.Clamp01(fraction)), 0f);
            fillImage.color = color;
        }

        // Border grows away from the anchored edge; centred = none.
        private static float Outward(float pivot, float border) => pivot > 0.5f ? border : pivot < 0.5f ? -border : 0f;

        public static RectTransform NewImage(string name, Transform parent, out Image image)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            image = go.GetComponent<Image>();
            image.raycastTarget = false;
            return (RectTransform)go.transform;
        }
    }
}
