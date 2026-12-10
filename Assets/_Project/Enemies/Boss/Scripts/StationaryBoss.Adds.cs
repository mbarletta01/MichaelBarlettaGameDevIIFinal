using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Enemies
{
    // StationaryBoss, add wave: lobs adds; immune while any are alive (AliveAdds).
    // An add stops counting when it dies. Never get stuck immune:
    //   - adds land only on open arena floor (FindLandingSpot)
    //   - adds outside the arena are removed
    //   - throws lost mid-air stop counting
    public partial class StationaryBoss
    {
        private void LaunchAdd()
        {
            if (!FindLandingSpot(out Vector2 landing))
            {
                GameLog.Write(LogCategory.State, $"{name}: no open floor found for an add after {config.AddLandingTries} tries; " +
                    "that add isn't thrown", this);
                return;
            }

            var go = new GameObject($"{name}_AddProjectile");
            LobbedProjectile projectile = go.AddComponent<LobbedProjectile>();
            addsInFlight.Add(projectile);
            projectile.Init(
                (Vector2)transform.position + Vector2.up * launchHeight, landing, config.AddFlightTime,
                config.AddImpactRadius, config.AddImpactDamage, config.AddImpactKnockback,
                gameObject, bodyRenderer != null ? bodyRenderer.sprite : null, bodyRenderer != null ? bodyRenderer.sharedMaterial : null,
                GroundWarningKind.AddLanding, spot => SpawnAddAt(projectile, spot));
        }

        /// <summary>Random clear spot between Add Landing Min / Max Radius, inside the arena. False if none found.</summary>
        private bool FindLandingSpot(out Vector2 landing)
        {
            Vector2 origin = transform.position;
            float minRadius = Mathf.Max(config.AddLandingMinRadius, footprintRadius + 1f); // never inside the boss
            float maxRadius = Mathf.Max(minRadius, config.AddLandingMaxRadius);
            for (int attempt = 0; attempt < config.AddLandingTries; attempt++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                Vector2 spot = origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(minRadius, maxRadius);
                landing = ClampToArena(spot, 1f);
                if (IsOpenFloor(landing)) return true;
            }
            landing = origin;
            return false;
        }

        /// <summary>Nothing solid within Add Landing Clearance (incl. the boss's wide base). Enemies / triggers ignored.</summary>
        private bool IsOpenFloor(Vector2 point)
        {
            foreach (Collider2D hit in Physics2D.OverlapCircleAll(point, config.AddLandingClearance))
            {
                if (hit.isTrigger || hit == arenaBounds) continue; // the arena's own outline isn't a wall
                Rigidbody2D body = hit.attachedRigidbody;
                bool scenery = body == null || body.bodyType == RigidbodyType2D.Static; // walls, pillars, tilemaps
                bool myBase = body != null && body == Body;
                if (scenery || myBase) return false;
            }
            return true;
        }

        private void SpawnAddAt(LobbedProjectile projectile, Vector2 position)
        {
            if (this == null) return; // boss destroyed while the add was in the air
            addsInFlight.Remove(projectile);
            if (addPrefab == null || IsDead) return;

            // Spawn a copy of the prefab.
            GameObject add = Instantiate(addPrefab, position, Quaternion.identity);
            add.SetActive(true);
            if (add.TryGetComponent(out EnemyBase enemy))
            {
                enemy.MarkSpawnedByEnemy();
                adds.Add(enemy);
            }
        }

        /// <summary>Drop adds that are dead, destroyed, out of reach or lost mid-air.</summary>
        private void PruneAdds()
        {
            addsInFlight.RemoveAll(projectile => projectile == null); // a throw that never landed

            for (int i = adds.Count - 1; i >= 0; i--)
            {
                EnemyBase add = adds[i];
                if (add == null) { adds.RemoveAt(i); continue; }
                if (add.IsDead)
                {
                    Destroy(add.gameObject, 0.5f); // dead adds are hidden by EnemyBase; clean them up
                    adds.RemoveAt(i);
                }
                else if (config.RemoveAddsOutsideArena && IsOutsideArena(add.transform.position))
                {
                    GameLog.Write(LogCategory.State, $"{name}: {add.name} ended up outside the arena at " +
                        $"{(Vector2)add.transform.position:0.0}; removed so the boss doesn't stay immune", this);
                    Destroy(add.gameObject);
                    adds.RemoveAt(i);
                }
            }
        }

        private bool IsOutsideArena(Vector2 point)
        {
            if (arenaBounds == null) return false; // no arena known: nothing to compare against
            Bounds b = arenaBounds.bounds;
            return point.x < b.min.x || point.x > b.max.x || point.y < b.min.y || point.y > b.max.y;
        }
    }
}
