using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>Coin magnet maths: who's in range, and the pull (speeds up, never overshoots). Tested.</summary>
    public static class CoinMagnetRules
    {
        /// <summary>Coin within `radius` of the magnet. Radius 0 or less = magnet off.</summary>
        public static bool InRange(Vector2 coin, Vector2 magnet, float radius) =>
            radius > 0f && (coin - magnet).sqrMagnitude <= radius * radius;

        /// <summary>Next coin position: speed grows by `acceleration` up to `maxSpeed`; stops on the point.</summary>
        public static Vector2 Step(Vector2 coin, Vector2 target, ref float speed, float acceleration, float maxSpeed,
            float deltaTime)
        {
            speed = Mathf.Min(Mathf.Max(0f, maxSpeed), speed + Mathf.Max(0f, acceleration) * deltaTime);
            return Vector2.MoveTowards(coin, target, speed * deltaTime);
        }

        /// <summary>Close enough to hand over.</summary>
        public static bool Caught(Vector2 coin, Vector2 target, float catchDistance) =>
            (coin - target).sqrMagnitude <= catchDistance * catchDistance;
    }
}
