using UnityEngine;
using UnityEngine.Rendering;

namespace GarlicGame.Data
{
    /// <summary>
    /// Ricochet "bullet time" look (RicochetBulletTimeView): afterimages + screen effect. Presentation only.
    /// Real slow-down: the skill's Chain Time Scale.
    /// </summary>
    [CreateAssetMenu(fileName = "RicochetBulletTime", menuName = "GarlicGame/Skills/Ricochet Bullet Time Look")]
    public class RicochetBulletTimeConfig : ScriptableObject
    {
        [Header("Afterimages")]
        [Tooltip("Afterimages while flying.")]
        [SerializeField] private bool afterimages = true;
        [Tooltip("Spacing (real s). Lower = denser.")]
        [SerializeField, Min(0.01f)] private float afterimageInterval = 0.035f;
        [Tooltip("Fade-out (real s).")]
        [SerializeField, Min(0.02f)] private float afterimageLifetime = 0.2f;
        [Tooltip("Colour + start opacity.")]
        [SerializeField] private Color afterimageColor = new Color(0.7f, 0.9f, 1f, 0.55f);
        [Tooltip("Max on screen.")]
        [SerializeField, Range(1, 32)] private int maxAfterimages = 10;

        [Header("Screen effect")]
        [Tooltip("Volume Profile during the chain. Empty = none.")]
        [SerializeField] private VolumeProfile screenEffect;
        [Tooltip("Blend strength.")]
        [SerializeField, Range(0f, 1f)] private float screenEffectStrength = 1f;
        [Tooltip("Fade in (real s).")]
        [SerializeField, Min(0f)] private float fadeIn = 0.1f;
        [Tooltip("Fade out (real s).")]
        [SerializeField, Min(0f)] private float fadeOut = 0.3f;

        public bool Afterimages => afterimages;
        public float AfterimageInterval => afterimageInterval;
        public float AfterimageLifetime => afterimageLifetime;
        public Color AfterimageColor => afterimageColor;
        public int MaxAfterimages => maxAfterimages;
        public VolumeProfile ScreenEffect => screenEffect;
        public float ScreenEffectStrength => screenEffectStrength;
        public float FadeIn => fadeIn;
        public float FadeOut => fadeOut;
    }
}
