using System.Collections;
using System.Text;
using GarlicGame.Combat;
using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>
    /// On a character: gets pushed by GustZones. No WindReceiver = wind ignores it.
    /// Push is added after everyone's movement this step and taken back off after physics,
    /// so movement code never sees the wind (it just gets carried).
    /// </summary>
    [DefaultExecutionOrder(90)] // after the movers set velocity
    [RequireComponent(typeof(Rigidbody2D))]
    public class WindReceiver : MonoBehaviour, IDebugInfo
    {
        private Rigidbody2D body;
        private Health health;          // optional: weight and death
        private PitFaller pitFaller;    // optional: no push mid-fall
        private IAirborne[] airborneSources;
        private bool isPlayer;
        private Vector2 applied;        // push added this step, taken off after physics

        /// <summary>Push on this character right now (tiles/s).</summary>
        public Vector2 CurrentPush => applied;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            health = GetComponent<Health>();
            pitFaller = GetComponent<PitFaller>();
            airborneSources = GetComponents<IAirborne>();
            isPlayer = GetComponent<CombatTarget>() != null;
        }

        private void OnEnable() => StartCoroutine(RemoveAfterPhysics());

        private void OnDisable() => applied = Vector2.zero;

        private void FixedUpdate()
        {
            applied = Vector2.zero;
            if (!CanBePushed()) return;
            Vector2 push = GustZone.PushAt(transform.position, isPlayer, Weight()); // pivot = feet
            if (push == Vector2.zero) return;
            body.linearVelocity += push;
            applied = push;
        }

        // After the physics step, before the next FixedUpdate: movers get their own velocity back.
        private IEnumerator RemoveAfterPhysics()
        {
            var wait = new WaitForFixedUpdate();
            while (true)
            {
                yield return wait;
                if (applied == Vector2.zero) continue;
                body.linearVelocity = WindRules.RemovePush(body.linearVelocity, applied);
            }
        }

        private bool CanBePushed()
        {
            if (body.bodyType != RigidbodyType2D.Dynamic) return false;
            if (health != null && health.IsDead) return false;
            if (pitFaller != null && pitFaller.IsFalling) return false;
            foreach (IAirborne source in airborneSources)
                if (source != null && source.IsAirborne) return false;
            return true;
        }

        // Same weight as knockback: light things blow further.
        private float Weight() => health != null && health.Stats != null ? health.Stats.KnockbackMultiplier : 1f;

        public string DebugTitle => "Wind";

        public void AppendDebugInfo(StringBuilder into)
        {
            into.AppendLine(applied == Vector2.zero ? "still air" : $"pushed {applied.magnitude:0.0} tiles/s toward {applied.normalized:F1}");
        }
    }
}
