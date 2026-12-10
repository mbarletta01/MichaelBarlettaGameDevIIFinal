using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GarlicGame.UI
{
    /// <summary>
    /// The interact prompt, over the thing on offer: [button badge] + verb ("Talk"). The HUD's player.
    /// Hidden while a menu is open. Lift / gap: HudConfig; badge look: SlotStyle. Watches only.
    /// </summary>
    public class PromptView : MonoBehaviour
    {
        [Tooltip("The verb text. The badge is built beside it at runtime.")]
        [SerializeField] private TMP_Text text;
        [Tooltip("Whose prompt (its player) and the HUD config.")]
        [SerializeField] private HudView hud;
        [SerializeField] private SlotStyle slotStyle;

        private PlayerInteractor interactor;
        private CombatTarget player;
        private RectTransform badge;
        private Image badgeImage;
        private TMP_Text badgeLabel;
        private string shownVerb, shownBadge;

        private void OnValidate() => ConfigAutoAssign.Fill(ref slotStyle, this);

        private void Awake()
        {
            ConfigAutoAssign.Fill(ref slotStyle, this);
            BuildBadge();
            RectTransform rt = text.rectTransform;
            rt.pivot = Vector2.zero;
            text.alignment = TextAlignmentOptions.BottomLeft;
            text.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private void LateUpdate()
        {
            CombatTarget wanted = hud != null ? hud.Player : CombatTarget.Lead;
            if (wanted != player)
            {
                player = wanted;
                interactor = player != null ? player.GetComponent<PlayerInteractor>() : null;
            }

            string verb = interactor != null && (UIRoot.Current == null || !UIRoot.Current.AnyOpen) ? interactor.PromptVerb : null;
            Vector2 at = default;
            bool show = verb != null && TryPlace(out at);
            text.enabled = show;
            badge.gameObject.SetActive(show);
            if (!show) return;

            Badge b = ButtonBadge.For(interactor.InteractAction);
            if (verb != shownVerb || b.Text != shownBadge)
            {
                shownVerb = verb;
                shownBadge = b.Text;
                text.text = verb;
                badgeLabel.text = b.Text;
            }
            Layout(at);
        }

        /// <summary>Screen point above the thing, in the parent's space. False when off screen.</summary>
        private bool TryPlace(out Vector2 local)
        {
            local = default;
            Camera cam = Camera.main;
            var parent = (RectTransform)text.rectTransform.parent;
            if (cam == null || parent == null) return false;
            Vector3 screen = cam.WorldToScreenPoint(interactor.PromptAnchor);
            if (screen.z < 0f || !cam.pixelRect.Contains(screen)) return false;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, null, out local);
        }

        /// <summary>[badge] verb, centred over `at`, lifted by Prompt Lift.</summary>
        private void Layout(Vector2 at)
        {
            HudConfig config = hud != null ? hud.Config : null;
            float lift = config != null ? config.PromptLift : 4f;
            float gap = config != null ? config.PromptGap : 2f;

            badgeLabel.fontSize = slotStyle.BadgeSize;
            badgeLabel.color = slotStyle.BadgeTextColor;
            badgeImage.color = slotStyle.BadgeBackColor;
            float badgeWidth = Mathf.Max(slotStyle.BadgeHeight,
                Mathf.Ceil(badgeLabel.GetPreferredValues(badgeLabel.text).x + slotStyle.BadgePadding * 2f));
            float verbWidth = Mathf.Ceil(text.GetPreferredValues(text.text).x);
            float lineHeight = Mathf.Max(slotStyle.BadgeHeight, Mathf.Ceil(text.GetPreferredValues(text.text).y));
            float total = badgeWidth + gap + verbWidth;

            RectTransform rt = text.rectTransform;
            var parent = (RectTransform)rt.parent;
            rt.anchorMin = rt.anchorMax = parent.pivot; // anchoredPosition = the local point
            rt.sizeDelta = new Vector2(verbWidth, lineHeight);
            rt.anchoredPosition = new Vector2(Mathf.Round(at.x - total * 0.5f + badgeWidth + gap), Mathf.Round(at.y + lift));

            badge.sizeDelta = new Vector2(badgeWidth, slotStyle.BadgeHeight);
            badge.anchoredPosition = new Vector2(-gap - badgeWidth, Mathf.Round((lineHeight - slotStyle.BadgeHeight) * 0.5f));
        }

        private void BuildBadge()
        {
            badge = HudMeter.NewImage("Badge", text.transform, out badgeImage);
            badge.anchorMin = badge.anchorMax = badge.pivot = Vector2.zero;
            var go = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(badge, false);
            badgeLabel = go.GetComponent<TextMeshProUGUI>();
            badgeLabel.font = text.font;
            badgeLabel.alignment = TextAlignmentOptions.Center;
            badgeLabel.textWrappingMode = TextWrappingModes.NoWrap;
            badgeLabel.raycastTarget = false;
            var r = (RectTransform)go.transform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
        }
    }
}
