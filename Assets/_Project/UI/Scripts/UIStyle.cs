using GarlicGame.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GarlicGame.UI
{
    /// <summary>Paints this element from the UITheme by role. Change the theme, every menu follows.</summary>
    [ExecuteAlways]
    public class UIStyle : MonoBehaviour
    {
        // Well = an empty track / box (slider, checkbox); Accent = what fills it.
        public enum Role { Panel, DimBackground, Title, Body, Small, DimText, Button, Well, Accent }

        [SerializeField] private UITheme theme;
        [SerializeField] private Role role = Role.Body;

        public UITheme Theme => theme;

        private void OnValidate()
        {
            ConfigAutoAssign.Fill(ref theme, this);
            Apply();
        }

        private void Awake()
        {
            ConfigAutoAssign.Fill(ref theme, this);
            Apply();
        }

        public void Apply()
        {
            if (theme == null) return;
            switch (role)
            {
                case Role.Panel: Tint(theme.PanelColor); break;
                case Role.DimBackground: Tint(theme.DimBackground); break;
                case Role.Title: Text(theme.TitleSize, theme.TextColor); break;
                case Role.Body: Text(theme.BodySize, theme.TextColor); break;
                case Role.Small: Text(theme.SmallSize, theme.TextColor); break;
                case Role.DimText: Text(theme.SmallSize, theme.DimTextColor); break;
                case Role.Button: Button(); break;
                case Role.Well: Tint(theme.ButtonColor); break;
                case Role.Accent: Tint(theme.ButtonSelectedColor); break;
            }
        }

        private void Tint(Color color)
        {
            if (TryGetComponent(out Image image)) image.color = color;
        }

        private void Text(float size, Color color)
        {
            if (!TryGetComponent(out TMP_Text text)) return;
            if (theme.Font != null) text.font = theme.Font;
            text.fontSize = size;
            text.color = color;
        }

        private void Button()
        {
            if (TryGetComponent(out Image image)) image.color = Color.white; // the colour block tints it
            if (TryGetComponent(out Selectable selectable))
            {
                ColorBlock colors = selectable.colors;
                colors.normalColor = theme.ButtonColor;
                colors.highlightedColor = theme.ButtonSelectedColor;
                colors.selectedColor = theme.ButtonSelectedColor;
                colors.pressedColor = theme.ButtonPressedColor;
                colors.disabledColor = theme.ButtonDisabledColor;
                colors.colorMultiplier = 1f;
                colors.fadeDuration = 0.05f;
                selectable.colors = colors;
            }
            if (TryGetComponent(out LayoutElement layout)) layout.minHeight = layout.preferredHeight = theme.ButtonHeight;
        }
    }
}
