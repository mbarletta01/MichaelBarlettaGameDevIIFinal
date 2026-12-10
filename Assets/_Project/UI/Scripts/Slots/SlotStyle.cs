using UnityEngine;

namespace GarlicGame.UI
{
    /// <summary>
    /// Look of every slot square (HUD + bag): outline, dashes, wipe, dim, badge, count. One asset (UI/Data/SlotStyle).
    /// Game pixels at 640x360. Sizes of each square: HudConfig / the bag.
    /// </summary>
    [CreateAssetMenu(fileName = "SlotStyle", menuName = "GarlicGame/UI/Slot Style")]
    public class SlotStyle : ScriptableObject
    {
        [Header("Outline")]
        [Tooltip("Outline thickness (px).")]
        [SerializeField, Min(0f)] private float outlineWidth = 1f;
        [SerializeField] private Color outlineColor = new Color(0f, 0f, 0f, 0.9f);
        [Tooltip("Outline while highlighted (chain running, selected in the bag).")]
        [SerializeField] private Color highlightColor = new Color(1f, 0.85f, 0.35f, 1f);
        [Tooltip("Highlight outline thickness (px).")]
        [SerializeField, Min(0f)] private float highlightWidth = 2f;

        [Header("Empty square (dashed)")]
        [SerializeField] private Color emptyOutlineColor = new Color(1f, 1f, 1f, 0.45f);
        [Tooltip("Dash length (px).")]
        [SerializeField, Min(1f)] private float dashLength = 2f;
        [Tooltip("Gap between dashes (px).")]
        [SerializeField, Min(0f)] private float dashGap = 2f;
        [Tooltip("Inside of an empty square.")]
        [SerializeField] private Color emptyFillColor = new Color(0f, 0f, 0f, 0.25f);

        [Header("Inside")]
        [Tooltip("Behind an icon.")]
        [SerializeField] private Color iconBackColor = new Color(0.12f, 0.1f, 0.12f, 0.85f);
        [Tooltip("Placeholder tag text size (px).")]
        [SerializeField, Min(3f)] private float tagSize = 8f;
        [SerializeField] private Color tagColor = new Color(0.08f, 0.07f, 0.09f, 1f);
        [Tooltip("Tag never taller than this share of the inside (small squares).")]
        [SerializeField, Range(0.2f, 1f)] private float tagFit = 0.6f;

        [Header("States")]
        [Tooltip("Cooldown wipe: covers the part still recharging, shrinking downward.")]
        [SerializeField] private Color wipeColor = new Color(0f, 0f, 0f, 0.6f);
        [Tooltip("Over the square when the energy cost isn't affordable.")]
        [SerializeField] private Color dimColor = new Color(0.08f, 0.1f, 0.2f, 0.6f);

        [Header("Button badge")]
        [Tooltip("Badge text size (px).")]
        [SerializeField, Min(3f)] private float badgeSize = 6f;
        [Tooltip("Badge box height (px).")]
        [SerializeField, Min(3f)] private float badgeHeight = 7f;
        [Tooltip("Space left / right of the text (px).")]
        [SerializeField, Min(0f)] private float badgePadding = 1.5f;
        [SerializeField] private Color badgeBackColor = new Color(0.05f, 0.05f, 0.06f, 0.95f);
        [SerializeField] private Color badgeTextColor = new Color(0.95f, 0.93f, 0.88f);
        [Tooltip("Badge centre on the square: 0..1 (1,0 = bottom-right corner).")]
        [SerializeField] private Vector2 badgeAnchor = new Vector2(1f, 0f);
        [Tooltip("Extra badge shift (px).")]
        [SerializeField] private Vector2 badgeOffset = new Vector2(-1f, 1f);
        [Tooltip("Optional button pictures. Empty = text badges.")]
        [SerializeField] private ButtonGlyphSet glyphs;

        [Header("Count (consumable)")]
        [SerializeField, Min(3f)] private float countSize = 7f;
        [SerializeField] private Color countColor = new Color(0.95f, 0.93f, 0.88f);
        [Tooltip("Count corner on the square: 0..1 (1,1 = top-right).")]
        [SerializeField] private Vector2 countAnchor = new Vector2(1f, 1f);

        [Header("Element mark (weapon squares)")]
        [Tooltip("Mark size (px). Icon, else the element's letter on its colour.")]
        [SerializeField, Min(3f)] private float markSize = 8f;
        [Tooltip("Mark corner on the square: 0..1 (0,1 = top-left).")]
        [SerializeField] private Vector2 markAnchor = new Vector2(0f, 1f);
        [Tooltip("Extra mark shift (px).")]
        [SerializeField] private Vector2 markOffset = new Vector2(1f, -1f);
        [SerializeField] private Color markTextColor = new Color(0.08f, 0.07f, 0.09f, 1f);

        public float OutlineWidth => outlineWidth;
        public Color OutlineColor => outlineColor;
        public Color HighlightColor => highlightColor;
        public float HighlightWidth => highlightWidth;
        public Color EmptyOutlineColor => emptyOutlineColor;
        public float DashLength => dashLength;
        public float DashGap => dashGap;
        public Color EmptyFillColor => emptyFillColor;
        public Color IconBackColor => iconBackColor;
        public float TagSize => tagSize;
        public Color TagColor => tagColor;
        public float TagFit => tagFit;
        public Color WipeColor => wipeColor;
        public Color DimColor => dimColor;
        public float BadgeSize => badgeSize;
        public float BadgeHeight => badgeHeight;
        public float BadgePadding => badgePadding;
        public Color BadgeBackColor => badgeBackColor;
        public Color BadgeTextColor => badgeTextColor;
        public Vector2 BadgeAnchor => badgeAnchor;
        public Vector2 BadgeOffset => badgeOffset;
        public ButtonGlyphSet Glyphs => glyphs;
        public float CountSize => countSize;
        public Color CountColor => countColor;
        public Vector2 CountAnchor => countAnchor;
        public float MarkSize => markSize;
        public Vector2 MarkAnchor => markAnchor;
        public Vector2 MarkOffset => markOffset;
        public Color MarkTextColor => markTextColor;
    }
}
