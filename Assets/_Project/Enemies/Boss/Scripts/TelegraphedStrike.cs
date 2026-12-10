using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Systems;
using UnityEngine;

namespace GarlicGame.Enemies
{
    /// <summary>
    /// Ground warning that ends in an impact: Meteor Rain (static), Crusher (tracks, then locks).
    /// Track -> locked -> impact. The warning is drawn by GroundWarningsView; this keeps only the falling sprite
    /// during the last Fall Time. Spawned at runtime; self-destroys.
    /// </summary>
    public class TelegraphedStrike : TransientEffect, IGroundWarning
    {
        /// <summary>Strike settings, from the spawner's config.</summary>
        public struct Settings
        {
            public float Radius;
            public float TrackDuration;  // 0 = never moves
            public float TrackSpeed;     // tiles/sec while tracking
            public float LockDuration;   // time between stopping tracking and impact
            public float FallTime;       // visual only: drop lead time
            public float Damage;
            public float KnockbackSpeed;
            public float Hitstop;        // freeze-frame when it hits the player unguarded
            public bool Unblockable;
            public bool HitsAllies;      // also damages enemies (never its Source)
            public GameObject Source;
            public GroundWarningKind Kind; // Meteor / Crusher: picks the warning colour
            public Sprite FallingSprite;
            public Material SpriteMaterial;
        }

        private Settings s;
        private Transform trackTarget;
        private float elapsed;
        private readonly List<Hurtbox> hurtboxes = new List<Hurtbox>();
        private SpriteRenderer falling;
        private float fallHeight = -1f;
        private bool ended;

        private const float FallStartHeight = 7f; // tiles above the target when the drop starts

        private float WarningTime => Mathf.Max(0.05f, s.TrackDuration + s.LockDuration);

        public void Init(Vector2 position, Transform trackTarget, Settings settings)
        {
            s = settings;
            this.trackTarget = trackTarget;
            Source = settings.Source;
            transform.position = position;

            var fallGo = new GameObject("Falling");
            fallGo.transform.SetParent(transform, false);
            falling = fallGo.AddComponent<SpriteRenderer>();
            falling.sprite = s.FallingSprite;
            falling.sortingLayerID = SortingLayers.Effects;
            falling.sortingOrder = 25;
            if (s.SpriteMaterial != null) falling.sharedMaterial = s.SpriteMaterial;
            falling.enabled = false;

            Redraw();
            GroundWarnings.Announce(this);
        }

        // ---------- What the warning view reads ----------

        public GroundWarningKind Kind => s.Kind;
        public Vector2 Center => transform.position;
        public float Radius => s.Radius;
        public float Progress => Mathf.Clamp01(elapsed / WarningTime);
        public float TimeLeft => Mathf.Max(0f, WarningTime - elapsed);
        public bool Locked => elapsed >= s.TrackDuration;
        public float FallHeight => fallHeight;

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            elapsed += dt;

            // Track the target's feet while tracking; then stay put.
            if (elapsed < s.TrackDuration && trackTarget != null)
                transform.position = Vector2.MoveTowards(transform.position, trackTarget.position, s.TrackSpeed * dt);

            Redraw();
            if (elapsed >= WarningTime) Impact();
        }

        /// <summary>Placeholder drop during the last Fall Time, growing; its height feeds the shadow.</summary>
        private void Redraw()
        {
            Vector2 center = transform.position;
            float timeLeft = WarningTime - elapsed;
            bool dropping = timeLeft <= s.FallTime;
            float t = dropping && s.FallTime > 0f ? 1f - timeLeft / s.FallTime : 1f;
            fallHeight = dropping ? Mathf.Lerp(FallStartHeight, 0f, t) : -1f;

            falling.enabled = s.FallingSprite != null && dropping;
            if (!falling.enabled) return;
            float size = s.Radius * Mathf.Lerp(0.5f, 1.2f, t);
            falling.transform.position = new Vector3(center.x, center.y + fallHeight - size * 0.3f, 0f);
            falling.transform.localScale = new Vector3(size, size, 1f);
        }

        private void OnDestroy() => EndWarning(impact: false);

        private void EndWarning(bool impact)
        {
            if (ended) return;
            ended = true;
            GroundWarnings.End(this, impact);
        }

        private void Impact()
        {
            Vector2 center = transform.position;
            HitScan.Circle(center, s.Radius, hurtboxes);
            bool hitPlayer = false;

            foreach (Hurtbox hurtbox in hurtboxes)
            {
                if (hurtbox.Team == Team.Enemy && !s.HitsAllies) continue;

                Vector2 away = (Vector2)hurtbox.transform.position - center;
                HitOutcome outcome = hurtbox.TryReceiveHit(new HitInfo
                {
                    Damage = s.Damage,
                    KnockbackDirection = away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.down,
                    KnockbackSpeed = s.KnockbackSpeed,
                    AttackerTeam = Team.Enemy,
                    Source = s.Source,
                    Origin = center,
                    Unblockable = s.Unblockable,
                    NotParryable = true,
                    HitsAllies = s.HitsAllies,
                });
                if (hurtbox.Team == Team.Player && outcome == HitOutcome.Hit) hitPlayer = true;
            }

            if (hitPlayer) HitStop.RequestForHit(s.Hitstop, s.Damage);
            EndWarning(impact: true);
            Destroy(gameObject);
        }
    }
}
