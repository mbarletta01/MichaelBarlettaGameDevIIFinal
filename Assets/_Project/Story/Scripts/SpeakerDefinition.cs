using System;
using System.Collections.Generic;
using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// Someone who talks: name and portraits.
    ///   - untagged lines: the NPC's own Speaker
    ///   - [Name]: Speaker whose Tag Name matches (any case)
    ///   - [Name:expression]: that expression; unknown = default portrait
    /// Unknown tag = name only, no portrait. Listed in ContentCatalog automatically.
    /// </summary>
    [CreateAssetMenu(fileName = "Speaker", menuName = "GarlicGame/Speaker")]
    public class SpeakerDefinition : ContentAsset
    {
        [Serializable]
        public class Expression
        {
            [Tooltip("Tag suffix, e.g. angry for [Guard:angry].")]
            public string Name = "";
            public Sprite Portrait;
        }

        [Tooltip("Shown above the text.")]
        [SerializeField] private string displayName = "";
        [Tooltip("Name used in [ ] tags. Empty = Display Name.")]
        [SerializeField] private string tagName = "";
        [Tooltip("The usual face.")]
        [SerializeField] private Sprite portrait;
        [Tooltip("Other faces, picked with [Name:expression].")]
        [SerializeField] private List<Expression> expressions = new List<Expression>();

        public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
        public string TagName => string.IsNullOrEmpty(tagName) ? DisplayName : tagName;
        public Sprite Portrait => portrait;
        public IReadOnlyList<Expression> Expressions => expressions;

        /// <summary>Portrait for an expression; default if empty / unknown.</summary>
        public Sprite PortraitFor(string expression)
        {
            if (!string.IsNullOrEmpty(expression))
                foreach (Expression e in expressions)
                    if (e != null && e.Portrait != null && string.Equals(e.Name, expression, StringComparison.OrdinalIgnoreCase))
                        return e.Portrait;
            return portrait;
        }

        /// <summary>Does a [Name] tag mean this speaker?</summary>
        public bool Matches(string tag) => !string.IsNullOrEmpty(tag) && string.Equals(tag.Trim(), TagName, StringComparison.OrdinalIgnoreCase);

#if UNITY_EDITOR
        /// <summary>Editor only (tests): set basics.</summary>
        public void EditorSetUp(string newDisplayName, string newTagName, Sprite newPortrait)
        {
            displayName = newDisplayName;
            tagName = newTagName;
            portrait = newPortrait;
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif
    }
}
