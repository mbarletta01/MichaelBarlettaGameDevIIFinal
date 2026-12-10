using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Player
{
    /// <summary>
    /// Shared look for every PlayerWindUpSkill on the Player:
    ///   - spinning ring (SpinRingAmount), flashes on TimedPressCounted
    ///   - result text (GOOD / EARLY / MISS / NO TARGET / FLIP / WHIP, ResultShown)
    ///   - status line in the top-left readout
    /// Skill previews: their own views. Read-only. Look: SpinningTopViewConfig.
    /// </summary>
    public class SpinningTopView : MonoBehaviour, IGuiDrawer
    {
        [SerializeField] private SpinningTopViewConfig look;

        // Ring sort order among placeholder lines.
        private const int RingSortingOrder = 14;
        private const int RingSegments = 20;

        /// <summary>One skill's ring, last result, listeners.</summary>
        private class SkillDisplay
        {
            public PlayerWindUpSkill Skill;
            public LineRenderer Ring;
            public float RingAngle;          // accumulated, so a speed change doesn't make the ring jump
            public Color FlashColor;
            public float FlashUntil = -1f;   // real time
            public string Text;
            public Color TextColor;
            public int TextSize;
            public float TextUntil = -1f;    // real time
            public System.Action<string, PlayerWindUpSkill.ResultKind> OnResult;
            public System.Action<PlayerWindUpSkill.ResultKind, Vector2> OnTimedPress;
        }

        private SkillDisplay[] displays = new SkillDisplay[0];

        private void OnValidate() => ConfigAutoAssign.Fill(ref look, this);

        private void Awake()
        {
            ConfigAutoAssign.Fill(ref look, this);
            if (look == null) Debug.LogError($"{name}: SpinningTopView has no SpinningTopViewConfig.", this);

            PlayerWindUpSkill[] skills = GetComponents<PlayerWindUpSkill>();
            displays = new SkillDisplay[skills.Length];
            for (int i = 0; i < skills.Length; i++)
            {
                var d = new SkillDisplay { Skill = skills[i] };
                d.Ring = DebugShapes.CreateLine(transform, $"{skills[i].SkillName}SpinRing",
                    look != null ? look.LineMaterial : null, RingSortingOrder, look != null ? look.SpinRingWidth : 0.08f);
                d.Ring.loop = false;
                d.Ring.enabled = false;
                d.OnResult = (text, kind) => ShowText(d, text, kind);
                d.OnTimedPress = (kind, at) => Flash(d, kind);
                displays[i] = d;
            }
        }

        private void OnEnable()
        {
            ImmediateGui.Add(this);
            foreach (SkillDisplay d in displays)
            {
                d.Skill.ResultShown += d.OnResult;
                d.Skill.TimedPressCounted += d.OnTimedPress;
            }
        }

        private void OnDisable()
        {
            ImmediateGui.Remove(this);
            foreach (SkillDisplay d in displays)
            {
                d.Skill.ResultShown -= d.OnResult;
                d.Skill.TimedPressCounted -= d.OnTimedPress;
                if (d.Ring != null) d.Ring.enabled = false;
            }
        }

        private void ShowText(SkillDisplay d, string text, PlayerWindUpSkill.ResultKind kind)
        {
            if (look == null) return;
            d.Text = text;
            d.TextColor = ColorFor(kind);
            d.TextSize = SizeFor(kind);
            d.TextUntil = Time.unscaledTime + look.ResultTextDuration;
        }

        private void Flash(SkillDisplay d, PlayerWindUpSkill.ResultKind kind)
        {
            if (look == null) return;
            d.FlashColor = ColorFor(kind);
            d.FlashUntil = Time.unscaledTime + look.SpinFlashDuration;
        }

        /// <summary>Result colour: gold PERFECT, green GOOD, orange EARLY, red MISS, white plain.</summary>
        private Color ColorFor(PlayerWindUpSkill.ResultKind kind)
        {
            switch (kind)
            {
                case PlayerWindUpSkill.ResultKind.Perfect: return look.PerfectColor;
                case PlayerWindUpSkill.ResultKind.Good: return look.GoodColor;
                case PlayerWindUpSkill.ResultKind.Early: return look.EarlyColor;
                case PlayerWindUpSkill.ResultKind.Miss: return look.MissColor;
                default: return Color.white;
            }
        }

        // 0 = default size (plain texts).
        private int SizeFor(PlayerWindUpSkill.ResultKind kind) =>
            kind == PlayerWindUpSkill.ResultKind.Perfect ? look.PerfectFontSize
            : kind == PlayerWindUpSkill.ResultKind.Plain ? 0
            : look.ResultFontSize;

        // LateUpdate: uses this frame's position.
        private void LateUpdate()
        {
            if (look == null) return;
            foreach (SkillDisplay d in displays) DrawRing(d);
        }

        private void DrawRing(SkillDisplay d)
        {
            float amount = d.Skill.isActiveAndEnabled ? d.Skill.SpinRingAmount : 0f;
            d.Ring.enabled = amount > 0f;
            if (amount <= 0f) return;

            d.RingAngle += Time.unscaledDeltaTime * look.SpinVisualSpeed * amount;
            float a = d.RingAngle * Mathf.Deg2Rad;
            Color color = Time.unscaledTime < d.FlashUntil ? d.FlashColor : look.SpinColor;
            DebugShapes.DrawArc(d.Ring, d.Skill.BodyCenter, new Vector2(Mathf.Cos(a), Mathf.Sin(a)),
                look.SpinRingRadius * BodyScale.Size(transform), look.SpinRingArc, color, RingSegments);
        }

        public void DrawGui()
        {
            if (look == null) return;
            foreach (SkillDisplay d in displays)
            {
                if (!d.Skill.isActiveAndEnabled) continue;
                if (look.ShowReadout && DebugGUI.ShowDebugText) // debug text (F2); readiness is on the HUD
                    GUI.Label(DebugGUI.CornerLine(d.Skill.ReadoutLine),
                        $"{d.Skill.SkillName} [{d.Skill.BindingHint}]: {d.Skill.StatusText}");
                if (Time.unscaledTime < d.TextUntil && !string.IsNullOrEmpty(d.Text))
                    DebugGUI.WorldLabel(d.Skill.OverHead, d.Text, d.TextColor, d.TextSize);
            }
        }
    }
}
