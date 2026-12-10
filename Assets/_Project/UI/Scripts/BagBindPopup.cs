using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GarlicGame.UI
{
    /// <summary>
    /// "Press the button for Gather": shows both ability slots and what each holds; pressing a slot's button (or
    /// clicking its square) binds it, swapping if needed (PlayerLoadout.Equip). Every slot button binds here, B too,
    /// so it reads its own buttons: cancel is View / Share or Esc, like cancelling a remap.
    /// </summary>
    public class BagBindPopup : UIScreen
    {
        [SerializeField] private TMP_Text title;
        [Tooltip("Where the slot squares go (left to right = slot 1, slot 2).")]
        [SerializeField] private RectTransform slotsRow;
        [SerializeField] private SlotView slotPrefab;
        [SerializeField] private TMP_Text labelPrefab;
        [SerializeField] private TMP_Text hint;
        [SerializeField] private HudConfig config;
        [Tooltip("Square size (px).")]
        [SerializeField, Min(4f)] private float squareSize = 24f;
        [Tooltip("Gap between the squares (px).")]
        [SerializeField, Min(0f)] private float squareGap = 40f;

        private readonly List<SlotView> squares = new List<SlotView>();
        private readonly List<TMP_Text> captions = new List<TMP_Text>();
        private readonly List<InputControl> pressed = new List<InputControl>();
        private PlayerLoadout loadout;
        private AbilityDefinition ability;
        private PlayerSquares look;
        private int openedFrame;

        /// <summary>Bound (slot index) or cancelled (-1). The bag refreshes and re-selects.</summary>
        public event System.Action<int> Finished;

        public override bool OwnsButtons => true;
        public override Selectable FirstSelected => null; // A must not "click" a square by accident

        private void OnValidate() => ConfigAutoAssign.Fill(ref config, this);

        private void Awake()
        {
            ConfigAutoAssign.Fill(ref config, this);
            look = new PlayerSquares(config);
        }

        /// <summary>Ask which slot `toBind` goes in, for `player`.</summary>
        public void Ask(CombatTarget player, AbilityDefinition toBind)
        {
            loadout = player != null ? player.GetComponent<PlayerLoadout>() : null;
            ability = toBind;
            if (loadout == null || ability == null) return;
            look.Bind(player);
            Open();
        }

        public override void OnOpened()
        {
            openedFrame = Time.frameCount;
            title.text = $"Press the button for {ability.DisplayName}";
            hint.text = "Cancel: View / Share or Esc";
            BuildSquares();
            GameLog.Write(LogCategory.State, $"Bag: choosing a slot for {ability.DisplayName}", this);
        }

        public override void Back() { } // B binds slot 1 here; cancel is read in Update

        private void Update()
        {
            if (!IsOpen || loadout == null || Time.frameCount == openedFrame) return; // not the press that opened us
            Refresh();
            for (int i = 0; i < loadout.SlotCount; i++)
                if (ActionControls.PressedThisFrame(loadout.SlotAction(i), pressed))
                {
                    Bind(i);
                    return;
                }
            if (CancelPressed()) Finish(-1, "cancelled");
        }

        private void Bind(int slot)
        {
            bool ok = loadout.Equip(ability, slot);
            Finish(ok ? slot : -1, ok ? $"{ability.DisplayName} to slot {slot + 1}" : "couldn't bind (busy)");
        }

        private void Finish(int slot, string what)
        {
            GameLog.Write(LogCategory.State, $"Bag: bind pop-up, {what}", this);
            if (UIRoot.Current != null) UIRoot.Current.SwallowButtonsThisFrame(); // B mustn't also close the bag
            Close();
            Finished?.Invoke(slot);
        }

        /// <summary>Esc, or View / Share on a pad (the remap cancel).</summary>
        private static bool CancelPressed()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) return true;
            foreach (Gamepad pad in Gamepad.all)
                if (pad.selectButton.wasPressedThisFrame) return true;
            return false;
        }

        // ---------- The two squares ----------

        private void BuildSquares()
        {
            while (squares.Count < loadout.SlotCount)
            {
                int index = squares.Count;
                SlotView square = Instantiate(slotPrefab, slotsRow);
                square.name = $"Slot {index + 1}";
                RectTransform rt = square.Rect;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                var click = square.gameObject.AddComponent<Image>(); // mouse target
                click.color = Color.clear;
                var button = square.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.onClick.AddListener(() => Bind(index));
                squares.Add(square);

                TMP_Text caption = Instantiate(labelPrefab, slotsRow);
                caption.alignment = TextAlignmentOptions.Top;
                caption.raycastTarget = false;
                captions.Add(caption);
            }
            Refresh();
        }

        /// <summary>What each slot holds now, its button badge, and where they sit.</summary>
        private void Refresh()
        {
            float width = (loadout.SlotCount - 1) * (squareSize + squareGap);
            for (int i = 0; i < squares.Count; i++)
            {
                Vector2 at = new Vector2(-width * 0.5f + i * (squareSize + squareGap), 6f);
                squares[i].SetSize(squareSize);
                squares[i].Rect.anchoredPosition = at;
                look.FillAbility(squares[i], i);
                AbilityDefinition holds = loadout.Slots[i];
                captions[i].text = $"Slot {i + 1}: {(holds != null ? holds.DisplayName : "empty")}";
                RectTransform c = captions[i].rectTransform;
                c.anchorMin = c.anchorMax = new Vector2(0.5f, 0.5f);
                c.pivot = new Vector2(0.5f, 1f);
                c.sizeDelta = new Vector2(squareSize + squareGap, 14f);
                c.anchoredPosition = at + new Vector2(0f, -squareSize * 0.5f - 4f);
            }
        }
    }
}
