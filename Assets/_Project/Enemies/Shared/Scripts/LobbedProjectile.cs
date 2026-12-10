using System;
using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Systems;
using UnityEngine;

namespace GarlicGame.Enemies
{
    /// <summary>
    /// Flies A to B over a fixed time on a fake arc (visual only; passes walls). Announces a ground warning at the
    /// landing spot (GroundWarningsView draws it). Landing: impact hit, then onLanded (Lobber hazard, boss add).
    /// </summary>
    public class LobbedProjectile : TransientEffect, IGroundWarning
    {
        private Vector2 start;
        private Vector2 end;
        private float flightTime;
        private float elapsed;
        private float arcHeight;
        private float impactRadius;
        private float impactDamage;
        private float impactKnockback;
        private Action<Vector2> onLanded;
        private GroundWarningKind kind;
        private float height;
        private bool ended;

        private SpriteRenderer body;

        private readonly List<Hurtbox> hurtboxes = new List<Hurtbox>();

        public void Init(Vector2 start, Vector2 end, float flightTime, float impactRadius, float impactDamage, float impactKnockback,
            GameObject source, Sprite sprite, Material spriteMaterial, GroundWarningKind kind, Action<Vector2> onLanded)
        {
            this.start = start;
            this.end = end;
            this.flightTime = Mathf.Max(0.05f, flightTime);
            this.impactRadius = impactRadius;
            this.impactDamage = impactDamage;
            this.impactKnockback = impactKnockback;
            this.onLanded = onLanded;
            this.kind = kind;
            Source = source;
            arcHeight = Mathf.Clamp(Vector2.Distance(start, end) * 0.35f, 0.5f, 3f);

            gameObject.layer = PhysicsLayers.Projectile;
            body = gameObject.AddComponent<SpriteRenderer>();
            body.sprite = sprite;
            body.color = new Color(0.9f, 0.9f, 0.3f);
            body.sortingLayerID = SortingLayers.Effects;
            body.sortingOrder = 20; // in the air: draw over everything
            if (spriteMaterial != null) body.sharedMaterial = spriteMaterial;
            transform.localScale = new Vector3(0.35f, 0.35f, 1f);

            transform.position = start;
            GroundWarnings.Announce(this);
        }

        // ---------- What the warning view reads ----------

        public GroundWarningKind Kind => kind;
        public Vector2 Center => end;
        public float Radius => impactRadius;
        public float Progress => Mathf.Clamp01(elapsed / flightTime);
        public float TimeLeft => Mathf.Max(0f, flightTime - elapsed);
        public bool Locked => true;
        public float FallHeight => height;

        private void FixedUpdate()
        {
            elapsed += Time.fixedDeltaTime;
            float t = Mathf.Clamp01(elapsed / flightTime);

            // Ground lerp plus a visual parabola.
            Vector2 ground = Vector2.Lerp(start, end, t);
            height = 4f * arcHeight * t * (1f - t);
            transform.position = new Vector3(ground.x, ground.y + height, 0f);

            if (t >= 1f) Land();
        }

        private void Land()
        {
            HitScan.Circle(end, impactRadius, hurtboxes);
            foreach (Hurtbox hurtbox in hurtboxes)
            {
                if (hurtbox.Team == Team.Enemy) continue; // the impact itself spares enemies (hazards don't)

                Vector2 away = (Vector2)hurtbox.transform.position - end;
                hurtbox.TryReceiveHit(new HitInfo
                {
                    Damage = impactDamage,
                    KnockbackDirection = away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.down,
                    KnockbackSpeed = impactKnockback,
                    AttackerTeam = Team.Enemy,
                    Source = Source,
                    Origin = end,
                    NotParryable = true, // blockable, but no attacker to punish
                });
            }

            EndWarning(impact: true);
            onLanded?.Invoke(end);
            Destroy(gameObject);
        }

        // Removed mid-air (fight reset): the warning goes without a landing flash.
        private void OnDestroy() => EndWarning(impact: false);

        private void EndWarning(bool impact)
        {
            if (ended) return;
            ended = true;
            GroundWarnings.End(this, impact);
        }
    }
}
