using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Weapons
{
    /// <summary>Sword heavy: charged lunge through enemies, blade box hits along the way. LungeMove.</summary>
    [CreateAssetMenu(fileName = "Lunge", menuName = "GarlicGame/Weapons/Lunge Move (charged)")]
    public class LungeMoveSettings : ChargedMoveSettings
    {
        [Header("Lunge")]
        [Tooltip("Dash distance at minimum charge, tiles.")]
        [SerializeField, Min(0f)] private float distanceMin = 2f;
        [Tooltip("Full-charge dash distance (tiles), over Active time.")]
        [SerializeField, Min(0f)] private float distanceMax = 4.5f;
        [Tooltip("Blade box reach ahead of the body (tiles).")]
        [SerializeField, Min(0.05f)] private float reach = 1.2f;
        [Tooltip("The blade's box: how wide, tiles.")]
        [SerializeField, Min(0.05f)] private float width = 1.4f;

        public float DistanceFor(float power) => Mathf.Lerp(distanceMin, distanceMax, power);
        public float Reach => reach;
        public float Width => width;

        public override AttackMove CreateMove(AttackContext context) => new LungeMove(this, context);
    }
}
