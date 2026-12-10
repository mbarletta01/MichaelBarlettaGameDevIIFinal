using System.Collections.Generic;
using GarlicGame.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GarlicGame.UI
{
    /// <summary>
    /// One square (prefab UI_Slot), HUD and bag: icon or placeholder colour + 2-letter tag, button badge, cooldown
    /// wipe, dimmed (can't afford), highlighted, dashed outline when empty, optional count, a pulse.
    /// Element mark on weapon squares: .Mark.cs. Shows what it's told; owners decide. Look: SlotStyle. Writes only on change.
    /// </summary>
    public partial class SlotView : MonoBehaviour
    {
        [SerializeField] private SlotStyle style;
        [Header("Parts (prefab children)")]
        [SerializeField] private Image frame;
        [SerializeField] private Image fill;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text tagLabel;
        [SerializeField] private Image wipe;
        [SerializeField] private Image dim;
        [SerializeField] private RectTransform dashes;
        [SerializeField] private Image badgeBack;
        [SerializeField] private TMP_Text badgeLabel;
        [SerializeField] private Image badgeGlyph;
        [SerializeField] private TMP_Text countLabel;

        private readonly List<Image> dashImages = new List<Image>();
        private RectTransform rect;
        private float size = -1f;
        private bool empty = true, highlighted, dimmed;
        private float cooldown = -1f;
        private int count = int.MinValue;
        private string badgeText;
        private string shownTag;
        private Sprite shownIcon;
        private Color shownColor;
        private float pulseStart = -1f, pulseSeconds, pulseScale = 1f;

        public SlotStyle Style => style;
        public RectTransform Rect => rect != null ? rect : rect = (RectTransform)transform;
        public float Size => size;

        private void OnValidate() => ConfigAutoAssign.Fill(ref style, this);

        private void Awake()
        {
            ConfigAutoAssign.Fill(ref style, this);
            rect = (RectTransform)transform;
            ShowEmpty();
        }

        // ---------- What to show ----------

        /// <summary>Square size (px, the canvas scales it). Lays out the parts.</summary>
        public void SetSize(float px)
        {
            if (Mathf.Approximately(px, size)) return;
            size = px;
            Rect.sizeDelta = new Vector2(px, px);
            Layout();
        }

        /// <summary>Something in it: an icon, else the placeholder colour + tag.</summary>
        public void Show(Sprite iconSprite, Color placeholder, string tagText)
        {
            if (!empty && iconSprite == shownIcon && placeholder == shownColor && tagText == shownTag) return;
            empty = false;
            shownIcon = iconSprite;
            shownColor = placeholder;
            shownTag = tagText;
            icon.enabled = iconSprite != null;
            icon.sprite = iconSprite;
            fill.color = iconSprite != null ? style.IconBackColor : placeholder;
            tagLabel.enabled = iconSprite == null;
            tagLabel.text = tagText ?? "";
            RefreshOutline();
        }

        /// <summary>Nothing in it: dashed outline.</summary>
        public void ShowEmpty()
        {
            if (empty && size >= 0f && shownTag == null) return;
            empty = true;
            shownIcon = null;
            shownTag = null;
            if (icon != null) icon.enabled = false;
            if (tagLabel != null) tagLabel.enabled = false;
            if (fill != null && style != null) fill.color = style.EmptyFillColor;
            RefreshOutline();
        }

        /// <summary>Button badge; None hides it. A glyph sprite replaces the text when SlotStyle has one.</summary>
        public void SetBadge(Badge badge)
        {
            Sprite glyph = badge.Gamepad && style.Glyphs != null ? style.Glyphs.Find(badge.Style, badge.Control) : null;
            string text = glyph != null ? "\u0001" + badge.Control : badge.Text; // changes when either changes
            if (text == badgeText) return;
            badgeText = text;
            bool show = !string.IsNullOrEmpty(badge.Text) || glyph != null;
            badgeBack.gameObject.SetActive(show);
            badgeLabel.text = glyph != null ? "" : badge.Text;
            if (badgeGlyph != null)
            {
                badgeGlyph.enabled = glyph != null;
                badgeGlyph.sprite = glyph;
            }
            LayoutBadge();
        }

        /// <summary>Share of the cooldown still left, 0..1. 0 = no wipe.</summary>
        public void SetCooldown(float remainingFraction)
        {
            remainingFraction = Mathf.Clamp01(remainingFraction);
            // Whole pixels: no blurry edge, and no rewrite every frame for the same pixel.
            float px = Mathf.Ceil(remainingFraction * InnerSize);
            if (Mathf.Approximately(px, cooldown)) return;
            cooldown = px;
            wipe.enabled = px > 0f;
            RectTransform w = wipe.rectTransform;
            w.sizeDelta = new Vector2(w.sizeDelta.x, px);
        }

        /// <summary>Energy cost not affordable.</summary>
        public void SetDimmed(bool on)
        {
            if (on == dimmed && dim.enabled == on) return;
            dimmed = on;
            dim.enabled = on;
            dim.color = style.DimColor;
        }

        /// <summary>Bright outline (chain running, selected).</summary>
        public void SetHighlighted(bool on)
        {
            if (on == highlighted) return;
            highlighted = on;
            RefreshOutline();
        }

        /// <summary>Count in the corner; below 0 hides it.</summary>
        public void SetCount(int value)
        {
            if (value == count) return;
            count = value;
            countLabel.enabled = value >= 0;
            countLabel.text = value >= 0 ? value.ToString() : "";
        }

        /// <summary>One short grow-and-back (ready cue). Real time: pauses don't stop it.</summary>
        public void Pulse(float scale, float seconds)
        {
            pulseStart = Time.unscaledTime;
            pulseScale = scale;
            pulseSeconds = Mathf.Max(0.01f, seconds);
        }

        private void LateUpdate()
        {
            if (pulseStart < 0f) return;
            float t = (Time.unscaledTime - pulseStart) / pulseSeconds;
            if (t >= 1f)
            {
                pulseStart = -1f;
                Rect.localScale = Vector3.one;
                return;
            }
            float grow = Mathf.Sin(t * Mathf.PI); // up and back down
            Rect.localScale = Vector3.one * Mathf.Lerp(1f, pulseScale, grow);
        }

        // ---------- Layout ----------

        private float Outline => highlighted && !empty ? style.HighlightWidth : style.OutlineWidth;
        private float InnerSize => Mathf.Max(0f, size - Outline * 2f);

        private void Layout()
        {
            if (style == null || size < 0f) return;
            Inset(fill.rectTransform, Outline);
            Inset(icon.rectTransform, Outline);
            Inset(dim.rectTransform, Outline);
            Inset(tagLabel.rectTransform, Outline);
            tagLabel.fontSize = Mathf.Min(style.TagSize, Mathf.Floor(InnerSize * style.TagFit)); // small squares: smaller tag
            tagLabel.color = style.TagColor;

            // Wipe: pinned to the top of the inside; height = cooldown left.
            RectTransform w = wipe.rectTransform;
            w.anchorMin = new Vector2(0f, 1f);
            w.anchorMax = Vector2.one;
            w.pivot = new Vector2(0.5f, 1f);
            w.anchoredPosition = new Vector2(0f, -Outline);
            w.sizeDelta = new Vector2(-Outline * 2f, Mathf.Max(0f, cooldown));
            wipe.color = style.WipeColor;
            cooldown = -1f; // re-measure against the new size next SetCooldown

            countLabel.fontSize = style.CountSize;
            countLabel.color = style.CountColor;
            RectTransform c = countLabel.rectTransform;
            c.anchorMin = c.anchorMax = c.pivot = style.CountAnchor;
            c.anchoredPosition = new Vector2(style.CountAnchor.x > 0.5f ? -Outline - 1f : Outline + 1f,
                                             style.CountAnchor.y > 0.5f ? -Outline : Outline);
            c.sizeDelta = new Vector2(size, style.CountSize + 2f);
            countLabel.alignment = style.CountAnchor.x > 0.5f ? TextAlignmentOptions.TopRight : TextAlignmentOptions.TopLeft;

            LayoutBadge();
            RefreshOutline();
        }

        private void LayoutBadge()
        {
            if (style == null || badgeBack == null) return;
            badgeLabel.fontSize = style.BadgeSize;
            badgeLabel.color = style.BadgeTextColor;
            badgeBack.color = style.BadgeBackColor;
            float width = string.IsNullOrEmpty(badgeLabel.text)
                ? style.BadgeHeight
                : Mathf.Ceil(badgeLabel.GetPreferredValues(badgeLabel.text).x + style.BadgePadding * 2f);
            width = Mathf.Max(width, style.BadgeHeight);
            RectTransform b = badgeBack.rectTransform;
            b.anchorMin = b.anchorMax = style.BadgeAnchor;
            b.pivot = new Vector2(0.5f, 0.5f);
            b.sizeDelta = new Vector2(width, style.BadgeHeight);
            b.anchoredPosition = style.BadgeOffset;
        }

        private void RefreshOutline()
        {
            if (style == null || frame == null) return;
            frame.enabled = !empty;
            frame.color = highlighted ? style.HighlightColor : style.OutlineColor;
            if (size >= 0f)
            {
                Inset(fill.rectTransform, Outline);
                Inset(icon.rectTransform, Outline);
                Inset(dim.rectTransform, Outline);
            }
            dashes.gameObject.SetActive(empty);
            if (empty) BuildDashes();
        }

        /// <summary>Dashed square outline from small images; rebuilt only when size or style changes.</summary>
        private void BuildDashes()
        {
            if (size <= 0f) return;
            float dash = style.DashLength, step = style.DashLength + style.DashGap, width = Mathf.Max(1f, style.OutlineWidth);
            int perSide = Mathf.Max(1, Mathf.FloorToInt((size + style.DashGap) / step));
            int needed = perSide * 4;
            while (dashImages.Count < needed) dashImages.Add(NewDash());
            for (int i = 0; i < dashImages.Count; i++) dashImages[i].gameObject.SetActive(i < needed);

            // Centred along each side so corners look the same.
            float used = perSide * step - style.DashGap;
            float start = (size - used) * 0.5f;
            int n = 0;
            for (int side = 0; side < 4; side++)
                for (int i = 0; i < perSide; i++)
                {
                    float along = start + i * step;
                    RectTransform d = dashImages[n++].rectTransform;
                    bool horizontal = side < 2;
                    d.sizeDelta = horizontal ? new Vector2(dash, width) : new Vector2(width, dash);
                    d.anchoredPosition = side switch
                    {
                        0 => new Vector2(along, 0f),                  // bottom
                        1 => new Vector2(along, size - width),        // top
                        2 => new Vector2(0f, along),                  // left
                        _ => new Vector2(size - width, along),        // right
                    };
                    dashImages[n - 1].color = style.EmptyOutlineColor;
                }
        }

        private Image NewDash()
        {
            var go = new GameObject("Dash", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(dashes, false);
            var image = go.GetComponent<Image>();
            image.raycastTarget = false;
            RectTransform r = image.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = Vector2.zero;
            return image;
        }

        private static void Inset(RectTransform r, float by)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.one * by;
            r.offsetMax = -Vector2.one * by;
        }

#if UNITY_EDITOR
        private int seenStyleHash;
        private float nextStyleCheck;

        // Live tuning: a SlotStyle edit in Play re-lays the square out.
        private void Update()
        {
            if (style == null || Time.unscaledTime < nextStyleCheck) return;
            nextStyleCheck = Time.unscaledTime + 0.5f;
            int hash = JsonUtility.ToJson(style).GetHashCode();
            if (hash == seenStyleHash) return;
            bool first = seenStyleHash == 0;
            seenStyleHash = hash;
            if (first) return;
            float was = size;
            size = -1f;
            SetSize(was);
        }
#endif
    }
}
