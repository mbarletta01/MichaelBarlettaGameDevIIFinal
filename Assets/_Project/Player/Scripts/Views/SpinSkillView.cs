using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Player
{
    /// <summary>
    /// Spin look. Read-only.
    ///   wind-up   launch arrow, longer with more wind-up
    ///   spinning  spin meter with whip zone; green = whip works now
    /// Ring and WHIP / EARLY text: SpinningTopView. Look: SpinningTopViewConfig.
    /// </summary>
    [RequireComponent(typeof(PlayerSpinSkill))]
    public class SpinSkillView : MonoBehaviour, IGuiDrawer
    {
        [SerializeField] private SpinningTopViewConfig look;

        private const int LineOrder = 13; // draw order among the placeholder lines (not a feel number)

        private PlayerSpinSkill skill;
        private LineRenderer aimArrow;

        private void OnValidate() => ConfigAutoAssign.Fill(ref look, this);

        private void Awake()
        {
            ConfigAutoAssign.Fill(ref look, this);
            skill = GetComponent<PlayerSpinSkill>();
            if (look == null)
            {
                Debug.LogError($"{name}: SpinSkillView has no SpinningTopViewConfig.", this);
                enabled = false;
                return;
            }
            aimArrow = DebugShapes.CreateLine(transform, "SpinAimArrow", look.LineMaterial, LineOrder, look.ArrowWidth);
            aimArrow.loop = false;
            aimArrow.enabled = false;
        }

        private void OnDisable()
        {
            ImmediateGui.Remove(this);
            if (aimArrow != null) aimArrow.enabled = false;
        }

        // LateUpdate: uses this frame's aim.
        private void LateUpdate()
        {
            aimArrow.enabled = skill.IsWindingUp;
            if (!skill.IsWindingUp) return;

            Color color = look.ChargeColor(skill.MinWindUpReached, skill.Charge);
            Vector2 from = skill.FeetCenter;
            Vector2 to = from + skill.AimDirection * Mathf.Lerp(look.ArrowLength.x, look.ArrowLength.y, skill.Charge);
            aimArrow.positionCount = 2;
            aimArrow.startColor = color;
            aimArrow.endColor = color;
            aimArrow.SetPosition(0, from);
            aimArrow.SetPosition(1, to);
        }

        private void OnEnable() => ImmediateGui.Add(this);

        public void DrawGui()
        {
            SpinSkillConfig config = skill.Config;
            if (look == null || config == null || !skill.IsSpinning) return;
            bool whipNow = config.UseWhip && SpinRules.InWhipZone(skill.SpinAmount, config.WhipZone);
            DebugGUI.WorldBar(skill.OverHead + Vector3.up * 0.45f, skill.SpinAmount,
                whipNow ? look.PressNowColor : look.SpinMeterColor,
                look.SpinMeterSize.x, look.SpinMeterSize.y, config.UseWhip ? config.WhipZone : -1f, look.WhipZoneMarkColor);
        }
    }
}
