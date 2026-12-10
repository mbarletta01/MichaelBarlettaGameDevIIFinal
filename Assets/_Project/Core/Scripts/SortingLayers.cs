using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>
    /// Sorting layer ids, bottom to top. Draw order = layer, then Order in Layer, then Y (World layer).
    /// Renderers made in code must pick one: Default draws under the floor.
    /// </summary>
    public static class SortingLayers
    {
        public const string GroundName = "Ground", GroundDetailName = "Ground Detail", WorldName = "World",
            OverheadName = "Overhead", EffectsName = "Effects";

        /// <summary>Floor.</summary>
        public static readonly int Ground = SortingLayer.NameToID(GroundName);
        /// <summary>On the floor: surfaces, pits, plates, doors, ground warnings, shadows.</summary>
        public static readonly int GroundDetail = SortingLayer.NameToID(GroundDetailName);
        /// <summary>Y-sorted: characters, walls, props, pickups.</summary>
        public static readonly int World = SortingLayer.NameToID(WorldName);
        /// <summary>Over characters: roofs, canopies. Empty for now.</summary>
        public static readonly int Overhead = SortingLayer.NameToID(OverheadName);
        /// <summary>Over everything: telegraphs, skill lines, sparks, things in the air, particles.</summary>
        public static readonly int Effects = SortingLayer.NameToID(EffectsName);
    }
}
