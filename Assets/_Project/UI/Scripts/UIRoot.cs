using System.Collections.Generic;
using System.Text;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Player;
using GarlicGame.Systems;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace GarlicGame.UI
{
    /// <summary>
    /// The menu canvas (on GameSystems). Scales with the screen, owns the stack of open screens:
    /// focus + gamepad navigation, Cancel = Back, pause while a screen asks, gameplay buttons off while any is open.
    /// Opens Pause / Bag from their buttons (UI map). One per scene.
    /// </summary>
    [RequireComponent(typeof(Canvas), typeof(CanvasScaler))]
    public class UIRoot : MonoBehaviour, IDebugInfo
    {
        /// <summary>The scene's UI, or null.</summary>
        public static UIRoot Current { get; private set; }

        [Tooltip("Screen size the layouts are made for (px). The canvas scales from it: 1080p = x3.")]
        [SerializeField] private Vector2 referenceResolution = new Vector2(640f, 360f);
        [Tooltip("Opened by the Pause button. Empty = no pause here (main menu).")]
        [SerializeField] private UIScreen pauseScreen;
        [Tooltip("Opened by the Bag button. Empty = none here.")]
        [SerializeField] private UIScreen bagScreen;
        [Tooltip("Opened by the Journal button. Empty = none here.")]
        [SerializeField] private UIScreen journalScreen;
        [Tooltip("Opened when the scene starts and never closed by Back (the main menu). Empty = none.")]
        [SerializeField] private UIScreen startScreen;

        private readonly List<UIScreen> stack = new List<UIScreen>();
        private CanvasScaler scaler;
        private InputAction cancel, pause, bag, journal, navigate;
        private InputActionMap blockedMap; // lead player's gameplay buttons, off while a screen is open
        private bool pausedByUs;
        private int lastHandledFrame = -1;

        public bool AnyOpen => stack.Count > 0;
        public UIScreen Top => stack.Count > 0 ? stack[stack.Count - 1] : null;

        private void Awake()
        {
            scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.matchWidthOrHeight = 1f; // height decides: wider screens just show more around the menus
            ApplyScale();
            WireEventSystem();
            foreach (UIScreen screen in GetComponentsInChildren<UIScreen>(true)) screen.SetShown(false);
        }

        private void OnEnable() => Current = this;

        private void Start()
        {
            if (startScreen != null) startScreen.Open();
        }

        private void OnDisable()
        {
            if (Current == this) Current = null;
            CloseAll(); // never leave the game frozen or the player without buttons
        }

        // ---------- The stack ----------

        public void Push(UIScreen screen)
        {
            if (screen == null || stack.Contains(screen)) return;
            screen.SetShown(true);
            stack.Add(screen);
            screen.OnOpened();
            GameLog.Write(LogCategory.State, $"UI: {screen.name} opened ({stack.Count} open)", this);
            Refresh();
        }

        /// <summary>Close `screen` and everything above it.</summary>
        public void Pop(UIScreen screen)
        {
            int index = stack.IndexOf(screen);
            if (index < 0) return;
            while (stack.Count > index)
            {
                UIScreen top = Top;
                stack.RemoveAt(stack.Count - 1);
                top.SetShown(false);
                top.OnClosed();
                GameLog.Write(LogCategory.State, $"UI: {top.name} closed", this);
            }
            Refresh();
        }

        public void CloseAll()
        {
            if (stack.Count > 0) Pop(stack[0]);
            else Refresh();
        }

        /// <summary>Pause and gameplay buttons follow what's open; the top screen gets focus.</summary>
        private void Refresh()
        {
            bool pauseWanted = false;
            foreach (UIScreen screen in stack) pauseWanted |= screen.PausesGame;
            if (pauseWanted != pausedByUs)
            {
                pausedByUs = pauseWanted;
                HitStop.SetPaused(pauseWanted);
            }
            SetGameplayButtons(stack.Count == 0);
            for (int i = 0; i < stack.Count; i++) stack[i].SetFocus(i == stack.Count - 1);
            Select(Top != null ? Top.FirstSelected : null);
        }

        private void SetGameplayButtons(bool on)
        {
            if (on)
            {
                blockedMap?.Enable();
                blockedMap = null;
                return;
            }
            if (blockedMap != null || CombatTarget.Lead == null) return;
            blockedMap = PlayerControls.ActionsOf(CombatTarget.Lead).FindActionMap("Player");
            blockedMap?.Disable();
        }

        public static void Select(Selectable selectable)
        {
            if (EventSystem.current == null) return;
            EventSystem.current.SetSelectedGameObject(selectable != null ? selectable.gameObject : null);
        }

        // ---------- Buttons ----------

        private void Update()
        {
            ApplyScale();
            if (ControlRemapping.IsRebinding || Time.frameCount == lastHandledFrame) return;
            if (Top != null && Top.OwnsButtons) return;

            // Esc is both Pause and Cancel: one of them per frame. The Game Over prompt owns the screen.
            if (GameOverScreen.IsShowing) { if (Pressed(cancel) && Top != null) Handle(Top.Back); }
            else if (Pressed(pause)) Handle(TogglePause);
            else if (Pressed(bag)) Handle(() => Toggle(bagScreen));
            else if (Pressed(journal)) Handle(() => Toggle(journalScreen));
            else if (Pressed(cancel) && Top != null) Handle(Top.Back);

            // Gamepad lost the selection (mouse clicked empty space): give it back.
            if (Top != null && Pressed(navigate) && EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null)
                Select(Top.FirstSelected);
        }

        /// <summary>A screen used this frame's press itself (B bound a slot): don't also treat it as Back.</summary>
        public void SwallowButtonsThisFrame() => lastHandledFrame = Time.frameCount;

        private void Handle(System.Action action)
        {
            lastHandledFrame = Time.frameCount;
            action();
        }

        private void TogglePause()
        {
            if (Top != null && Top != startScreen)
            {
                // Pause backs out of any menu, down to the start screen (main menu) if there is one.
                int keep = stack.IndexOf(startScreen);
                Pop(stack[keep + 1]);
                return;
            }
            if (pauseScreen != null && Top == null) pauseScreen.Open();
        }

        /// <summary>Same button opens and closes; only from no menu (not over the shop or pause).</summary>
        private void Toggle(UIScreen screen)
        {
            if (screen == null) return;
            if (Top == screen) screen.Close();
            else if (Top == null) screen.Open();
        }

        private static bool Pressed(InputAction action) => action != null && action.WasPressedThisFrame();

        // ---------- Setup ----------

        /// <summary>Canvas size from the player's UI size option.</summary>
        private void ApplyScale()
        {
            Vector2 wanted = referenceResolution / Mathf.Max(0.1f, PlayerOptions.UiScale);
            if (scaler.referenceResolution != wanted) scaler.referenceResolution = wanted;
        }

        /// <summary>The EventSystem reads the project's UI actions (gamepad, keys, mouse; remaps apply).</summary>
        private void WireEventSystem()
        {
            InputActionAsset actions = InputSystem.actions;
            if (actions == null) return;
            var module = GetComponentInChildren<InputSystemUIInputModule>(true);
            if (module != null)
            {
                module.actionsAsset = actions;
                module.move = Ref(actions, "UI/Navigate");
                module.submit = Ref(actions, "UI/Submit");
                module.cancel = Ref(actions, "UI/Cancel");
                module.point = Ref(actions, "UI/Point");
                module.leftClick = Ref(actions, "UI/Click");
                module.rightClick = Ref(actions, "UI/RightClick");
                module.middleClick = Ref(actions, "UI/MiddleClick");
                module.scrollWheel = Ref(actions, "UI/ScrollWheel");
            }
            cancel = Enabled(actions, "UI/Cancel");
            pause = Enabled(actions, "UI/Pause");
            bag = Enabled(actions, "UI/Bag");
            journal = Enabled(actions, "UI/Journal");
            navigate = Enabled(actions, "UI/Navigate");
        }

        private static InputActionReference Ref(InputActionAsset actions, string name)
        {
            InputAction action = actions.FindAction(name);
            return action != null ? InputActionReference.Create(action) : null;
        }

        private static InputAction Enabled(InputActionAsset actions, string name)
        {
            InputAction action = actions.FindAction(name);
            action?.Enable();
            return action;
        }

        public string DebugTitle => "UI";

        public void AppendDebugInfo(StringBuilder into)
        {
            into.Append("open: ").AppendLine(stack.Count == 0 ? "nothing" : string.Join(" > ", stack.ConvertAll(s => s.name)));
            into.Append("scale: x").Append(scaler != null ? (Screen.height / scaler.referenceResolution.y).ToString("0.0") : "-")
                .Append("   UI size option: ").Append((PlayerOptions.UiScale * 100f).ToString("0")).AppendLine("%");
            into.Append("gameplay buttons: ").AppendLine(blockedMap != null ? "off (menu open)" : "on");
        }
    }
}
