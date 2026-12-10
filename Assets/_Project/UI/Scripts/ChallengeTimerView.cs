using GarlicGame.World;
using TMPro;
using UnityEngine;

namespace GarlicGame.UI
{
    /// <summary>
    /// HUD, top centre: the running race's countdown and best time (TimedChallenge). Moves down under the boss bar
    /// while one shows, so they never overlap. Watches only.
    /// </summary>
    public class ChallengeTimerView : MonoBehaviour
    {
        [Tooltip("The timer text. Hidden when no race runs.")]
        [SerializeField] private TMP_Text label;
        [Tooltip("Turns this colour under Warn Below.")]
        [SerializeField] private Color warnColor = new Color(1f, 0.35f, 0.25f);
        [Tooltip("Seconds left when the timer turns red.")]
        [SerializeField, Min(0f)] private float warnBelow = 5f;
        [Tooltip("Boss bar on the same HUD: the timer goes under it. Empty = stays put.")]
        [SerializeField] private BossBarView bossBar;

        private Color normalColor;
        private float baseY; // label's own height from the top, without a boss bar
        // What the label shows now; rebuilt only when one of these changes (tenths of a second).
        private TimedChallenge shownRace;
        private int shownTenths = -1, shownBestTenths = -1;

        private void Awake()
        {
            if (label == null) return;
            normalColor = label.color;
            baseY = label.rectTransform.anchoredPosition.y;
        }

        private void LateUpdate()
        {
            if (label == null) return;
            TimedChallenge race = TimedChallenge.Running;
            if (label.gameObject.activeSelf != (race != null)) label.gameObject.SetActive(race != null);
            if (race == null) { shownRace = null; return; }

            float under = bossBar != null ? bossBar.OccupiedHeight : 0f;
            label.rectTransform.anchoredPosition = new Vector2(label.rectTransform.anchoredPosition.x, baseY - under);

            int tenths = (int)(Mathf.Max(0f, race.TimeLeft) * 10f);
            int bestTenths = (int)(race.BestTime * 10f);
            if (race == shownRace && tenths == shownTenths && bestTenths == shownBestTenths) return; // same text: no new string
            shownRace = race;
            shownTenths = tenths;
            shownBestTenths = bestTenths;

            string best = race.BestTime > 0f ? $"   best {ChallengeRules.Format(race.BestTime)}" : "";
            label.text = $"{race.DisplayName}  {ChallengeRules.Format(race.TimeLeft)}{best}";
            label.color = race.TimeLeft <= warnBelow ? warnColor : normalColor;
        }
    }
}
