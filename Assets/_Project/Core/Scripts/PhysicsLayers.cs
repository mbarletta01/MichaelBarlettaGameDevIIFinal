using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>
    /// Physics layer numbers (Project Settings > Tags and Layers). Code never uses a raw number or name.
    /// Masks for queries: Mask / AllExcept / Filter. Who touches whom: the collision matrix, table in
    /// Docs/SYSTEMS_GUIDE.md. The matrix never affects queries.
    /// </summary>
    public static class PhysicsLayers
    {
        public const int Default = 0;
        /// <summary>Walls, tile walls, gates, push blocks, breakables, solid props.</summary>
        public const int World = 6;
        public const int Player = 7;
        public const int Enemy = 8;
        public const int NPC = 9;
        /// <summary>Arrows, bolts, lobbed shots, the gather vortex.</summary>
        public const int Projectile = 10;
        /// <summary>Coins, hearts, items on the ground.</summary>
        public const int Pickup = 11;
        /// <summary>Trigger-only world things: pits, surfaces, wind, plates, doors, encounter areas, camera bounds.</summary>
        public const int Sensor = 12;

        /// <summary>Player colliders only, triggers included. For "is a player touching this".</summary>
        public static readonly ContactFilter2D PlayersFilter = Filter(Mask(Player), triggers: true);

        /// <summary>Mask of the listed layers: Mask(PhysicsLayers.Player, PhysicsLayers.Enemy).</summary>
        public static LayerMask Mask(params int[] layers)
        {
            int bits = 0;
            foreach (int layer in layers) bits |= 1 << layer;
            return bits;
        }

        /// <summary>Every layer but the listed ones. Default stays in.</summary>
        public static LayerMask AllExcept(params int[] layers) => ~Mask(layers).value;

        /// <summary>Query filter for a mask. `triggers` off = solid colliders only.</summary>
        public static ContactFilter2D Filter(LayerMask mask, bool triggers)
        {
            var filter = new ContactFilter2D { useTriggers = triggers };
            filter.SetLayerMask(mask);
            return filter;
        }
    }
}
