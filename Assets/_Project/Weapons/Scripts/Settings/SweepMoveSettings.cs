using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Weapons
{
    /// <summary>Whip heavy: charged full-circle whirl from the aim; bigger with charge. SweepMove.</summary>
    [CreateAssetMenu(fileName = "Sweep", menuName = "GarlicGame/Weapons/Sweep Move (charged)")]
    public class SweepMoveSettings : ChargedMoveSettings
    {
        [Header("Sweep")]
        [Tooltip("Min-charge reach (tiles from center).")]
        [SerializeField, Min(0.1f)] private float radiusMin = 2f;
        [Tooltip("Reach of the whirl at full charge, tiles.")]
        [SerializeField, Min(0.1f)] private float radiusMax = 3f;
        [Tooltip("How far round it goes, degrees (360 = a full circle).")]
        [SerializeField, Range(30f, 720f)] private float sweepDegrees = 360f;
        [Tooltip("Direction it goes round. On = counter-clockwise.")]
        [SerializeField] private bool counterClockwise = true;

        public float RadiusFor(float power) => Mathf.Lerp(radiusMin, radiusMax, power);
        public float SweepDegrees => sweepDegrees;
        public bool CounterClockwise => counterClockwise;

        public override AttackMove CreateMove(AttackContext context) => new SweepMove(this, context);
    }
}
