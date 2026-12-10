using GarlicGame.Data;
using GarlicGame.Systems;
using UnityEngine;
using UnityEngine.UI;

namespace GarlicGame.UI
{
    /// <summary>Pause (Esc / Start): Resume, Options, Save, Load, Restart, Main menu, Quit. Freezes the game.</summary>
    public class PauseScreen : UIScreen
    {
        [SerializeField] private SceneCatalog catalog;
        [SerializeField] private Button resume, options, save, load, restart, mainMenu, quit;
        [SerializeField] private UIScreen optionsMenu;

        private void OnValidate() => ConfigAutoAssign.Fill(ref catalog, this);

        private void Awake()
        {
            ConfigAutoAssign.Fill(ref catalog, this);
            resume.onClick.AddListener(Close);
            options.onClick.AddListener(() => optionsMenu.Open());
            save.onClick.AddListener(() => GameSession.Instance.Save());
            load.onClick.AddListener(() => LeaveThen(() => GameSession.Instance.Load()));
            restart.onClick.AddListener(() => LeaveThen(() => GameFlow.ReloadCurrentScene()));
            mainMenu.onClick.AddListener(() => LeaveThen(() => GameFlow.LoadScene(catalog != null ? catalog.MenuSceneName : "MainMenu")));
            quit.onClick.AddListener(GameFlow.Quit);
        }

        public override void OnOpened()
        {
            load.gameObject.SetActive(GameSession.Instance.HasSave);
            var buttons = new System.Collections.Generic.List<Selectable>();
            foreach (Button b in new[] { resume, options, save, load, restart, mainMenu, quit })
                if (b.gameObject.activeSelf) buttons.Add(b);
            UINav.Chain(buttons);
        }

        // Unpause before leaving the scene.
        private static void LeaveThen(System.Action leave)
        {
            UIRoot.Current?.CloseAll();
            leave();
        }
    }
}
