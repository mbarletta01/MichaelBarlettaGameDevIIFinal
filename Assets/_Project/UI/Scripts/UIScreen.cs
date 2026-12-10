using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;
using UnityEngine.UI;

namespace GarlicGame.UI
{
    /// <summary>
    /// A menu that takes focus (pause, bag, options...). Lives under UIRoot; hidden (invisible, not clickable) until
    /// opened, but its object stays on, so it can listen for what opens it (the shop, a death).
    /// While open: gamepad / keys navigate it, Cancel goes Back, gameplay buttons are off, and it may pause the game.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class UIScreen : MonoBehaviour
    {
        [Tooltip("Freeze the game while open.")]
        [SerializeField] private bool pausesGame = true;
        [Tooltip("Selected when it opens (gamepad / keys start here). Empty = first button.")]
        [SerializeField] private Selectable firstSelected;

        private CanvasGroup group;
        private float openedAtReal; // realtimeSinceStartup when shown (menu time log)

        public bool PausesGame => pausesGame;
        public bool IsOpen { get; private set; }

        /// <summary>What gamepad / keys select when this screen gets focus.</summary>
        public virtual Selectable FirstSelected =>
            firstSelected != null && firstSelected.isActiveAndEnabled ? firstSelected : GetComponentInChildren<Selectable>();

        private CanvasGroup Group => group != null ? group : group = GetComponent<CanvasGroup>();

        /// <summary>Open on top of whatever is open.</summary>
        public void Open()
        {
            if (UIRoot.Current != null) UIRoot.Current.Push(this);
        }

        /// <summary>Close this screen (and anything above it).</summary>
        public void Close()
        {
            if (UIRoot.Current != null) UIRoot.Current.Pop(this);
        }

        /// <summary>Cancel pressed while on top. Default: close.</summary>
        public virtual void Back() => Close();

        /// <summary>While on top, UIRoot leaves Cancel / Pause / Bag / Journal alone: this screen reads its own (bind pop-up).</summary>
        public virtual bool OwnsButtons => false;

        /// <summary>Just shown: fill it in.</summary>
        public virtual void OnOpened() { }

        /// <summary>Just hidden.</summary>
        public virtual void OnClosed() { }

        /// <summary>UIRoot only: show / hide without switching the object off.</summary>
        public void SetShown(bool shown)
        {
            // Playtest log: how long menus stay open, in real seconds (game time stands still in most of them).
            if (shown && !IsOpen) openedAtReal = Time.realtimeSinceStartup;
            if (!shown && IsOpen)
                GameLog.Write(LogCategory.State, $"Menu: {name} was open {Time.realtimeSinceStartup - openedAtReal:0.0}s (real)", this);
            IsOpen = shown;
            Group.alpha = shown ? 1f : 0f;
            SetFocus(shown);
        }

        /// <summary>UIRoot only: clickable when it's the top screen.</summary>
        public void SetFocus(bool focused) => Group.interactable = Group.blocksRaycasts = focused && IsOpen;
    }
}
