using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// The HUD (HudView, BossBarView, PromptView): top-right bars + ricochet square + coins, bottom-right diamond +
    /// consumable, top-centre boss bar, prompt over the thing. Game pixels at 640x360. Square look: SlotStyle.
    /// </summary>
    [CreateAssetMenu(fileName = "HudConfig", menuName = "GarlicGame/HUD Config")]
    public class HudConfig : ScriptableObject
    {
        [Tooltip("Show the HUD. Off = none (F2 text still works).")]
        [SerializeField] private bool showHud = true;
        [Tooltip("Gap from the screen corners (px).")]
        [SerializeField] private Vector2 margin = new Vector2(8f, 8f);

        [Header("Top right: bars")]
        [SerializeField, Min(4f)] private float barWidth = 72f;
        [SerializeField, Min(1f)] private float healthBarHeight = 6f;
        [SerializeField, Min(1f)] private float energyBarHeight = 4f;
        [Tooltip("Gap between rows (px).")]
        [SerializeField, Min(0f)] private float rowGap = 3f;
        [Tooltip("Frame round each bar (px). 0 = none.")]
        [SerializeField, Min(0f)] private float border = 1f;
        [SerializeField] private Color borderColor = new Color(0f, 0f, 0f, 0.85f);
        [SerializeField] private Color backColor = new Color(0.12f, 0.1f, 0.12f, 0.85f);
        [SerializeField] private Color healthColor = new Color(0.85f, 0.25f, 0.3f, 1f);
        [Tooltip("Low-health threshold (share) for Low Health Color.")]
        [SerializeField, Range(0f, 1f)] private float lowHealthFraction = 0.3f;
        [SerializeField] private Color lowHealthColor = new Color(1f, 0.55f, 0.2f, 1f);
        [SerializeField] private Color energyColor = new Color(0.35f, 0.75f, 1f, 1f);

        [Header("Energy cost notches")]
        [Tooltip("Ricochet launch cost mark.")]
        [SerializeField] private Color ricochetNotchColor = new Color(1f, 1f, 1f, 0.95f);
        [Tooltip("Ricochet notch width (px).")]
        [SerializeField, Min(0.5f)] private float ricochetNotchWidth = 1f;
        [Tooltip("How far it sticks out above and below the bar (px).")]
        [SerializeField, Min(0f)] private float ricochetNotchOverhang = 2f;
        [Tooltip("Equipped abilities' cost marks.")]
        [SerializeField] private Color abilityNotchColor = new Color(1f, 1f, 1f, 0.45f);
        [Tooltip("Ability notch width (px).")]
        [SerializeField, Min(0.5f)] private float abilityNotchWidth = 1f;

        [Header("Top right: ricochet square (left of the bars)")]
        [Tooltip("Square size (px).")]
        [SerializeField, Min(4f)] private float ricochetSize = 18f;
        [Tooltip("Gap to the bars (px).")]
        [SerializeField, Min(0f)] private float ricochetGap = 4f;
        [Tooltip("Ricochet has no ability asset: its icon lives here. Empty = colour + tag.")]
        [SerializeField] private Sprite ricochetIcon;
        [SerializeField] private Color ricochetColor = new Color(0.95f, 0.85f, 0.45f);
        [SerializeField] private string ricochetTag = "RI";

        [Header("Top right: coins (under the energy bar)")]
        [SerializeField] private bool showCoins = true;
        [Tooltip("Coin square size (px).")]
        [SerializeField, Min(1f)] private float coinSize = 6f;
        [SerializeField] private Color coinColor = new Color(1f, 0.8f, 0.25f);
        [Tooltip("Gap between the square and the number (px).")]
        [SerializeField, Min(0f)] private float coinGap = 2f;
        [Tooltip("Number text size (px).")]
        [SerializeField, Min(3f)] private float coinTextSize = 8f;
        [Tooltip("Extra shift of the coin row (px).")]
        [SerializeField] private Vector2 coinOffset = Vector2.zero;
        [Tooltip("Gap under the coins to the buffs line (px).")]
        [SerializeField, Min(0f)] private float buffsGap = 2f;

        [Header("Bottom right: the diamond (face buttons)")]
        [Tooltip("Diamond centre, from the bottom-right corner (px).")]
        [SerializeField] private Vector2 diamondCenter = new Vector2(-44f, 44f);
        [Tooltip("Square size (px).")]
        [SerializeField, Min(4f)] private float diamondSize = 20f;
        [Tooltip("Centre to each square's centre (px). Below the size = they overlap.")]
        [SerializeField, Min(0f)] private float diamondSpacing = 21f;
        [Tooltip("Show squares with nothing in them (dashed).")]
        [SerializeField] private bool showEmptySlots = true;
        [Tooltip("Bottom square (dodge). Empty = colour + tag.")]
        [SerializeField] private Sprite dodgeIcon;
        [SerializeField] private Color dodgeColor = new Color(0.6f, 0.85f, 0.6f);
        [SerializeField] private string dodgeTag = "DG";
        [Tooltip("Top square while an interact prompt shares its button.")]
        [SerializeField] private Sprite interactIcon;
        [SerializeField] private Color interactColor = new Color(1f, 1f, 0.75f);
        [SerializeField] private string interactTag = "!";

        [Header("Bottom right: consumable square")]
        [Tooltip("Square size (px).")]
        [SerializeField, Min(4f)] private float consumableSize = 14f;
        [Tooltip("Centre, from the diamond centre (px).")]
        [SerializeField] private Vector2 consumableOffset = new Vector2(-52f, -14f);

        [Header("Top centre: boss bar")]
        [SerializeField, Min(4f)] private float bossBarWidth = 200f;
        [SerializeField, Min(1f)] private float bossBarHeight = 6f;
        [Tooltip("Gap from the top of the screen (px).")]
        [SerializeField, Min(0f)] private float bossBarTop = 8f;
        [SerializeField] private Color bossColor = new Color(0.85f, 0.15f, 0.2f);
        [Tooltip("Bar colour while hits clang.")]
        [SerializeField] private Color bossImmuneColor = new Color(0.5f, 0.8f, 1f, 0.9f);
        [Tooltip("Text under the bar.")]
        [SerializeField] private string bossTitle = "BOSS";
        [Tooltip("Added while immune.")]
        [SerializeField] private string bossImmuneHint = "IMMUNE: kill the adds";
        [Tooltip("Text size under the bar (px).")]
        [SerializeField, Min(3f)] private float bossTextSize = 8f;
        [Tooltip("Gap under the boss block before the race timer (px).")]
        [SerializeField, Min(0f)] private float bossBlockGap = 3f;

        [Header("Interact prompt (over the thing)")]
        [Tooltip("Gap above the thing's top (px).")]
        [SerializeField] private float promptLift = 4f;
        [Tooltip("Gap between the badge and the verb (px).")]
        [SerializeField, Min(0f)] private float promptGap = 2f;

        public bool ShowHud => showHud;
        public Vector2 Margin => margin;
        public float BarWidth => barWidth;
        public float HealthBarHeight => healthBarHeight;
        public float EnergyBarHeight => energyBarHeight;
        public float RowGap => rowGap;
        public float Border => border;
        public Color BorderColor => borderColor;
        public Color BackColor => backColor;
        public Color HealthColor => healthColor;
        public float LowHealthFraction => lowHealthFraction;
        public Color LowHealthColor => lowHealthColor;
        public Color EnergyColor => energyColor;
        public Color RicochetNotchColor => ricochetNotchColor;
        public float RicochetNotchWidth => ricochetNotchWidth;
        public float RicochetNotchOverhang => ricochetNotchOverhang;
        public Color AbilityNotchColor => abilityNotchColor;
        public float AbilityNotchWidth => abilityNotchWidth;
        public float RicochetSize => ricochetSize;
        public float RicochetGap => ricochetGap;
        public Sprite RicochetIcon => ricochetIcon;
        public Color RicochetColor => ricochetColor;
        public string RicochetTag => SlotTag.For(ricochetTag, "Ricochet");
        public bool ShowCoins => showCoins;
        public float CoinSize => coinSize;
        public Color CoinColor => coinColor;
        public float CoinGap => coinGap;
        public float CoinTextSize => coinTextSize;
        public Vector2 CoinOffset => coinOffset;
        public float BuffsGap => buffsGap;
        public Vector2 DiamondCenter => diamondCenter;
        public float DiamondSize => diamondSize;
        public float DiamondSpacing => diamondSpacing;
        public bool ShowEmptySlots => showEmptySlots;
        public Sprite DodgeIcon => dodgeIcon;
        public Color DodgeColor => dodgeColor;
        public string DodgeTag => SlotTag.For(dodgeTag, "Dodge");
        public Sprite InteractIcon => interactIcon;
        public Color InteractColor => interactColor;
        public string InteractTag => SlotTag.For(interactTag, "Interact");
        public float ConsumableSize => consumableSize;
        public Vector2 ConsumableOffset => consumableOffset;
        public float BossBarWidth => bossBarWidth;
        public float BossBarHeight => bossBarHeight;
        public float BossBarTop => bossBarTop;
        public Color BossColor => bossColor;
        public Color BossImmuneColor => bossImmuneColor;
        public string BossTitle => bossTitle;
        public string BossImmuneHint => bossImmuneHint;
        public float BossTextSize => bossTextSize;
        public float BossBlockGap => bossBlockGap;
        public float PromptLift => promptLift;
        public float PromptGap => promptGap;
    }
}
