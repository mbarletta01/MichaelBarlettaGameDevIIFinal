using System.Text;
using GarlicGame.Combat;
using GarlicGame.Systems;
using UnityEngine;

namespace GarlicGame.Player
{
    /// <summary>
    /// Bullet-time focus: during a fight chain, the screen dims and greys except around the garlic and its next
    /// target. View only. Look: ScreenEffectsSettings. Real time (runs through hitstop).
    /// </summary>
    public class RicochetFocusView : MonoBehaviour, IDebugInfo
    {
        [SerializeField] private PlayerRicochetSkill skill;
        [Tooltip("Full strength of the effect. 0 = off.")]
        [SerializeField, Range(0f, 1f)] private float strength = 1f;
        [Tooltip("Bright circle around the garlic (tiles).")]
        [SerializeField, Min(0f)] private float garlicRadius = 1.2f;
        [Tooltip("Bright circle around the next target (tiles), on top of its own size.")]
        [SerializeField, Min(0f)] private float targetPadding = 0.8f;
        [Tooltip("Fade in when the chain starts (per s).")]
        [SerializeField, Min(0.1f)] private float fadeInSpeed = 6f;
        [Tooltip("Fade out when it ends (per s).")]
        [SerializeField, Min(0.1f)] private float fadeOutSpeed = 3f;
        [Tooltip("Also during puzzle chains.")]
        [SerializeField] private bool inPuzzles;

        private readonly ScreenEffects.FocusPoint[] two = new ScreenEffects.FocusPoint[2];
        private readonly ScreenEffects.FocusPoint[] one = new ScreenEffects.FocusPoint[1];
        private float shown;

        private void Awake()
        {
            if (skill == null) skill = GetComponent<PlayerRicochetSkill>();
        }

        private void OnDisable()
        {
            shown = 0f;
            ScreenEffects.SetFocus(this, 0f);
        }

        private void Update()
        {
            bool on = skill != null && (skill.IsFighting || (inPuzzles && skill.IsActive));
            shown = Mathf.MoveTowards(shown, on ? strength : 0f, (on ? fadeInSpeed : fadeOutSpeed) * Time.unscaledDeltaTime);
            if (shown <= 0f) { ScreenEffects.SetFocus(this, 0f); return; }

            var garlic = new ScreenEffects.FocusPoint { World = BodyScale.PointAboveFeet(transform, 0.5f), Radius = garlicRadius };
            Hurtbox target = skill.NextTarget;
            if (target == null || target.Collider == null)
            {
                one[0] = garlic;
                ScreenEffects.SetFocus(this, shown, one);
                return;
            }
            two[0] = garlic;
            two[1] = new ScreenEffects.FocusPoint
            {
                World = PlayerWindUpSkill.CenterOf(target.Collider),
                Radius = PlayerWindUpSkill.ExtentOf(target.Collider) + targetPadding,
            };
            ScreenEffects.SetFocus(this, shown, two);
        }

        public string DebugTitle => "Ricochet focus";

        public void AppendDebugInfo(StringBuilder into) => into.AppendLine(shown > 0f ? $"showing {shown:0.00}" : "off");
    }
}
