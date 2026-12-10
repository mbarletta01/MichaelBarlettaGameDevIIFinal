using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GarlicGame.UI
{
    /// <summary>A checkbox with a label. Bound in code to a getter / setter (options).</summary>
    public class UIToggleRow : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        [SerializeField] private Toggle toggle;

        private Func<bool> get;
        private Action<bool> set;
        private bool refreshing;

        public Toggle Toggle => toggle;

        public void Bind(string text, Func<bool> getter, Action<bool> setter)
        {
            label.text = text;
            get = getter;
            set = setter;
            toggle.onValueChanged.RemoveAllListeners();
            toggle.onValueChanged.AddListener(v => { if (!refreshing) set?.Invoke(v); });
            Refresh();
        }

        public void Refresh()
        {
            if (get == null) return;
            refreshing = true;
            toggle.isOn = get();
            refreshing = false;
        }
    }
}
