using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Weapons
{
    /// <summary>Bow light (ShotMoveSettings): draw, loose an Arrow at active start, recover.</summary>
    public class ShotMove : AttackMove
    {
        private readonly ShotMoveSettings shot;

        public ShotMove(ShotMoveSettings settings, AttackContext context) : base(settings, context) => shot = settings;

        protected override void OnActiveStart()
        {
            Vector2 from = Context.BodyCenter;
            // Each arrow tracks its own hits and freeze.
            Arrow.Spawn(from, Direction, shot, new MoveHits(Context, shot) { Power = Power }, Damage, Knockback);
            Context.Show(AttackShape.Line(from, Direction, Mathf.Min(1.5f, shot.ArrowRange), shot.ArrowRadius * 2f));
        }
    }
}
