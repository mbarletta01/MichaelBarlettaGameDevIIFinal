using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>Push block maths: which way, how far, which cell. 1 tile = 1 cell, cells start at whole numbers.</summary>
    public static class PushRules
    {
        /// <summary>Hit direction to one of four grid directions. Bigger axis wins; a tie goes sideways. Zero = none.</summary>
        public static Vector2Int Snap(Vector2 direction)
        {
            if (direction.sqrMagnitude < 0.0001f) return Vector2Int.zero;
            if (Mathf.Abs(direction.x) >= Mathf.Abs(direction.y))
                return direction.x > 0f ? Vector2Int.right : Vector2Int.left;
            return direction.y > 0f ? Vector2Int.up : Vector2Int.down;
        }

        /// <summary>Most tiles a push may move: light = 1, heavy = up to Max Slide Tiles.</summary>
        public static int Steps(bool heavy, int maxSlideTiles) => heavy ? Mathf.Max(1, maxSlideTiles) : 1;

        /// <summary>Tiles a pull moves the block along `direction`: until it's next to the puller's cell. 0 = already there.</summary>
        public static int PullSteps(Vector2Int blockCell, Vector2Int pullerCell, Vector2Int direction)
        {
            Vector2Int gap = pullerCell - blockCell;
            int along = direction.x != 0 ? gap.x * direction.x : gap.y * direction.y;
            return Mathf.Max(0, along - 1);
        }

        /// <summary>Cell holding a point.</summary>
        public static Vector2Int CellAt(Vector2 point) =>
            new Vector2Int(Mathf.FloorToInt(point.x), Mathf.FloorToInt(point.y));

        /// <summary>Feet position for a block standing in `cell` (pivot bottom-centre).</summary>
        public static Vector2 FeetOf(Vector2Int cell) => new Vector2(cell.x + 0.5f, cell.y);

        /// <summary>Centre of `cell`.</summary>
        public static Vector2 CenterOf(Vector2Int cell) => new Vector2(cell.x + 0.5f, cell.y + 0.5f);
    }
}
