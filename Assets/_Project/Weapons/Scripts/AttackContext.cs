using System;
using GarlicGame.Combat;
using UnityEngine;

namespace GarlicGame.Weapons
{
    /// <summary>What a move needs from its user: body, position, energy, view callbacks. Moves never look things up.</summary>
    public class AttackContext
    {
        public readonly GameObject Owner;
        public readonly Rigidbody2D Body;
        public readonly Energy Energy;      // optional: hits refill it
        public readonly Team Team;
        private readonly float bodyCenterHeight;
        private readonly Action<AttackShape> showShape;
        private readonly Action<AttackShape> showBeam;

        public AttackContext(GameObject owner, Rigidbody2D body, Energy energy, Team team, float bodyCenterHeight,
            Action<AttackShape> showShape, Action<AttackShape> showBeam = null)
        {
            Owner = owner;
            Body = body;
            Energy = energy;
            Team = team;
            this.bodyCenterHeight = bodyCenterHeight;
            this.showShape = showShape;
            this.showBeam = showBeam;
        }

        /// <summary>Tier multiplier + element of the weapon in hand. The user sets it; each move reads it when it starts.</summary>
        public WeaponHitBonus Bonus { get; set; } = WeaponHitBonus.None;

        /// <summary>Body center (pivot at the feet). Hit shapes start here.</summary>
        public Vector2 BodyCenter => BodyScale.PointAboveFeet(Owner.transform, bodyCenterHeight);

        /// <summary>Tell views an area was hit.</summary>
        public void Show(AttackShape shape) => showShape?.Invoke(shape);

        /// <summary>Tell views a beam fired.</summary>
        public void ShowBeam(AttackShape line) => showBeam?.Invoke(line);
    }
}
