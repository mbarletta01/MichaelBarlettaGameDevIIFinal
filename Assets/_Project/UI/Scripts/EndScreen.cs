using GarlicGame.Systems;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GarlicGame.UI
{
    /// <summary>
    /// The prompt after a fight: defeat (Retry, Main menu) or victory (Fight again, Keep going, Main menu).
    /// Opened by GameOverView; the buttons ask GameOverScreen. The flow pauses the game, not this screen.
    /// </summary>
    public class EndScreen : UIScreen
    {
        [SerializeField] private TMP_Text title;
        [SerializeField] private Button retry, keepGoing, mainMenu;
        [SerializeField] private TMP_Text retryLabel;

        private void Awake()
        {
            retry.onClick.AddListener(() => GameOverScreen.Current?.Retry());
            keepGoing.onClick.AddListener(() => GameOverScreen.Current?.KeepGoing());
            mainMenu.onClick.AddListener(() => GameOverScreen.Current?.ToMenu());
        }

        public void Show(string heading, bool victory)
        {
            title.text = heading;
            retryLabel.text = victory ? "Fight again" : "Retry";
            keepGoing.gameObject.SetActive(victory);
            var buttons = new System.Collections.Generic.List<Selectable> { retry };
            if (victory) buttons.Add(keepGoing);
            buttons.Add(mainMenu);
            UINav.Chain(buttons);
            if (IsOpen) UIRoot.Select(retry);
            else Open();
        }

        public override void Back() { } // a choice must be made
    }
}
