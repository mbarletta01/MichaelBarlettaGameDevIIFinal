using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Weapons
{
    /// <summary>Placeholder attack visuals (PlayerWeaponView, ArrowView): hit flash, charge ring, heavy preview. Cosmetic.</summary>
    [CreateAssetMenu(fileName = "WeaponView", menuName = "GarlicGame/Weapons/Weapon View Config")]
    public class WeaponViewConfig : ScriptableObject
    {
        [Tooltip("Line material. Empty = default unlit.")]
        [SerializeField] private Material lineMaterial;
        [SerializeField, Min(0.01f)] private float lineWidth = 0.06f;

        [Header("Hit flash (the area each attack covers)")]
        [SerializeField] private Color flashColor = new Color(1f, 0.95f, 0.6f, 0.9f);
        [Tooltip("Seconds the outline stays up, fading out.")]
        [SerializeField, Min(0.02f)] private float flashTime = 0.15f;

        [Header("Charging a heavy")]
        [Tooltip("Ring round you that fills as you charge.")]
        [SerializeField, Min(0.1f)] private float chargeRingRadius = 0.8f;
        [SerializeField] private Color chargingColor = new Color(1f, 1f, 1f, 0.5f);
        [Tooltip("Colour once the charge is full.")]
        [SerializeField] private Color fullColor = new Color(1f, 0.6f, 0.2f, 0.95f);
        [Tooltip("Heavy area preview while charging.")]
        [SerializeField] private Color previewColor = new Color(1f, 1f, 1f, 0.35f);
        [Tooltip("Body flash when the charge becomes full.")]
        [SerializeField] private Color fullChargeFlashColor = new Color(1f, 0.85f, 0.5f, 1f);
        [Tooltip("Full-charge body flash length (real s). 0 = none.")]
        [SerializeField, Min(0f)] private float fullChargeFlashTime = 0.1f;
        [Tooltip("Reduce Flashing option: flash strength 0..1.")]
        [SerializeField, Range(0f, 1f)] private float fullChargeFlashReduced = 0.35f;

        [Header("Arrows")]
        [SerializeField] private Color arrowColor = new Color(0.95f, 0.9f, 0.75f, 1f);
        [SerializeField, Min(0.05f)] private float arrowLength = 0.5f;

        [Header("Beam (the bow heavy's laser)")]
        [SerializeField] private Color beamColor = new Color(0.75f, 0.95f, 1f, 1f);
        [Tooltip("Peak thickness, as a multiple of the beam's real hit width.")]
        [SerializeField, Min(0.05f)] private float beamFlare = 1.5f;
        [Tooltip("Seconds (real time) the beam takes to swell to its peak.")]
        [SerializeField, Min(0f)] private float beamGrowTime = 0.05f;
        [Tooltip("Seconds it stays at its peak.")]
        [SerializeField, Min(0f)] private float beamHoldTime = 0.1f;
        [Tooltip("Shrink time (s). Short = laser snap.")]
        [SerializeField, Min(0.01f)] private float beamShrinkTime = 0.12f;

        [Header("Elements (fire...) on weapon hits")]
        [Tooltip("How far swing flashes, beams and arrows take the element's colour. 0 = never, 1 = fully.")]
        [SerializeField, Range(0f, 1f)] private float elementTintStrength = 0.65f;
        [Tooltip("x particles per element hit burst (the element sets the base count). 0 = no bursts.")]
        [SerializeField, Min(0f)] private float elementBurstAmount = 1f;
        [Tooltip("x particles while Reduce Flashing is on. 0 = none.")]
        [SerializeField, Range(0f, 1f)] private float elementBurstReduced = 0.4f;
        [Tooltip("How fast burst particles slow down (tiles/s²).")]
        [SerializeField, Min(0f)] private float elementBurstDrag = 6f;

        public Material LineMaterial => lineMaterial;
        public float ElementTintStrength => elementTintStrength;
        public float ElementBurstAmount => elementBurstAmount;
        public float ElementBurstReduced => elementBurstReduced;
        public float ElementBurstDrag => elementBurstDrag;

        /// <summary>`baseColor` tinted toward the element's colour (alpha kept). Null element = unchanged.</summary>
        public Color Tinted(Color baseColor, ElementDefinition element)
        {
            if (element == null) return baseColor;
            Color tinted = Color.Lerp(baseColor, element.Color, elementTintStrength);
            tinted.a = baseColor.a;
            return tinted;
        }
        public Color BeamColor => beamColor;
        public float BeamFlare => beamFlare;
        public float BeamGrowTime => beamGrowTime;
        public float BeamHoldTime => beamHoldTime;
        public float BeamShrinkTime => beamShrinkTime;
        public float LineWidth => lineWidth;
        public Color FlashColor => flashColor;
        public float FlashTime => flashTime;
        public float ChargeRingRadius => chargeRingRadius;
        public Color ChargingColor => chargingColor;
        public Color FullColor => fullColor;
        public Color PreviewColor => previewColor;
        public Color FullChargeFlashColor => fullChargeFlashColor;
        public float FullChargeFlashTime => fullChargeFlashTime;
        public float FullChargeFlashReduced => fullChargeFlashReduced;
        public Color ArrowColor => arrowColor;
        public float ArrowLength => arrowLength;
    }
}
