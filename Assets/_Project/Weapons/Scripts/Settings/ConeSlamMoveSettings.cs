using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Weapons
{
    /// <summary>Hammer heavy: ground slam; shockwave travels out a cone, hitting as it arrives. ConeSlamMove.</summary>
    [CreateAssetMenu(fileName = "ConeSlam", menuName = "GarlicGame/Weapons/Cone Slam Move (charged)")]
    public class ConeSlamMoveSettings : ChargedMoveSettings
    {
        [Header("Slam")]
        [Tooltip("Width of the cone, degrees.")]
        [SerializeField, Range(10f, 180f)] private float coneAngle = 70f;
        [Tooltip("How far the wave reaches at minimum charge, tiles.")]
        [SerializeField, Min(0.1f)] private float rangeMin = 2.5f;
        [Tooltip("How far the wave reaches at full charge, tiles.")]
        [SerializeField, Min(0.1f)] private float rangeMax = 4.5f;
        [Tooltip("Wave travel time (s), easing out. 0 = instant.")]
        [SerializeField, Min(0f)] private float waveDuration = 0.18f;
        // Guard break: Breaks Guard + Guard Break Min Charge, under Guard (ChargedMoveSettings).

        public float ConeAngle => coneAngle;
        public float RangeFor(float power) => Mathf.Lerp(rangeMin, rangeMax, power);
        public float WaveDuration => waveDuration;

        public override AttackMove CreateMove(AttackContext context) => new ConeSlamMove(this, context);
    }
}
