using GarlicGame.Combat;
using GarlicGame.Systems;
using UnityEngine;

namespace GarlicGame.Enemies
{
    /// <summary>
    /// Shield's guard arc (flashes on a block, orange in the bash windup), the bash hit box, and the guard bar
    /// over its head (GuardMeter: fill = guard left, white blink on a chip, red while broken). View only.
    /// </summary>
    [RequireComponent(typeof(ShieldEnemy))]
    public class ShieldView : MonoBehaviour
    {
        [SerializeField] private Material lineMaterial;
        [SerializeField] private Color guardColor = new Color(0.4f, 0.6f, 1f, 0.9f);
        [SerializeField] private Color bashWindupColor = new Color(1f, 0.6f, 0.1f, 1f);
        [SerializeField] private Color blockFlashColor = Color.white;
        [SerializeField] private Color bashHitboxColor = new Color(1f, 0.2f, 0.2f, 0.8f);
        [Tooltip("Block flash length (real s).")]
        [SerializeField, Min(0f)] private float blockFlashDuration = 0.1f;
        [Tooltip("Guard arc radius (body heights).")]
        [SerializeField, Min(0.1f)] private float guardVisualRadius = 0.8f;

        [Header("Guard Bar (placeholder)")]
        [Tooltip("Bar length at full guard (tiles). 0 = no bar.")]
        [SerializeField, Min(0f)] private float barLength = 0.9f;
        [Tooltip("Bar thickness (tiles).")]
        [SerializeField, Min(0.01f)] private float barThickness = 0.09f;
        [Tooltip("Gap above the head (tiles).")]
        [SerializeField] private float barAboveHead = 0.15f;
        [SerializeField] private Color barBackColor = new Color(0f, 0f, 0f, 0.6f);
        [SerializeField] private Color barBrokenColor = new Color(1f, 0.25f, 0.2f, 0.9f);
        [Tooltip("Bar blink on a chip (real s).")]
        [SerializeField, Min(0f)] private float chipFlashDuration = 0.12f;
        [Tooltip("Reduce Flashing option: blink strength 0..1.")]
        [SerializeField, Range(0f, 1f)] private float reducedFlashAmount = 0.35f;

        private ShieldEnemy shield;
        private LineRenderer guardArc;
        private LineRenderer bashBox;
        private LineRenderer barBack, barFill;
        private float flashUntil = -1f;
        private float chipFlashUntil = -1f;

        private void Awake()
        {
            shield = GetComponent<ShieldEnemy>();
            guardArc = DebugShapes.CreateLine(transform, "GuardArc", lineMaterial, 6, 0.12f);
            bashBox = DebugShapes.CreateLine(transform, "BashBox", lineMaterial, 7, 0.06f);
            barBack = DebugShapes.CreateLine(transform, "GuardBarBack", lineMaterial, 8, barThickness);
            barFill = DebugShapes.CreateLine(transform, "GuardBarFill", lineMaterial, 9, barThickness);
            bashBox.enabled = false;
            foreach (LineRenderer line in new[] { barBack, barFill })
            {
                line.loop = false;
                line.enabled = false;
            }
        }

        private void OnEnable()
        {
            shield.Blocked += OnBlocked;
            WatchGuard();
        }

        private void OnDisable()
        {
            shield.Blocked -= OnBlocked;
            if (guard != null) guard.Chipped -= OnChipped;
            guard = null;
        }

        // The meter may be added in ShieldEnemy.Awake, after our OnEnable: retried each frame until found.
        private GuardMeter guard;
        private void WatchGuard()
        {
            if (guard != null || shield.Guard == null) return;
            guard = shield.Guard;
            guard.Chipped += OnChipped;
        }

        private void OnBlocked() => flashUntil = Time.unscaledTime + blockFlashDuration;
        private void OnChipped(float amount) => chipFlashUntil = Time.unscaledTime + chipFlashDuration;

        private void LateUpdate()
        {
            guardArc.enabled = shield.IsGuarding;
            if (guardArc.enabled)
            {
                Color color = Time.unscaledTime < flashUntil ? blockFlashColor
                    : shield.IsBashWindingUp ? bashWindupColor
                    : guardColor;
                DebugShapes.DrawArc(guardArc, shield.BodyCenter, shield.Facing,
                    guardVisualRadius * BodyScale.Size(transform), shield.GuardArc, color);
            }

            bashBox.enabled = shield.IsBashActive;
            if (bashBox.enabled) DrawBashBox();
            DrawGuardBar();
        }

        /// <summary>Back = full length; fill = guard left. Broken: whole bar red. No meter or dead: hidden.</summary>
        private void DrawGuardBar()
        {
            WatchGuard();
            bool show = barLength > 0f && guard != null && guard.HasMeter && !shield.IsDead;
            barBack.enabled = show;
            barFill.enabled = show && !guard.IsBroken && guard.Fraction > 0f;
            if (!show) return;

            Vector2 left = BodyScale.PointAboveFeet(transform, 1f) + new Vector2(-barLength * 0.5f, barAboveHead);
            SetBar(barBack, left, barLength, guard.IsBroken ? barBrokenColor : barBackColor);
            if (!barFill.enabled) return;

            float blink = Time.unscaledTime < chipFlashUntil ? (PlayerOptions.ReduceFlashing ? reducedFlashAmount : 1f) : 0f;
            SetBar(barFill, left, barLength * guard.Fraction, Color.Lerp(guardColor, blockFlashColor, blink));
        }

        private static void SetBar(LineRenderer line, Vector2 left, float length, Color color)
        {
            line.positionCount = 2;
            line.startColor = color;
            line.endColor = color;
            line.SetPosition(0, left);
            line.SetPosition(1, left + Vector2.right * length);
        }

        private void DrawBashBox()
        {
            shield.GetBashBox(out Vector2 center, out Vector2 size, out _);
            Vector2 facing = shield.Facing;
            Vector2 along = facing * (size.x * 0.5f);
            Vector2 across = new Vector2(-facing.y, facing.x) * (size.y * 0.5f);
            bashBox.positionCount = 4;
            bashBox.startColor = bashHitboxColor;
            bashBox.endColor = bashHitboxColor;
            bashBox.SetPosition(0, center + along + across);
            bashBox.SetPosition(1, center + along - across);
            bashBox.SetPosition(2, center - along - across);
            bashBox.SetPosition(3, center - along + across);
        }
    }
}
