using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Enemies
{
    // SplitterEnemy, dying into smaller copies. Halves pop outward, never into walls.
    public partial class SplitterEnemy
    {
        private const float WallCheckRadius = 0.3f; // tiles

        private void Split()
        {
            if (config == null || config.SplitCount <= 0) return;

            Vector2 origin = transform.position;
            float startAngle = Random.Range(0f, 360f); // not always the same pattern
            for (int i = 0; i < config.SplitCount; i++)
            {
                float angle = (startAngle + 360f * i / config.SplitCount) * Mathf.Deg2Rad;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 spot = origin + direction * config.SplitSpread;
                if (Scenery.Overlaps(spot, WallCheckRadius)) spot = origin;

                EnemyBase half = SpawnOffspring(config.SplitInto, spot);
                if (half != null && half.TryGetComponent(out Rigidbody2D body))
                    body.linearVelocity = direction * config.SplitPopSpeed;
            }
            GameLog.Write(LogCategory.State, $"{name} split into {config.SplitCount} x {config.SplitInto.name}", this);
        }
    }
}
