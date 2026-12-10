using System.Collections.Generic;
using GarlicGame.Data;
using GarlicGame.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GarlicGame.UI
{
    // HudView, TOP RIGHT: health bar, energy bar with cost notches, the ricochet square left of them, coins below.
    // Right-aligned to the margin. The buffs line (BuffHudView) sits under TopRightBottom.
    public partial class HudView
    {
        private static readonly Vector2 TopRight = Vector2.one;

        private HudMeter health, energy;
        private Image ricochetNotch;
        private readonly List<Image> abilityNotches = new List<Image>();
        private SlotView ricochetSlot;
        private RectTransform coinSquare;
        private Image coinSquareImage;
        private TMP_Text coinLabel;
        private int shownCoins = int.MinValue;
        private string ricochetState = "-";

        /// <summary>Bottom of the top-right block, px down from the top of the screen.</summary>
        public float TopRightBottom { get; private set; }

        private void BuildTopRight()
        {
            health = new HudMeter("Health", topRightGroup, TopRight);
            energy = new HudMeter("Energy", topRightGroup, TopRight);
            ricochetNotch = NewNotch("RicochetNotch");
            ricochetSlot = NewSlot("RicochetSlot", topRightGroup, TopRight);
            coinSquare = HudMeter.NewImage("CoinSquare", topRightGroup, out coinSquareImage);
            coinSquare.anchorMin = coinSquare.anchorMax = coinSquare.pivot = TopRight;
            if (labelPrefab != null)
            {
                coinLabel = Instantiate(labelPrefab, topRightGroup);
                coinLabel.name = "Coins";
                RectTransform rt = coinLabel.rectTransform;
                rt.anchorMin = rt.anchorMax = rt.pivot = TopRight;
                coinLabel.alignment = TextAlignmentOptions.MidlineRight;
                coinLabel.textWrappingMode = TextWrappingModes.NoWrap;
                coinLabel.raycastTarget = false;
            }
        }

        private void UpdateTopRight()
        {
            float right = -config.Margin.x;
            float y = -config.Margin.y;

            health.SetShown(playerHealth != null);
            if (playerHealth != null)
            {
                float fraction = playerHealth.Max > 0f ? Mathf.Clamp01(playerHealth.Current / playerHealth.Max) : 0f;
                Color fill = fraction <= config.LowHealthFraction ? config.LowHealthColor : config.HealthColor;
                health.Place(new Vector2(right, y), new Vector2(config.BarWidth, config.HealthBarHeight), fraction, fill, config);
                y -= config.HealthBarHeight + config.RowGap;
            }

            energy.SetShown(playerEnergy != null);
            if (playerEnergy != null)
            {
                energy.Place(new Vector2(right, y), new Vector2(config.BarWidth, config.EnergyBarHeight), playerEnergy.Fraction,
                    config.EnergyColor, config);
                UpdateNotches();
                y -= config.EnergyBarHeight + config.RowGap;
            }

            UpdateRicochetSlot(right);
            y = UpdateCoins(right, y);
            TopRightBottom = -y;
        }

        // ---------- Notches: where each launch cost sits on the energy bar ----------

        private void UpdateNotches()
        {
            float max = playerEnergy.Max;
            PlayerRicochetSkill ricochet = squares.Ricochet;
            PlayerLoadout loadout = squares.Loadout;
            bool ricochetCounts = ricochet != null && ricochet.isActiveAndEnabled && ricochet.IsUnlocked;
            PlaceNotch(ricochetNotch, ricochetCounts ? ricochet.LaunchCost : 0f, max,
                config.RicochetNotchWidth, config.EnergyBarHeight + config.RicochetNotchOverhang * 2f, config.RicochetNotchColor);

            int shown = 0;
            if (loadout != null)
                foreach (AbilityDefinition ability in loadout.Slots)
                {
                    PlayerWindUpSkill skill = ability != null ? loadout.SkillFor(ability) : null;
                    if (skill == null || !skill.isActiveAndEnabled || !skill.IsUnlocked) continue;
                    while (abilityNotches.Count <= shown) abilityNotches.Add(NewNotch("AbilityNotch"));
                    PlaceNotch(abilityNotches[shown++], skill.LaunchCost, max, config.AbilityNotchWidth, config.EnergyBarHeight,
                        config.AbilityNotchColor);
                }
            for (int i = shown; i < abilityNotches.Count; i++) SetActive(abilityNotches[i], false);
            ricochetNotch.rectTransform.SetAsLastSibling(); // the clear one on top
        }

        private Image NewNotch(string notchName)
        {
            RectTransform rt = HudMeter.NewImage(notchName, energy.Inside, out Image image);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            return image;
        }

        /// <summary>Notch at cost / max along the bar. No cost or off the bar = hidden.</summary>
        private void PlaceNotch(Image notch, float cost, float max, float width, float height, Color color)
        {
            bool show = cost > 0f && max > 0f && cost <= max;
            SetActive(notch, show);
            if (!show) return;
            RectTransform rt = notch.rectTransform;
            rt.anchoredPosition = new Vector2(Mathf.Round(cost / max * config.BarWidth), 0f);
            rt.sizeDelta = new Vector2(width, height);
            notch.color = color;
        }

        // ---------- Ricochet square: dim (no energy), wipe (cooldown), bright (ready), highlight (running) ----------

        private void UpdateRicochetSlot(float right)
        {
            ricochetSlot.SetSize(config.RicochetSize);
            ricochetSlot.Rect.anchoredPosition = new Vector2(
                right - config.BarWidth - config.Border * 2f - config.RicochetGap - config.RicochetSize * 0.5f,
                -config.Margin.y - config.RicochetSize * 0.5f);

            ricochetState = squares.FillRicochet(ricochetSlot);
        }

        /// <summary>Ready cue: one short pulse on the square.</summary>
        private void OnRicochetReadyChanged(bool ready)
        {
            if (ready && readyCue != null && ricochetSlot != null && ricochetSlot.isActiveAndEnabled)
                ricochetSlot.Pulse(readyCue.PulseScale, readyCue.PulseSeconds);
        }

        // ---------- Coins: "123 ■", right-aligned under the bars ----------

        /// <summary>Lays out the coin row from `y`; returns the y under it.</summary>
        private float UpdateCoins(float right, float y)
        {
            bool show = config.ShowCoins && wallet != null && coinLabel != null;
            SetActive(coinSquare, show);
            SetActive(coinLabel, show);
            if (!show) return y;

            float line = Mathf.Max(config.CoinSize, config.CoinTextSize + 2f);
            Vector2 at = new Vector2(right, y) + config.CoinOffset;
            coinSquare.anchoredPosition = at + new Vector2(0f, -Mathf.Round((line - config.CoinSize) * 0.5f));
            coinSquare.sizeDelta = Vector2.one * config.CoinSize;
            coinSquareImage.color = config.CoinColor;

            RectTransform label = coinLabel.rectTransform;
            label.anchoredPosition = at + new Vector2(-config.CoinSize - config.CoinGap, 0f);
            label.sizeDelta = new Vector2(config.BarWidth, line);
            coinLabel.fontSize = config.CoinTextSize;

            int coins = wallet.Coins;
            if (coins != shownCoins)
            {
                shownCoins = coins;
                coinLabel.text = coins.ToString();
            }
            return at.y - line;
        }
    }
}
