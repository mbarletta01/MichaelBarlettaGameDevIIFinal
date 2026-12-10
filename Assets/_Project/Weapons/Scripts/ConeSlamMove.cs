using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Weapons
{
    /// <summary>
    /// Hammer heavy (ConeSlamMoveSettings): shockwave travels out the cone over Wave Duration (ease-out),
    /// hitting closest first. Ignores walls. Captured at release.
    /// </summary>
    public class ConeSlamMove : AttackMove
    {
        private readonly ConeSlamMoveSettings slam;
        private readonly List<Hurtbox> found = new List<Hurtbox>();
        private Vector2 origin;
        private float range;
        private float waveTime;
        private bool waveRunning;

        public ConeSlamMove(ConeSlamMoveSettings settings, AttackContext context) : base(settings, context) => slam = settings;

        // Wave may outlast active: keep it going in recovery.
        protected override float ActiveDuration => Mathf.Max(slam.Active, slam.WaveDuration);

        protected override void OnActiveStart()
        {
            origin = Context.BodyCenter;
            range = slam.RangeFor(Power);
            waveTime = 0f;
            waveRunning = true;
            Context.Show(AttackShape.Cone(origin, Direction, range, slam.ConeAngle));
        }

        protected override void OnActive(float dt)
        {
            Context.Body.linearVelocity = Vector2.zero;
            if (!waveRunning) return;
            waveTime += dt;
            float t = slam.WaveDuration > 0f ? Mathf.Clamp01(waveTime / slam.WaveDuration) : 1f;
            float radius = range * (1f - (1f - t) * (1f - t)); // ease-out, like a shockwave
            float halfAngle = slam.ConeAngle * 0.5f;

            HitScan.Circle(origin, radius, found);
            foreach (Hurtbox target in found)
            {
                // Nearest point, so big targets poking in get hit.
                Vector2 closest = target.Collider != null ? target.Collider.ClosestPoint(origin) : (Vector2)target.transform.position;
                Vector2 toTarget = closest - origin;
                bool inside = toTarget.sqrMagnitude < 0.0001f ||
                              (toTarget.magnitude <= radius && Vector2.Angle(Direction, toTarget) <= halfAngle);
                if (!inside) continue;
                Vector2 away = (Vector2)target.transform.position - origin;
                Hits.TryHit(target, Damage, away.sqrMagnitude > 0.0001f ? away.normalized : Direction, Knockback, origin);
            }
            if (t >= 1f) waveRunning = false;
        }

        public override AttackShape Preview(Vector2 direction, float power) =>
            AttackShape.Cone(Context.BodyCenter, direction, slam.RangeFor(power), slam.ConeAngle);
    }
}
