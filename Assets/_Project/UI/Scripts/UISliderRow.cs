using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GarlicGame.UI
{
    /// <summary>Label, slider, value. Bound in code to a getter / setter (options). Left / right on a pad moves it.</summary>
    public class UISliderRow : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        [SerializeField] private Slider slider;
        [SerializeField] private TMP_Text valueText;

        private Func<float> get;
        private Action<float> set;
        private Func<float, string> format;
        private bool refreshing;

        public Slider Slider => slider;

        public void Bind(string text, float min, float max, Func<float> getter, Action<float> setter, Func<float, string> formatter = null)
        {
            label.text = text;
            get = getter;
            set = setter;
            format = formatter ?? (v => $"{v * 100f:0}%");
            slider.minValue = min;
            slider.maxValue = max;
            slider.onValueChanged.RemoveAllListeners();
            slider.onValueChanged.AddListener(OnChanged);
            Refresh();
        }

        /// <summary>Show the stored value (after Reset, or on open).</summary>
        public void Refresh()
        {
            if (get == null) return;
            refreshing = true;
            slider.value = get();
            refreshing = false;
            valueText.text = format(get());
        }

        private void OnChanged(float value)
        {
            if (refreshing) return;
            set?.Invoke(value);
            valueText.text = format(get());
        }
    }
}
