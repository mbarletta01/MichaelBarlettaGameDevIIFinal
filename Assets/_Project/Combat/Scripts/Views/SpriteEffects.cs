using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>
    /// The one writer of a character sprite's shader effects (Character Sprite material):
    /// colour scheme, status tint, flash, outline. Views set channels; this sends them to the GPU each frame.
    /// Goes on the sprite (Visual/Body). Other material = does nothing.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteEffects : MonoBehaviour
    {
        private static readonly int HueShiftId = Shader.PropertyToID("_HueShift");
        private static readonly int SaturationId = Shader.PropertyToID("_Saturation");
        private static readonly int BrightnessId = Shader.PropertyToID("_Brightness");
        private static readonly int StatusColorId = Shader.PropertyToID("_StatusColor");
        private static readonly int StatusAmountId = Shader.PropertyToID("_StatusAmount");
        private static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");
        private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
        private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");
        private static readonly int OutlineAmountId = Shader.PropertyToID("_OutlineAmount");
        private static readonly int SpriteUVRectId = Shader.PropertyToID("_SpriteUVRect");
        private static readonly int SpriteTexelSizeId = Shader.PropertyToID("_SpriteTexelSize");

        [Tooltip("Recolour of this character. Empty = original colours.")]
        [SerializeField] private ColorScheme colorScheme;

        private SpriteRenderer spriteRenderer;
        private MaterialPropertyBlock block;
        private Color flashColor = Color.white, statusColor = Color.white, outlineColor = Color.white;
        private float flashAmount, statusAmount, outlineAmount;

        public SpriteRenderer Renderer => spriteRenderer;

        /// <summary>The material can show effects (Character Sprite shader).</summary>
        public bool ShaderReady => spriteRenderer != null && spriteRenderer.sharedMaterial != null &&
                                   spriteRenderer.sharedMaterial.HasProperty(FlashAmountId);

        public ColorScheme ColorScheme { get => colorScheme; set => colorScheme = value; }

        public void SetFlash(Color color, float amount) { flashColor = color; flashAmount = amount; }
        public void SetStatus(Color color, float amount) { statusColor = color; statusAmount = amount; }
        public void SetOutline(Color color, float amount) { outlineColor = color; outlineAmount = amount; }

        /// <summary>Effects on this character's sprite, or null.</summary>
        public static SpriteEffects On(Component character) =>
            character != null ? character.GetComponentInChildren<SpriteEffects>() : null;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            block = new MaterialPropertyBlock();
        }

        // Late: after the animator picked this frame's sprite (outline needs its rect).
        private void LateUpdate()
        {
            if (!ShaderReady) return;
            spriteRenderer.GetPropertyBlock(block);
            block.SetFloat(HueShiftId, colorScheme != null ? colorScheme.HueShift : 0f);
            block.SetFloat(SaturationId, colorScheme != null ? colorScheme.Saturation : 1f);
            block.SetFloat(BrightnessId, colorScheme != null ? colorScheme.Brightness : 1f);
            block.SetColor(StatusColorId, statusColor);
            block.SetFloat(StatusAmountId, statusAmount);
            block.SetColor(FlashColorId, flashColor);
            block.SetFloat(FlashAmountId, flashAmount);
            block.SetColor(OutlineColorId, outlineColor);
            block.SetFloat(OutlineAmountId, outlineAmount);
            if (outlineAmount > 0f)
            {
                Sprite sprite = spriteRenderer.sprite;
                block.SetVector(SpriteUVRectId, FrameRect(sprite));
                if (sprite != null && sprite.texture != null)
                    block.SetVector(SpriteTexelSizeId, new Vector4(1f / sprite.texture.width, 1f / sprite.texture.height, 0f, 0f));
            }
            spriteRenderer.SetPropertyBlock(block);
        }

        // Current frame in UV space: the outline must not read the next frame on the sheet.
        private static Vector4 FrameRect(Sprite sprite)
        {
            if (sprite == null || sprite.texture == null) return new Vector4(0f, 0f, 1f, 1f);
            if (sprite.packed && sprite.packingMode == SpritePackingMode.Tight) return new Vector4(0f, 0f, 1f, 1f);
            Rect r = sprite.textureRect;
            float w = sprite.texture.width, h = sprite.texture.height;
            return new Vector4(r.xMin / w, r.yMin / h, r.xMax / w, r.yMax / h);
        }
    }
}
