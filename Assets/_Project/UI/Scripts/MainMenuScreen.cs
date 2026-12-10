using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Systems;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GarlicGame.UI
{
    /// <summary>
    /// Front end (MainMenu scene, UIRoot's Start Screen): Continue (if saved), one button per SceneCatalog scene with
    /// its description, Options, Quit. Picking a scene starts a new game. Back does nothing here.
    /// </summary>
    public class MainMenuScreen : UIScreen
    {
        [SerializeField] private SceneCatalog catalog;
        [SerializeField] private TMP_Text title;
        [SerializeField] private string titleText = "GARLIC GAME";
        [SerializeField] private string subtitle = "vertical slice - greybox";
        [SerializeField] private Transform list;
        [SerializeField] private Button buttonPrefab;
        [SerializeField] private TMP_Text descriptionPrefab;
        [SerializeField] private UIScreen optionsMenu;

        private readonly List<Selectable> buttons = new List<Selectable>();

        public override Selectable FirstSelected => buttons.Count > 0 ? buttons[0] : null;

        private void OnValidate() => ConfigAutoAssign.Fill(ref catalog, this);

        private void Awake()
        {
            ConfigAutoAssign.Fill(ref catalog, this);
            if (catalog == null) Debug.LogError($"{nameof(MainMenuScreen)}: no {nameof(SceneCatalog)} found.", this);
        }

        public override void OnOpened()
        {
            HitStop.SetPaused(false); // back from a paused scene: unfreeze
            title.text = $"{titleText}\n<size=60%>{subtitle}</size>";
            if (buttons.Count == 0) Build();
        }

        public override void Back() { } // nowhere to go back to

        private void Build()
        {
            GameSession session = GameSession.Instance;
            if (session.HasSave) Add("Continue (load save)", null, () => session.Load());
            if (catalog != null)
                foreach (SceneCatalog.Entry entry in catalog.Entries)
                {
                    // Only scenes this build has.
                    if (string.IsNullOrEmpty(entry.SceneName) || !Application.CanStreamedLevelBeLoaded(entry.SceneName)) continue;
                    string scene = entry.SceneName;
                    Add(entry.Label, entry.Description, () =>
                    {
                        session.NewGame(); // picking a scene = fresh session
                        GameFlow.LoadScene(scene);
                    });
                }
            Add("Options", null, () => optionsMenu.Open());
            Add("Quit", null, GameFlow.Quit);
            UINav.Chain(buttons);
            UIRoot.Select(FirstSelected);
        }

        private void Add(string label, string description, UnityEngine.Events.UnityAction onPress)
        {
            Button button = Instantiate(buttonPrefab, list);
            button.GetComponentInChildren<TMP_Text>().text = label;
            button.onClick.AddListener(onPress);
            buttons.Add(button);
            if (string.IsNullOrEmpty(description)) return;
            TMP_Text text = Instantiate(descriptionPrefab, list);
            text.text = description;
        }
    }
}
