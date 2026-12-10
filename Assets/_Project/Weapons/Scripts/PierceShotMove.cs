using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Weapons
{
    /// <summary>Bow heavy (PierceShotMoveSettings): instant beam through enemies to the first wall or range, with recoil.</summary>
    public class PierceShotMove : AttackMove
    {
        private static readonly ContactFilter2D SolidOnly = new ContactFilter2D { useTriggers = false };
        private readonly PierceShotMoveSettings shot;
        private readonly List<Hurtbox> found = new List<Hurtbox>();
        private readonly List<RaycastHit2D> rays = new List<RaycastHit2D>();

        public PierceShotMove(PierceShotMoveSettings settings, AttackContext context) : base(settings, context) => shot = settings;

        protected override void OnActiveStart()
        {
            Vector2 from = Context.BodyCenter;
            float length = LengthToWall(from, Direction);
            float width = shot.WidthFor(Power);
            AttackShape beam = AttackShape.Line(from, Direction, length, width);
            Context.ShowBeam(beam); // the laser (PlayerWeaponView.Beam.cs)

            HitScan.Box(beam.Center, beam.Size, beam.Angle, found);
            foreach (Hurtbox target in found)
                Hits.TryHit(target, Damage, Direction, Knockback, from);
            Context.Body.linearVelocity = -Direction * shot.RecoilSpeed;
        }

        protected override void OnActive(float dt) { } // the beam is a single step; recoil slides out in recovery

        /// <summary>Distance to the first wall, or range.</summary>
        private float LengthToWall(Vector2 from, Vector2 direction)
        {
            int count = Physics2D.Raycast(from, direction, SolidOnly, rays, shot.Range);
            float best = shot.Range;
            for (int i = 0; i < count; i++)
            {
                RaycastHit2D hit = rays[i];
                if (hit.collider == null || hit.rigidbody == Context.Body) continue;
                if (hit.rigidbody != null && hit.rigidbody.bodyType == RigidbodyType2D.Dynamic) continue; // characters: pierced
                if (hit.collider.GetComponentInParent<Hurtbox>() != null) continue; // switches and other targets: pierced
                best = Mathf.Min(best, hit.distance);
            }
            return best;
        }

        public override AttackShape Preview(Vector2 direction, float power) =>
            AttackShape.Line(Context.BodyCenter, direction, LengthToWall(Context.BodyCenter, direction), shot.WidthFor(power));
    }
}
