using GarlicGame.Combat;
using UnityEngine;

namespace GarlicGame.Player
{
    /// <summary>
    /// Guard look: arc covering exactly Guard Arc. Watches PlayerGuard only.
    ///   raised          — blue arc
    ///   perfect window  — brighter, thicker
    ///   blocked         — white flash
    ///   perfect guard   — gold flash, briefly bigger
    /// Real art: shield sprite / pose on the same events.
    /// </summary>
    [RequireComponent(typeof(PlayerGuard))]
    public class GuardView : MonoBehaviour
    {
        [Tooltip("Optional; made at runtime if empty.")]
        [SerializeField] private LineRenderer arc;
        [Tooltip("Material for a runtime line. Empty = default unlit.")]
        [SerializeField] private Material lineMaterial;
        [SerializeField] private int sortingOrder = 11;

        [Header("Shape")]
        [Tooltip("Arc distance from the body centre, in body heights.")]
        [SerializeField, Min(0.1f)] private float radius = 0.75f;
        [SerializeField, Min(0.01f)] private float width = 0.12f;
        [Tooltip("Extra width in the perfect window / flash.")]
        [SerializeField, Min(0f)] private float perfectExtraWidth = 0.08f;
        [Tooltip("Height of the body's centre above the feet, in body heights.")]
        [SerializeField] private float bodyCenterHeight = 0.5f;
        [SerializeField, Range(4, 48)] private int segments = 20;

        [Header("Colours")]
        [SerializeField] private Color shieldColor = new Color(0.4f, 0.6f, 1f, 0.9f);
        [SerializeField] private Color perfectWindowColor = new Color(0.8f, 1f, 1f, 1f);
        [SerializeField] private Color blockFlashColor = Color.white;
        [SerializeField] private Color perfectFlashColor = new Color(1f, 1f, 0.3f, 1f);
        [Tooltip("Real seconds the block / perfect flashes last.")]
        [SerializeField, Min(0f)] private float flashDuration = 0.25f;

        private PlayerGuard guard;
        private float flashUntil = -1f; // real time
        private bool flashIsPerfect;

        private void Awake()
        {
            guard = GetComponent<PlayerGuard>();
            if (arc == null) arc = DebugShapes.CreateLine(transform, "GuardArc", lineMaterial, sortingOrder, width);
            arc.enabled = false;
        }

        private void OnEnable()
        {
            guard.Blocked += OnBlocked;
            guard.PerfectGuarded += OnPerfect;
        }

        private void OnDisable()
        {
            guard.Blocked -= OnBlocked;
            guard.PerfectGuarded -= OnPerfect;
            if (arc != null) arc.enabled = false;
        }

        private void OnBlocked() { flashUntil = Time.unscaledTime + flashDuration; flashIsPerfect = false; }
        private void OnPerfect() { flashUntil = Time.unscaledTime + flashDuration; flashIsPerfect = true; }

        private void LateUpdate()
        {
            bool flashing = Time.unscaledTime < flashUntil;
            arc.enabled = guard.IsGuarding || flashing;
            if (!arc.enabled || guard.Config == null) return;

            bool bright = (flashing && flashIsPerfect) || (!flashing && guard.InPerfectWindow);
            Color color = flashing ? (flashIsPerfect ? perfectFlashColor : blockFlashColor)
                : guard.InPerfectWindow ? perfectWindowColor
                : shieldColor;

            float body = BodyScale.Size(transform);
            arc.widthMultiplier = (width + (bright ? perfectExtraWidth : 0f)) * body;
            // Max 330°: keeps the facing gap visible.
            float degrees = Mathf.Min(guard.Config.GuardArc, 330f);
            DebugShapes.DrawArc(arc, BodyScale.PointAboveFeet(transform, bodyCenterHeight), guard.GuardDirection,
                radius * body * (flashing && flashIsPerfect ? 1.15f : 1f), degrees, color, segments);
        }
    }
}
