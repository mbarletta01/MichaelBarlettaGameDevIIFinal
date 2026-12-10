using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Weapons
{
    /// <summary>Bow light: arrow along the aim; hits first enemy (or pierces), stops at walls or range. ShotMove.</summary>
    [CreateAssetMenu(fileName = "Shot", menuName = "GarlicGame/Weapons/Shot Move")]
    public class ShotMoveSettings : AttackMoveSettings
    {
        [Header("Arrow")]
        [Tooltip("Tiles per second.")]
        [SerializeField, Min(0.5f)] private float arrowSpeed = 18f;
        [Tooltip("How far it flies before dropping, tiles.")]
        [SerializeField, Min(0.5f)] private float arrowRange = 9f;
        [Tooltip("Hit radius (tiles). Bigger = more forgiving.")]
        [SerializeField, Min(0.02f)] private float arrowRadius = 0.2f;
        [Tooltip("Enemies pierced. 0 = stops at the first.")]
        [SerializeField, Min(0)] private int pierce = 0;

        public float ArrowSpeed => arrowSpeed;
        public float ArrowRange => arrowRange;
        public float ArrowRadius => arrowRadius;
        public int Pierce => pierce;

        public override AttackMove CreateMove(AttackContext context) => new ShotMove(this, context);
    }
}
