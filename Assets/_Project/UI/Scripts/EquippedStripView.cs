using GarlicGame.Combat;
using GarlicGame.Data;
using TMPro;
using UnityEngine;

namespace GarlicGame.UI
{
    /// <summary>
    /// The bag's "equipped" strip: ricochet (fixed), the face-button diamond and the consumable, the same squares
    /// and badges as the HUD (PlayerSquares). Positions are from the strip's centre. Watches only.
    /// </summary>
    public class EquippedStripView : MonoBehaviour
    {
        [SerializeField] private HudConfig config;
        [Tooltip("Square prefab (UI_Slot).")]
        [SerializeField] private SlotView slotPrefab;
        [Tooltip("Text prefab (UI_Label), for the 'fixed' note under ricochet.")]
        [SerializeField] private TMP_Text labelPrefab;
        [Tooltip("Square size (px).")]
        [SerializeField, Min(4f)] private float squareSize = 16f;
        [Tooltip("Diamond: centre to each square's centre (px).")]
        [SerializeField, Min(0f)] private float diamondSpacing = 17f;
        [Tooltip("Ricochet square, from the strip centre (px).")]
        [SerializeField] private Vector2 ricochetAt = new Vector2(-72f, 4f);
        [Tooltip("Consumable square, from the strip centre (px).")]
        [SerializeField] private Vector2 consumableAt = new Vector2(56f, -8f);
        [Tooltip("Note under the ricochet square.")]
        [SerializeField] private string ricochetNote = "fixed";

        private PlayerSquares squares;
        private SlotView ricochet, weapon, top, right, dodge, consumable;
        private TMP_Text note;

        private void OnValidate() => ConfigAutoAssign.Fill(ref config, this);

        private void Awake()
        {
            ConfigAutoAssign.Fill(ref config, this);
            squares = new PlayerSquares(config);
            ricochet = NewSlot("Ricochet");
            weapon = NewSlot("Weapon");
            top = NewSlot("Slot 2");
            right = NewSlot("Slot 1");
            dodge = NewSlot("Dodge");
            consumable = NewSlot("Consumable");
            if (labelPrefab != null)
            {
                note = Instantiate(labelPrefab, transform);
                note.name = "RicochetNote";
                note.alignment = TextAlignmentOptions.Top;
                note.raycastTarget = false;
            }
        }

        /// <summary>Whose squares. Null = empty.</summary>
        public void Bind(CombatTarget player) => squares.Bind(player);

        private void LateUpdate()
        {
            if (squares.Player == null) return;
            float s = diamondSpacing;
            Place(ricochet, ricochetAt);
            Place(weapon, new Vector2(-s, 0f));
            Place(top, new Vector2(0f, s));
            Place(right, new Vector2(s, 0f));
            Place(dodge, new Vector2(0f, -s));
            Place(consumable, consumableAt);

            squares.FillRicochet(ricochet);
            squares.FillWeapon(weapon);
            squares.FillAbility(top, 1);
            squares.FillAbility(right, 0);
            squares.FillDodge(dodge);
            squares.FillConsumable(consumable);

            if (note != null)
            {
                note.text = ricochetNote;
                RectTransform rt = note.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.sizeDelta = new Vector2(60f, 12f);
                rt.anchoredPosition = ricochetAt + new Vector2(0f, -squareSize * 0.5f - 2f);
            }
        }

        private SlotView NewSlot(string slotName)
        {
            SlotView slot = Instantiate(slotPrefab, transform);
            slot.name = slotName;
            RectTransform rt = slot.Rect;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            return slot;
        }

        private void Place(SlotView slot, Vector2 at)
        {
            slot.SetSize(squareSize);
            slot.Rect.anchoredPosition = at;
        }
    }
}
