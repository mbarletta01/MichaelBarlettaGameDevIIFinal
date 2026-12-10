using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>Look of the full-screen effects (ScreenEffectsRendererFeature). When they show: the views' own fields.</summary>
    [CreateAssetMenu(fileName = "ScreenEffectsSettings", menuName = "GarlicGame/Screen Effects Settings")]
    public class ScreenEffectsSettings : ScriptableObject
    {
        [Header("Low health edge")]
        [Tooltip("Edge colour. Alpha = darkest it gets at full strength.")]
        [SerializeField] private Color vignetteColor = new Color(0.35f, 0f, 0.02f, 0.75f);
        [Tooltip("Clear middle (share of screen height). Bigger = thinner edge.")]
        [SerializeField, Range(0f, 1f)] private float vignetteSize = 0.45f;
        [Tooltip("Fade from clear to edge colour (share of screen height).")]
        [SerializeField, Range(0.01f, 1f)] private float vignetteSoftness = 0.45f;

        [Header("Focus (bullet time)")]
        [Tooltip("How dark everything outside the circles gets. 0 = no dimming.")]
        [SerializeField, Range(0f, 1f)] private float focusDim = 0.45f;
        [Tooltip("How grey everything outside the circles gets. 1 = black and white.")]
        [SerializeField, Range(0f, 1f)] private float focusDesaturate = 0.7f;
        [Tooltip("Colour laid over the dimmed area (white = none).")]
        [SerializeField] private Color focusTint = new Color(0.85f, 0.9f, 1f, 1f);
        [Tooltip("Soft edge of the bright circles (tiles).")]
        [SerializeField, Min(0f)] private float focusSoftness = 0.8f;

        public Color VignetteColor => vignetteColor;
        public float VignetteSize => vignetteSize;
        public float VignetteSoftness => vignetteSoftness;
        public float FocusDim => focusDim;
        public float FocusDesaturate => focusDesaturate;
        public Color FocusTint => focusTint;
        public float FocusSoftness => focusSoftness;
    }
}
