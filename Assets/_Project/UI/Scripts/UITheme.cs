using TMPro;
using UnityEngine;

namespace GarlicGame.UI
{
    /// <summary>
    /// The look of every menu: font, text sizes, colours, spacing. One asset (UI/Data/UITheme); UIStyle reads it.
    /// Sizes are in reference pixels (640x360 screen); the canvas scales them up (x3 at 1080p).
    /// </summary>
    [CreateAssetMenu(fileName = "UITheme", menuName = "GarlicGame/UI/Theme")]
    public class UITheme : ScriptableObject
    {
        [Header("Text")]
        [Tooltip("Font for all menus. Swap for the game's font later.")]
        [SerializeField] private TMP_FontAsset font;
        [SerializeField, Min(4f)] private float titleSize = 16f;
        [SerializeField, Min(4f)] private float bodySize = 11f;
        [SerializeField, Min(4f)] private float smallSize = 9f;
        [SerializeField] private Color textColor = new Color(0.95f, 0.93f, 0.88f);
        [SerializeField] private Color dimTextColor = new Color(0.65f, 0.63f, 0.6f);

        [Header("Panels")]
        [SerializeField] private Color panelColor = new Color(0.1f, 0.09f, 0.12f, 0.92f);
        [Tooltip("Behind a screen that pauses the game.")]
        [SerializeField] private Color dimBackground = new Color(0f, 0f, 0f, 0.5f);
        [Tooltip("Inner space of panels (reference px).")]
        [SerializeField, Min(0f)] private float padding = 8f;
        [Tooltip("Gap between items in a list (reference px).")]
        [SerializeField, Min(0f)] private float spacing = 3f;

        [Header("Buttons")]
        [Tooltip("Button height (reference px).")]
        [SerializeField, Min(8f)] private float buttonHeight = 18f;
        [SerializeField] private Color buttonColor = new Color(0.22f, 0.2f, 0.26f);
        [Tooltip("Selected with gamepad / keys, or hovered.")]
        [SerializeField] private Color buttonSelectedColor = new Color(0.85f, 0.65f, 0.25f);
        [SerializeField] private Color buttonPressedColor = new Color(1f, 0.85f, 0.4f);
        [SerializeField] private Color buttonDisabledColor = new Color(0.16f, 0.15f, 0.18f, 0.6f);

        public TMP_FontAsset Font => font;
        public float TitleSize => titleSize;
        public float BodySize => bodySize;
        public float SmallSize => smallSize;
        public Color TextColor => textColor;
        public Color DimTextColor => dimTextColor;
        public Color PanelColor => panelColor;
        public Color DimBackground => dimBackground;
        public float Padding => padding;
        public float Spacing => spacing;
        public float ButtonHeight => buttonHeight;
        public Color ButtonColor => buttonColor;
        public Color ButtonSelectedColor => buttonSelectedColor;
        public Color ButtonPressedColor => buttonPressedColor;
        public Color ButtonDisabledColor => buttonDisabledColor;
    }
}
