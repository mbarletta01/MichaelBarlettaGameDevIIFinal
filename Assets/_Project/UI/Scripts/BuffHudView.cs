using System.Text;
using GarlicGame.Combat;
using TMPro;
using UnityEngine;

namespace GarlicGame.UI
{
    /// <summary>
    /// HUD line under the top-right bars and coins, right-aligned: the HUD player's running buffs, whole seconds
    /// left ("Damage brew 23s"). Empty when none. Text only rebuilt when it changes. Watches only.
    /// </summary>
    public class BuffHudView : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        [Tooltip("The HUD whose top-right block this sits under (and whose player it shows). Gap: HudConfig Buffs Gap.")]
        [SerializeField] private HudView hud;

        private BuffReceiver buffs;
        private CombatTarget player;
        private readonly StringBuilder sb = new StringBuilder();
        private int lastSignature = int.MinValue;

        private void LateUpdate()
        {
            if (label == null) return;
            PlaceUnderTopRight();
            CombatTarget wanted = hud != null ? hud.Player : CombatTarget.Lead;
            if (player != wanted)
            {
                player = wanted;
                buffs = player != null ? player.GetComponent<BuffReceiver>() : null;
                lastSignature = int.MinValue;
            }

            // Cheap change check: buff count and whole seconds left.
            int signature = 17;
            if (buffs != null)
                foreach (BuffSet.Active a in buffs.Active)
                    signature = signature * 31 + a.Buff.GetHashCode() * 7 + Mathf.CeilToInt(a.TimeLeft);
            if (signature == lastSignature) return;
            lastSignature = signature;

            sb.Clear();
            if (buffs != null)
                foreach (BuffSet.Active a in buffs.Active)
                {
                    if (sb.Length > 0) sb.Append("   ");
                    sb.Append(a.Buff.DisplayName).Append(' ').Append(Mathf.CeilToInt(a.TimeLeft)).Append('s');
                }
            label.text = sb.ToString();
        }

        private void PlaceUnderTopRight()
        {
            if (hud == null || hud.Config == null) return;
            RectTransform rt = label.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.one;
            rt.anchoredPosition = new Vector2(-hud.Config.Margin.x, -hud.TopRightBottom - hud.Config.BuffsGap);
            label.alignment = TextAlignmentOptions.TopRight;
        }
    }
}
