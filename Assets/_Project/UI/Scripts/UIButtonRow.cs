using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GarlicGame.UI
{
    /// <summary>
    /// A label and a button whose text can change: "Aim assist  [Controller only]", "Small Heal x3  [Buy 12]",
    /// "Attack  [J]". Bound in code; Refresh re-reads the texts.
    /// </summary>
    public class UIButtonRow : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        [SerializeField] private Button button;
        [SerializeField] private TMP_Text buttonText;

        private Func<string> labelText, buttonLabel;

        public Button Button => button;

        public void Bind(Func<string> labelGetter, Func<string> buttonGetter, Action onPress)
        {
            labelText = labelGetter;
            buttonLabel = buttonGetter;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => { onPress?.Invoke(); Refresh(); });
            Refresh();
        }

        public void Bind(string fixedLabel, Func<string> buttonGetter, Action onPress) => Bind(() => fixedLabel, buttonGetter, onPress);

        /// <summary>Label in the theme's dim text colour (not available), or back to normal. Still selectable.</summary>
        public void SetDimmed(bool dimmed)
        {
            UITheme theme = label.TryGetComponent(out UIStyle style) ? style.Theme : null;
            if (theme != null) label.color = dimmed ? theme.DimTextColor : theme.TextColor;
        }

        public void Refresh()
        {
            if (labelText != null) label.text = labelText();
            if (buttonLabel != null) buttonText.text = buttonLabel();
        }
    }
}
