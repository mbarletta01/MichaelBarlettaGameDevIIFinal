using System.Collections.Generic;
using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>
    /// How much control a floor gives, as multipliers on each character's own rates. 1 = normal floor.
    /// Sticky = low speed: wading. Low grip = slides (tried as ice, rejected for combat).
    /// </summary>
    public readonly struct SurfaceGrip
    {
        /// <summary>Speeding up (player walking).</summary>
        public readonly float Start;
        /// <summary>Slowing down with no input (player walking).</summary>
        public readonly float Stop;
        /// <summary>Turning / reversing (player walking).</summary>
        public readonly float Turn;
        /// <summary>Top walking speed (player).</summary>
        public readonly float Speed;
        /// <summary>Slowing after a hit (everyone).</summary>
        public readonly float Knockback;
        /// <summary>Enemy walking: speeding up and stopping.</summary>
        public readonly float Enemy;
        /// <summary>Enemy top walking speed.</summary>
        public readonly float EnemySpeed;

        public static readonly SurfaceGrip Normal = new SurfaceGrip(1f, 1f, 1f, 1f, 1f, 1f, 1f);

        public SurfaceGrip(float start, float stop, float turn, float speed, float knockback, float enemy, float enemySpeed)
        {
            Start = Mathf.Max(0f, start);
            Stop = Mathf.Max(0f, stop);
            Turn = Mathf.Max(0f, turn);
            Speed = Mathf.Max(0f, speed);
            Knockback = Mathf.Max(0f, knockback);
            Enemy = Mathf.Max(0f, enemy);
            EnemySpeed = Mathf.Max(0f, enemySpeed);
        }

        public override string ToString() =>
            $"start ×{Start:0.##}, stop ×{Stop:0.##}, turn ×{Turn:0.##}, speed ×{Speed:0.##}, " +
            $"knockback ×{Knockback:0.##}, enemy grip ×{Enemy:0.##}, enemy speed ×{EnemySpeed:0.##}";
    }

    /// <summary>Which surface counts when several overlap.</summary>
    public static class SurfaceRules
    {
        /// <summary>Highest priority wins; a tie keeps the first. -1 = no surfaces.</summary>
        public static int Pick(IReadOnlyList<int> priorities)
        {
            int best = -1;
            for (int i = 0; i < priorities.Count; i++)
                if (best < 0 || priorities[i] > priorities[best]) best = i;
            return best;
        }
    }
}
