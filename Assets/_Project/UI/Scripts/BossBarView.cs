using GarlicGame.Combat;
using GarlicGame.Data;
using TMPro;
using UnityEngine;

namespace GarlicGame.UI
{
    /// <summary>
    /// HUD, top centre: the boss's health bar while one is alive (BossBars). Immune colour + hint while hits clang.
    /// The race timer sits under it (OccupiedHeight). Sizes: HudConfig. Watches only.
    /// </summary>
    public class BossBarView : MonoBehaviour
    {
        [SerializeField] private HudConfig config;
        [Tooltip("Text prefab (UI_Label), for the title / hint line.")]
        [SerializeField] private TMP_Text labelPrefab;

        private static readonly Vector2 TopCentre = new Vector2(0.5f, 1f);

        private HudMeter bar;
        private TMP_Text label;
        private IBossBar shown;
        private bool shownImmune;

        /// <summary>Px from the top of the screen the boss block uses, gap included. 0 = hidden.</summary>
        public float OccupiedHeight { get; private set; }

        private void OnValidate() => ConfigAutoAssign.Fill(ref config, this);

        private void Awake()
        {
            ConfigAutoAssign.Fill(ref config, this);
            bar = new HudMeter("BossBar", transform, TopCentre);
            if (labelPrefab != null)
            {
                label = Instantiate(labelPrefab, transform);
                label.name = "BossLabel";
                RectTransform rt = label.rectTransform;
                rt.anchorMin = rt.anchorMax = rt.pivot = TopCentre;
                label.alignment = TextAlignmentOptions.Top;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.raycastTarget = false;
            }
            bar.SetShown(false);
            if (label != null) label.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            IBossBar boss = config != null && config.ShowHud ? BossBars.Current : null;
            Health health = boss?.BarHealth;
            if (boss != shown) Announce(boss);
            bool show = boss != null && health != null;
            bar.SetShown(show);
            if (label != null && label.gameObject.activeSelf != show) label.gameObject.SetActive(show);
            if (!show)
            {
                OccupiedHeight = 0f;
                return;
            }

            bool immune = boss.BarImmune;
            float fraction = health.Max > 0f ? health.Current / health.Max : 0f;
            float top = config.BossBarTop;
            bar.Place(new Vector2(0f, -top), new Vector2(config.BossBarWidth, config.BossBarHeight), fraction,
                immune ? config.BossImmuneColor : config.BossColor, config);
            float under = top + config.BossBarHeight + config.Border * 2f + 1f;

            if (label != null)
            {
                if (immune != shownImmune || string.IsNullOrEmpty(label.text))
                {
                    if (immune != shownImmune)
                        GameLog.Write(LogCategory.State, immune ? "Boss bar: immune" : "Boss bar: hittable again", this);
                    shownImmune = immune;
                    label.text = immune ? $"{config.BossTitle}   {config.BossImmuneHint}" : config.BossTitle;
                }
                label.fontSize = config.BossTextSize;
                label.rectTransform.anchoredPosition = new Vector2(0f, -under);
                label.rectTransform.sizeDelta = new Vector2(config.BossBarWidth * 2f, config.BossTextSize + 2f);
                under += config.BossTextSize + 2f;
            }
            OccupiedHeight = under + config.BossBlockGap;
        }

        private void Announce(IBossBar boss)
        {
            shown = boss;
            shownImmune = false;
            if (label != null) label.text = "";
            GameLog.Write(LogCategory.State, boss != null ? "Boss bar: shown" : "Boss bar: hidden", this);
        }
    }
}
