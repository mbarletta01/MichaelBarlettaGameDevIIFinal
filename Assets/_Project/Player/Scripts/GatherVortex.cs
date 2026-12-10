using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Enemies;
using GarlicGame.Systems;
using UnityEngine;

namespace GarlicGame.Player
{
    /// <summary>
    /// The thrown vortex (Gather). Flies to its spot (walls stop it), opens, drags other-team characters to the centre,
    /// then closes. Caught = stunned while pulled + Stagger after. Gameplay only: GatherSkillView draws it.
    /// The one exception to "enemies are never pushed or pulled" (team decision 2026-11-11). Not a hit: no damage.
    /// </summary>
    public class GatherVortex : MonoBehaviour
    {
        public enum Phase { Flying, Open, Closed }

        private GatherSkillConfig config;
        private Team ownTeam;
        private Vector2 target;
        private float openTime;
        private readonly HashSet<KnockbackReceiver> caught = new HashSet<KnockbackReceiver>();
        private readonly List<Hurtbox> scanned = new List<Hurtbox>();
        private readonly List<RaycastHit2D> wallHits = new List<RaycastHit2D>();

        private const float WallProbe = 0.2f; // flight stops this close to a wall (tiles)

        public Phase Current { get; private set; } = Phase.Flying;
        public Vector2 Center => transform.position;
        public float PullRadius => config != null ? config.PullRadius : 0f;
        public float CoreRadius => config != null ? config.CoreRadius : 0f;
        /// <summary>Open: 0 just opened, 1 closing.</summary>
        public float OpenProgress => config != null && Current == Phase.Open ? Mathf.Clamp01(openTime / config.Duration) : 0f;
        public int CaughtCount => caught.Count;

        /// <summary>Opened at its spot / closed (count caught). For views and sounds.</summary>
        public event System.Action Opened;
        public event System.Action<int> Closed;

        /// <summary>Spawn and send off. `team` = the thrower's: never pulled.</summary>
        public static GatherVortex Throw(GatherSkillConfig config, Team team, Vector2 from, Vector2 to)
        {
            var go = new GameObject("GatherVortex") { layer = PhysicsLayers.Projectile };
            go.transform.position = from;
            var vortex = go.AddComponent<GatherVortex>();
            vortex.config = config;
            vortex.ownTeam = team;
            vortex.target = to;
            return vortex;
        }

        private void FixedUpdate()
        {
            if (config == null) { Destroy(gameObject); return; }
            float dt = Time.fixedDeltaTime;
            switch (Current)
            {
                case Phase.Flying: Fly(dt); break;
                case Phase.Open: Pull(dt); break;
            }
        }

        private void Fly(float dt)
        {
            Vector2 next = Vector2.MoveTowards(Center, target, config.ThrowSpeed * dt);
            bool wall = Scenery.Overlaps(next, WallProbe);
            if (!wall) transform.position = next;
            if (wall || next == target) Open(wall);
        }

        private void Open(bool hitWall)
        {
            Current = Phase.Open;
            openTime = 0f;
            GameLog.Write(LogCategory.Skills, $"Gather vortex opened{(hitWall ? " early (wall)" : "")}: radius {config.PullRadius:0.#} tiles, " +
                $"pull {config.PullSpeed:0.#} tiles/s for {config.Duration:0.##}s", this);
            SafeEvent.Raise(Opened, this);
        }

        private void Pull(float dt)
        {
            openTime += dt;
            float left = config.Duration - openTime;
            if (left <= 0f)
            {
                Close();
                return;
            }

            HitScan.Circle(Center, config.PullRadius, scanned);
            foreach (Hurtbox h in scanned)
            {
                if (h == null || h.Team == ownTeam || h.Team == Team.World) continue;
                KnockbackReceiver mover = h.GetComponentInParent<KnockbackReceiver>();
                if (mover == null) continue;
                float weight = Weight(h);
                if (weight <= 0f) continue; // immovable (boss)
                Vector2 at = h.Collider != null ? (Vector2)h.Collider.bounds.center : (Vector2)h.transform.position;
                if (config.RequireLineOfSight && WallBetween(Center, at)) continue;

                if (caught.Add(mover)) GameLog.Write(LogCategory.Skills, $"Gather caught {mover.name} (weight {weight:0.##})", this);
                mover.Stun(left + config.Stagger, ignoreImmunity: true); // held while pulled, then the stagger
                mover.Push(GatherRules.PullVelocity(at, Center, config.CoreRadius, config.PullSpeed, weight, dt));
            }
        }

        private void Close()
        {
            Current = Phase.Closed;
            GameLog.Write(LogCategory.Skills, $"Gather vortex closed: {caught.Count} caught, staggered {config.Stagger:0.##}s", this);
            SafeEvent.Raise(Closed, caught.Count, this);
            Destroy(gameObject);
        }

        private float Weight(Hurtbox h)
        {
            if (!config.UseEnemyWeight) return 1f;
            CombatantStats stats = h.Health != null ? h.Health.Stats : null;
            return stats != null ? stats.KnockbackMultiplier : 1f;
        }

        /// <summary>Static / bodiless solid in the way (walls, tilemaps).</summary>
        private bool WallBetween(Vector2 from, Vector2 to)
        {
            int count = Physics2D.Linecast(from, to, new ContactFilter2D { useTriggers = false }, wallHits);
            for (int i = 0; i < count; i++)
            {
                Rigidbody2D rb = wallHits[i].collider.attachedRigidbody;
                if (rb == null || rb.bodyType == RigidbodyType2D.Static) return true;
            }
            return false;
        }
    }
}
