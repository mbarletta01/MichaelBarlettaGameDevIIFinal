using GarlicGame.Systems;
using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// Base for every item: one kind of item (owned copies are ItemStacks). One asset shared everywhere.
    /// Plain = just sits in the bag. Usable items override CanUse / TryUse (see ConsumableItem).
    /// Saved by Id; renames are safe.
    /// </summary>
    [CreateAssetMenu(fileName = "Item", menuName = "GarlicGame/Items/Basic Item")]
    public class ItemDefinition : ContentAsset
    {
        [SerializeField] private string displayName = "";
        [TextArea, SerializeField] private string description = "";

        [Tooltip("Optional: shown in UI once there is art.")]
        [SerializeField] private Sprite icon;

        [Tooltip("Square colour while there's no icon.")]
        [SerializeField] private Color placeholderColor = new Color(0.55f, 0.5f, 0.45f);
        [Tooltip("2 letters on the square while there's no icon. Empty = first letters of the name.")]
        [SerializeField] private string shortTag = "";

        [Tooltip("How many fit in one inventory slot.")]
        [SerializeField, Min(1)] private int maxStack = 99;

        [Tooltip("Base price. Shops mark up when selling, pay a fraction when buying.")]
        [SerializeField, Min(0)] private int baseValue = 10;

        [Tooltip("Key items can't be sold or dropped.")]
        [SerializeField] private bool isKeyItem;

        /// <summary>Falls back to the file name.</summary>
        public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
        public string Description => description;
        public Sprite Icon => icon;
        public Color PlaceholderColor => placeholderColor;
        /// <summary>2-letter tag for the square ("SH").</summary>
        public string ShortTag => SlotTag.For(shortTag, DisplayName);
        public int MaxStack => maxStack;
        public int BaseValue => baseValue;
        public bool IsKeyItem => isKeyItem;

        /// <summary>Sellable and droppable.</summary>
        public virtual bool CanBeTraded => !isKeyItem;

        /// <summary>Shows a Use button. Plain items can't be used.</summary>
        public virtual bool CanUse => false;

        /// <summary>Use button text ("Use", "Equip").</summary>
        public virtual string UseLabel => "Use";

        /// <summary>One is removed after a successful use. Equipment stays.</summary>
        public virtual bool UsedUpOnUse => true;

        /// <summary>Apply the effect. True = worked (one removed if Used Up On Use). False = nothing happened.</summary>
        public virtual bool TryUse(IInteractor user) => false;
    }
}
