using System.Collections.Generic;
using UnityEngine;

namespace GarlicGame.UI
{
    /// <summary>
    /// Hook for real button pictures later: a sprite per pad style + control ("buttonEast"). None found = the text
    /// badge. Assign on SlotStyle. Empty for now.
    /// </summary>
    [CreateAssetMenu(fileName = "ButtonGlyphs", menuName = "GarlicGame/UI/Button Glyphs")]
    public class ButtonGlyphSet : ScriptableObject
    {
        [System.Serializable]
        public struct Entry
        {
            public PadStyle Style;
            [Tooltip("Control name, e.g. buttonEast, leftShoulder.")]
            public string Control;
            public Sprite Sprite;
        }

        [SerializeField] private List<Entry> entries = new List<Entry>();

        /// <summary>The sprite for this pad control, or null.</summary>
        public Sprite Find(PadStyle style, string control)
        {
            foreach (Entry e in entries)
                if (e.Style == style && e.Control == control) return e.Sprite;
            return null;
        }
    }
}
