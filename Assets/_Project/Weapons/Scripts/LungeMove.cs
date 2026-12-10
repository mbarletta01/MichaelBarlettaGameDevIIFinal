using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Weapons
{
    /// <summary>Sword heavy (LungeMoveSettings): crouch, then dash the charged distance through enemies, blade box hitting. Walls stop it.</summary>
    public class LungeMove : AttackMove
    {
        private readonly LungeMoveSettings lunge;
        private readonly List<Hurtbox> found = new List<Hurtbox>();
        private float speed;

        public LungeMove(LungeMoveSettings settings, AttackContext context) : base(settings, context) => lunge = settings;

        public override bool PassesThroughEnemies => CurrentPhase == Phase.Active;

        protected override void OnBegin() => speed = lunge.DistanceFor(Power) / Mathf.Max(0.01f, lunge.Active);

        protected override void OnActiveStart() =>
            Context.Show(AttackShape.Line(Context.BodyCenter, Direction, lunge.DistanceFor(Power) + lunge.Reach, lunge.Width));

        protected override void OnActive(float dt)
        {
            Context.Body.linearVelocity = Direction * speed;
            Vector2 center = Context.BodyCenter + Direction * (lunge.Reach * 0.5f);
            HitScan.Box(center, new Vector2(lunge.Reach, lunge.Width), Mathf.Atan2(Direction.y, Direction.x) * Mathf.Rad2Deg, found);
            foreach (Hurtbox target in found)
                Hits.TryHit(target, Damage, Hits.KnockbackDirection(Direction, Context.BodyCenter, target.transform.position),
                    Knockback, Context.BodyCenter);
        }

        public override AttackShape Preview(Vector2 direction, float power) =>
            AttackShape.Line(Context.BodyCenter, direction, lunge.DistanceFor(power) + lunge.Reach, lunge.Width);
    }
}
