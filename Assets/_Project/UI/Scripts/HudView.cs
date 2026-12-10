using System.Text;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Systems;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GarlicGame.UI
{
    /// <summary>
    /// The HUD for one player (the lead for now). Top right: health, energy with cost notches, ricochet square, coins
    /// (.TopRight.cs). Bottom right: the face-button diamond + consumable square (.Diamond.cs). What each square shows:
    /// PlayerSquares. Boss bar: BossBarView; prompt: PromptView; buffs: BuffHudView. Sizes: HudConfig (640x360 px).
    /// </summary>
    public partial class HudView : MonoBehaviour, IDebugInfo
    {
        [SerializeField] private HudConfig config;
        [Tooltip("Square prefab (UI_Slot).")]
        [SerializeField] private SlotView slotPrefab;
        [Tooltip("Text prefab (UI_Label), for the coin count.")]
        [SerializeField] private TMP_Text labelPrefab;
        [Tooltip("Follow whoever is the lead player. Off = stay on the bound player (co-op HUDs later).")]
        [SerializeField] private bool followLead = true;
        [Tooltip("Ricochet ready cue: pulse size and length.")]
        [SerializeField] private RicochetReadyCueConfig readyCue;

        // Anchor groups: full-screen, children pin to a corner.
        private RectTransform topRightGroup, bottomRightGroup;

        private PlayerSquares squares;
        private Health playerHealth;
        private Energy playerEnergy;
        private Wallet wallet;
        private PadStyle? shownPadStyle; // last device style badges were drawn for (log on change)

        public HudConfig Config => config;
        /// <summary>The player shown, or null.</summary>
        public CombatTarget Player => squares?.Player;

        private void OnValidate()
        {
            ConfigAutoAssign.Fill(ref config, this);
            ConfigAutoAssign.Fill(ref readyCue, this);
        }

        private void Awake()
        {
            ConfigAutoAssign.Fill(ref config, this);
            ConfigAutoAssign.Fill(ref readyCue, this);
            squares = new PlayerSquares(config);
            topRightGroup = NewGroup("TopRight");
            bottomRightGroup = NewGroup("BottomRight");
            BuildTopRight();
            BuildDiamond();
        }

        private void LateUpdate()
        {
            if (followLead && Player != CombatTarget.Lead) Bind(CombatTarget.Lead);
            bool show = config != null && config.ShowHud && Player != null;
            SetActive(topRightGroup, show);
            SetActive(bottomRightGroup, show);
            if (!show) return;

            // Live from the config: tune it in Play mode.
            UpdateTopRight();
            UpdateDiamond();
            LogPadStyleChange();
        }

        /// <summary>Show this player. Null = nothing.</summary>
        public void Bind(CombatTarget target)
        {
            if (squares.Ricochet != null) squares.Ricochet.ReadyChanged -= OnRicochetReadyChanged;
            squares.Bind(target);
            if (squares.Ricochet != null) squares.Ricochet.ReadyChanged += OnRicochetReadyChanged;
            playerHealth = target != null ? target.GetComponentInChildren<Health>() : null;
            playerEnergy = target != null ? target.GetComponent<Energy>() : null;
            wallet = target != null ? target.GetComponent<Wallet>() : null;
            shownCoins = int.MinValue;
            GameLog.Write(LogCategory.State, target != null ? $"HUD: showing {target.name}" : "HUD: no player", this);
        }

        private void OnDestroy()
        {
            if (squares?.Ricochet != null) squares.Ricochet.ReadyChanged -= OnRicochetReadyChanged;
        }

        // ---------- Helpers ----------

        private RectTransform NewGroup(string groupName)
        {
            var go = new GameObject(groupName, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        private SlotView NewSlot(string slotName, Transform parent, Vector2 anchor)
        {
            SlotView slot = Instantiate(slotPrefab, parent);
            slot.name = slotName;
            RectTransform rt = slot.Rect;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            return slot;
        }

        private static void SetActive(Component c, bool on)
        {
            if (c != null && c.gameObject.activeSelf != on) c.gameObject.SetActive(on);
        }

        private void LogPadStyleChange()
        {
            InputDevice device = ButtonBadge.DeviceFor(squares.AttackAction);
            PadStyle? now = device is Gamepad ? ButtonBadge.StyleOf(device) : (PadStyle?)null;
            if (now == shownPadStyle) return;
            shownPadStyle = now;
            GameLog.Write(LogCategory.State, $"HUD: button badges now for {(now.HasValue ? now + " pad" : "keyboard / mouse")}", this);
        }

        // ---------- F1 ----------

        public string DebugTitle => "HUD";

        public void AppendDebugInfo(StringBuilder into)
        {
            into.Append("showing: ").AppendLine(Player != null ? Player.name : "nobody");
            if (Player == null) return;
            into.Append("badges for: ").AppendLine(shownPadStyle.HasValue ? shownPadStyle + " pad" : "keyboard / mouse");
            into.Append("ricochet: ").AppendLine(ricochetState);
            into.Append("weapon (left): ").AppendLine(weaponState);
            into.Append("slot 2 (top): ").AppendLine(topState);
            into.Append("slot 1 (right): ").AppendLine(rightState);
            into.Append("consumable: ").AppendLine(consumableState);
            into.Append("coins: ").AppendLine(shownCoins == int.MinValue ? "-" : shownCoins.ToString());
        }
    }
}
