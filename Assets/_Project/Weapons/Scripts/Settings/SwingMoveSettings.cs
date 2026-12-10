using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Weapons
{
    /// <summary>
    /// Swing: a box in front, live during active, with an eased lunge. Light attack of melee weapons
    /// (SwingMoveSettings = sword, Whip_Light, Hammer_Light). Shared numbers: AttackMoveSettings. Played by SwingMove.
    /// </summary>
    [CreateAssetMenu(fileName = "Swing", menuName = "GarlicGame/Weapons/Swing Move")]
    public class SwingMoveSettings : AttackMoveSettings
    {
        [Header("Hitbox (tiles, relative to the swing direction)")]
        [Tooltip("How far in front of the body the box extends.")]
        [SerializeField, Min(0.05f)] private float reach = 1.2f;
        [Tooltip("Size of the box across the swing direction.")]
        [SerializeField, Min(0.05f)] private float width = 1.3f;
        [Tooltip("Body center to box near edge. Negative overlaps the body.")]
        [SerializeField] private float offset = -0.1f;

        [Header("Movement")]
        [Tooltip("Distance stepped forward during windup + active.")]
        [SerializeField, Min(0f)] private float lungeDistance = 0.35f;
        [Tooltip("Lunge speed shape over windup + active. Distance stays Lunge Distance. Ease in / out avoids jerk.")]
        [SerializeField] private AnimationCurve lungeCurve = new AnimationCurve(
            new Keyframe(0f, 0.3f), new Keyframe(0.35f, 1f), new Keyframe(1f, 0f));
        [Tooltip("Walk momentum carried in (fades over the lunge). 0 = from standstill; 1 = full.")]
        [SerializeField, Range(0f, 1f)] private float momentumCarry = 0.5f;

        public float Reach => reach;
        public float Width => width;
        public float Offset => offset;
        public float LungeDistance => lungeDistance;
        public AnimationCurve LungeCurve => lungeCurve;
        public float MomentumCarry => momentumCarry;

        public override AttackMove CreateMove(AttackContext context) => new SwingMove(this, context);
    }
}
