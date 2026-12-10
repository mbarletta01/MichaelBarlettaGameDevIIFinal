using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// A slottable ability (Gather, Pinball, Spin…): what the loadout and the bag show. The skill component on the
    /// Player points at its own asset. Saved by Id. Unlocking stays on the skill (Unlocked When).
    /// Ricochet has none: it is always equipped on its own button (its square's look: HudConfig).
    /// </summary>
    [CreateAssetMenu(fileName = "Ability", menuName = "GarlicGame/Player/Ability")]
    public class AbilityDefinition : ContentAsset
    {
        [SerializeField] private string displayName = "Ability";
        [Tooltip("Bag text.")]
        [SerializeField, TextArea] private string description = "";

        [Header("Square (HUD + bag)")]
        [Tooltip("Optional: replaces the placeholder once there is art.")]
        [SerializeField] private Sprite icon;
        [Tooltip("Square colour while there's no icon.")]
        [SerializeField] private Color placeholderColor = new Color(0.45f, 0.6f, 0.75f);
        [Tooltip("2 letters on the square while there's no icon. Empty = first letters of the name.")]
        [SerializeField] private string shortTag = "";

        public string DisplayName => displayName;
        public string Description => description;
        public Sprite Icon => icon;
        public Color PlaceholderColor => placeholderColor;
        /// <summary>2-letter tag for the square ("GA").</summary>
        public string ShortTag => SlotTag.For(shortTag, displayName);
    }
}
