using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Weapons
{
    /// <summary>Whip heavy (SweepMoveSettings): whip circles from the aim over active, hitting enemies as it passes. You stand still.</summary>
    public class SweepMove : AttackMove
    {
        private readonly SweepMoveSettings sweep;
        private readonly List<Hurtbox> found = new List<Hurtbox>();
        private Vector2 origin;
        private float radius;

        public SweepMove(SweepMoveSettings settings, AttackContext context) : base(settings, context) => sweep = settings;

        protected override void OnActiveStart()
        {
            origin = Context.BodyCenter;
            radius = sweep.RadiusFor(Power);
            Context.Show(AttackShape.Circle(origin, Direction, radius, sweep.SweepDegrees));
        }

        protected override void OnActive(float dt)
        {
            Context.Body.linearVelocity = Vector2.zero;
            float swept = sweep.SweepDegrees * Mathf.Clamp01(PhaseTime / Mathf.Max(0.01f, sweep.Active));
            HitScan.Circle(origin, radius, found);
            foreach (Hurtbox target in found)
            {
                Vector2 toTarget = (Vector2)target.transform.position - origin;
                if (AngleRoundFromAim(toTarget) > swept) continue; // the whip hasn't got there yet
                Hits.TryHit(target, Damage, toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : Direction, Knockback, origin);
            }
        }

        /// <summary>Sweep angle (0..360) from the aim to this direction.</summary>
        private float AngleRoundFromAim(Vector2 toTarget)
        {
            if (toTarget.sqrMagnitude < 0.0001f) return 0f;
            float signed = Vector2.SignedAngle(Direction, toTarget); // + = counter-clockwise
            if (!sweep.CounterClockwise) signed = -signed;
            return signed < 0f ? signed + 360f : signed;
        }

        public override AttackShape Preview(Vector2 direction, float power) =>
            AttackShape.Circle(Context.BodyCenter, direction, sweep.RadiusFor(power), sweep.SweepDegrees);
    }
}
