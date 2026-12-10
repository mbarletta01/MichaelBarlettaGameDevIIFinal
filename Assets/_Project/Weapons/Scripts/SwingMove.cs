using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Weapons
{
    /// <summary>
    /// Swing (SwingMoveSettings): eased lunge over windup + active, box hits each target once, then a slide.
    /// All melee light attacks.
    /// </summary>
    public class SwingMove : AttackMove
    {
        private readonly SwingMoveSettings swing;
        private readonly List<Hurtbox> found = new List<Hurtbox>();
        private Vector2 entryVelocity;  // walk velocity share at swing start (Momentum Carry)
        private float lungeSpeedScale;  // curve value -> tiles/sec, worked out once per swing
        private bool shown;

        public SwingMove(SwingMoveSettings settings, AttackContext context) : base(settings, context) => swing = settings;

        protected override void OnBegin()
        {
            entryVelocity = Context.Body.linearVelocity * swing.MomentumCarry;
            // Scale the curve to exactly Lunge Distance.
            lungeSpeedScale = CurveUtility.SpeedScaleForDistance(swing.LungeCurve, swing.LungeDistance, swing.Windup + swing.Active);
            shown = false;
        }

        protected override void OnWindup(float dt)
        {
            if (!LetsPlayerWalk) Context.Body.linearVelocity = LungeVelocity(PhaseTime);
        }

        protected override void OnActive(float dt)
        {
            if (!LetsPlayerWalk) Context.Body.linearVelocity = LungeVelocity(swing.Windup + PhaseTime);

            AttackShape box = Hitbox();
            if (!shown)
            {
                shown = true;
                Context.Show(box);
            }
            HitScan.Box(box.Center, box.Size, box.Angle, found);
            foreach (Hurtbox target in found)
                Hits.TryHit(target, Damage, Hits.KnockbackDirection(Direction, Context.Owner.transform.position, target.transform.position),
                    Knockback, Context.Owner.transform.position);
        }

        /// <summary>Box in front of the body.</summary>
        private AttackShape Hitbox() =>
            AttackShape.Box(Context.BodyCenter + Direction * (swing.Offset + swing.Reach * 0.5f), Direction, swing.Reach, swing.Width);

        /// <summary>Eased lunge plus fading walk momentum (no speed snap mid-run).</summary>
        private Vector2 LungeVelocity(float timeIntoLunge)
        {
            float lungeTime = swing.Windup + swing.Active;
            if (lungeTime <= 0f) return Vector2.zero;
            float t = Mathf.Clamp01(timeIntoLunge / lungeTime);
            return Direction * (swing.LungeCurve.Evaluate(t) * lungeSpeedScale) + entryVelocity * (1f - t);
        }
    }
}
