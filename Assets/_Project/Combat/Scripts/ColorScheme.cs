using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>A recolour of a character's art (flavours, elites). Set on its SpriteEffects. Needs the Character Sprite material.</summary>
    [CreateAssetMenu(fileName = "Scheme_", menuName = "GarlicGame/Combat/Color Scheme")]
    public class ColorScheme : ScriptableObject
    {
        [Tooltip("Hue turn (degrees). 120 = red to green.")]
        [SerializeField, Range(-180f, 180f)] private float hueShift;
        [Tooltip("1 = unchanged, 0 = grey.")]
        [SerializeField, Range(0f, 2f)] private float saturation = 1f;
        [Tooltip("1 = unchanged.")]
        [SerializeField, Range(0f, 2f)] private float brightness = 1f;

        public float HueShift => hueShift;
        public float Saturation => saturation;
        public float Brightness => brightness;
    }
}
