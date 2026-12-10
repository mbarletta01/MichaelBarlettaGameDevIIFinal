using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GarlicGame.UI
{
    // SlotView, MARK: small corner badge for the element on a weapon. Icon if it has one, else its letter on its
    // colour: never colour alone. Built on first use, so the UI_Slot prefab needs no new parts.
    public partial class SlotView
    {
        private Image markBack, markIcon;
        private TMP_Text markLabel;
        private Sprite markShownIcon;
        private Color markShownColor;
        private string markShownLetter;
        private bool markShown;

        /// <summary>Element mark: icon, else `letter` on `color`. Null icon and empty letter hides it.</summary>
        public void SetMark(Sprite markSprite, Color color, string letter)
        {
            bool show = markSprite != null || !string.IsNullOrEmpty(letter);
            if (show == markShown && markSprite == markShownIcon && color == markShownColor && letter == markShownLetter) return;
            markShown = show;
            markShownIcon = markSprite;
            markShownColor = color;
            markShownLetter = letter;
            if (!show && markBack == null) return;

            BuildMark();
            markBack.gameObject.SetActive(show);
            if (!show) return;
            markBack.color = color;
            markIcon.enabled = markSprite != null;
            markIcon.sprite = markSprite;
            markLabel.enabled = markSprite == null;
            markLabel.text = letter ?? "";
            LayoutMark();
        }

        public void HideMark() => SetMark(null, Color.clear, null);

        private void BuildMark()
        {
            if (markBack != null) return;
            var back = new GameObject("ElementMark", typeof(RectTransform), typeof(Image));
            back.transform.SetParent(transform, false);
            markBack = back.GetComponent<Image>();
            markBack.raycastTarget = false;

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(back.transform, false);
            markIcon = iconGo.GetComponent<Image>();
            markIcon.raycastTarget = false;
            markIcon.preserveAspect = true;
            Stretch(markIcon.rectTransform);

            var labelGo = new GameObject("Letter", typeof(RectTransform));
            labelGo.transform.SetParent(back.transform, false);
            markLabel = labelGo.AddComponent<TextMeshProUGUI>();
            markLabel.raycastTarget = false;
            markLabel.alignment = TextAlignmentOptions.Center;
            markLabel.textWrappingMode = TextWrappingModes.NoWrap;
            if (countLabel != null) // same font as the count
            {
                markLabel.font = countLabel.font;
                markLabel.fontSharedMaterial = countLabel.fontSharedMaterial;
            }
            Stretch(markLabel.rectTransform);
        }

        private void LayoutMark()
        {
            if (markBack == null || style == null) return;
            RectTransform r = markBack.rectTransform;
            r.anchorMin = r.anchorMax = style.MarkAnchor;
            r.pivot = style.MarkAnchor;
            r.sizeDelta = Vector2.one * style.MarkSize;
            r.anchoredPosition = style.MarkOffset;
            markLabel.fontSize = Mathf.Max(3f, style.MarkSize - 2f);
            markLabel.color = style.MarkTextColor;
            markBack.transform.SetAsLastSibling(); // over the icon and wipe
        }

        private static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
        }
    }
}
