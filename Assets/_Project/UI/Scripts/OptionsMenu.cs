using System.Collections.Generic;
using GarlicGame.Systems;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GarlicGame.UI
{
    /// <summary>
    /// Options (from Pause and the main menu): Gameplay / Audio / Video / Controls tabs. Settings live in PlayerOptions
    /// (saved on Back); buttons in ControlRemapping. What each tab holds: OptionsMenu.Rows.cs.
    /// </summary>
    public partial class OptionsMenu : UIScreen
    {
        [Header("Layout")]
        [SerializeField] private Button[] tabs = new Button[4];
        [SerializeField] private Transform[] pages = new Transform[4];
        [SerializeField] private Button resetButton;
        [SerializeField] private TMP_Text resetLabel;
        [SerializeField] private Button backButton;
        [SerializeField] private TMP_Text message;

        [Header("Row prefabs")]
        [SerializeField] private UISliderRow sliderRowPrefab;
        [SerializeField] private UIToggleRow toggleRowPrefab;
        [SerializeField] private UIButtonRow buttonRowPrefab;
        [SerializeField] private TMP_Text sectionLabelPrefab;

        private const int ControlsTab = 3;
        private readonly List<Selectable>[] pageItems = new List<Selectable>[4];
        private readonly List<System.Action> refreshers = new List<System.Action>();
        private int tab;
        private bool wasRebinding;

        public override Selectable FirstSelected => tabs[tab];

        private void Awake()
        {
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                tabs[i].onClick.AddListener(() => ShowTab(index));
                pageItems[i] = new List<Selectable>();
            }
            BuildRows();
            resetButton.onClick.AddListener(ResetTab);
            backButton.onClick.AddListener(Back);
        }

        public override void OnOpened()
        {
            RefreshAll();
            ShowTab(tab);
        }

        public override void OnClosed() => PlayerOptions.Save();

        public override void Back()
        {
            if (ControlRemapping.IsRebinding) return; // Esc / View cancels the rebind itself
            Close();
        }

        private void ShowTab(int index)
        {
            tab = index;
            for (int i = 0; i < pages.Length; i++) pages[i].gameObject.SetActive(i == tab);
            resetLabel.text = tab == ControlsTab ? "Reset controls" : "Reset to defaults";
            LinkNavigation();
            message.text = tab == ControlsTab ? "Press a button, then the new key or button." : "";
        }

        // Tabs on top, the page's rows down the middle, Reset / Back at the bottom.
        private void LinkNavigation()
        {
            List<Selectable> items = pageItems[tab];
            Selectable first = items.Count > 0 ? items[0] : resetButton;
            Selectable last = items.Count > 0 ? items[items.Count - 1] : tabs[tab];
            UINav.Row(tabs, null, first);
            UINav.Chain(items, tabs[tab], resetButton);
            UINav.Row(new Selectable[] { resetButton, backButton }, last, null);
        }

        private void ResetTab()
        {
            if (tab == ControlsTab) ControlRemapping.ResetAll();
            else PlayerOptions.ResetToDefaults();
            RefreshAll();
        }

        private void RefreshAll()
        {
            foreach (System.Action refresh in refreshers) refresh();
        }

        private void Update()
        {
            if (!IsOpen) return;
            bool rebinding = ControlRemapping.IsRebinding;
            // While waiting for a new button, that press mustn't also move or click the menu.
            if (EventSystem.current != null) EventSystem.current.sendNavigationEvents = !rebinding;
            if (rebinding)
                message.text = $"Press the new button for {ControlRemapping.WaitingForLabel}...   ({ControlRemapping.CancelHint} cancels)";
            else if (wasRebinding)
            {
                message.text = "Press a button, then the new key or button.";
                RefreshAll();
            }
            wasRebinding = rebinding;
        }

        private void OnDisable()
        {
            if (EventSystem.current != null) EventSystem.current.sendNavigationEvents = true;
        }
    }
}
