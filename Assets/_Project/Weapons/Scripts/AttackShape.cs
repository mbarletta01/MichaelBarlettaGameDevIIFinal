using UnityEngine;

namespace GarlicGame.Weapons
{
    /// <summary>An attack's area, for views (flash, preview). Plain data.</summary>
    public struct AttackShape
    {
        public enum Kind { None, Box, Circle, Cone, Line }

        public Kind Type;
        public Vector2 Center;     // Box / Line: the middle of it. Circle / Cone: the origin.
        public Vector2 Direction;  // which way it points (normalised)
        public Vector2 Size;       // Box / Line: (length along Direction, width across it)
        public float Radius;       // Circle / Cone: how far it reaches
        public float Degrees;      // Cone: total angle. Circle: how far round (360 = all of it)

        public static AttackShape Box(Vector2 center, Vector2 direction, float length, float width) =>
            new AttackShape { Type = Kind.Box, Center = center, Direction = direction, Size = new Vector2(length, width) };

        public static AttackShape Line(Vector2 from, Vector2 direction, float length, float width) =>
            new AttackShape { Type = Kind.Line, Center = from + direction * (length * 0.5f), Direction = direction,
                Size = new Vector2(length, width) };

        public static AttackShape Circle(Vector2 center, Vector2 direction, float radius, float degrees = 360f) =>
            new AttackShape { Type = Kind.Circle, Center = center, Direction = direction, Radius = radius, Degrees = degrees };

        public static AttackShape Cone(Vector2 origin, Vector2 direction, float radius, float degrees) =>
            new AttackShape { Type = Kind.Cone, Center = origin, Direction = direction, Radius = radius, Degrees = degrees };

        /// <summary>Box / Line rotation (deg), as for OverlapBox.</summary>
        public float Angle => Mathf.Atan2(Direction.y, Direction.x) * Mathf.Rad2Deg;
    }
}
