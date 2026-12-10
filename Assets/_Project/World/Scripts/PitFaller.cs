using System;
using System.Text;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Enemies;
using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>
    /// On a character: falls into pits. Feet over a hole while grounded (no IAirborne says otherwise) = drop.
    /// After the drop: Come Back (player: last safe ground, fall damage) or Defeated (enemies). Rules: PitConfig.
    /// Drawn by PitFallView; the player's state lock: PlayerHitReaction.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Health))]
    public class PitFaller : MonoBehaviour, IDebugInfo
    {
        public enum Outcome { ComeBack, Defeated }

        [SerializeField] private PitConfig config;
        [Tooltip("After the drop: back on safe ground (player) or defeated (enemies).")]
        [SerializeField] private Outcome outcome = Outcome.Defeated;

        private Rigidbody2D body;
        private Health health;
        private EnemyBase enemy;
        private IAirborne[] airborneSources;
        private bool falling;
        private float fallTime;
        private float overPitFor;
        private Vector2 lastSafe;
        private int falls;

        public bool IsFalling => falling;
        /// <summary>0 at the edge, 1 at the bottom.</summary>
        public float FallProgress => falling && config != null ? Mathf.Clamp01(fallTime / config.FallDuration) : 0f;
        /// <summary>Died by falling (no corpse on the floor).</summary>
        public bool FellIn { get; private set; }
        public float RespawnInvulnerability => config != null ? config.RespawnInvulnerability : 0f;

        public event Action FallStarted;
        /// <summary>The drop is over. True = came back on safe ground.</summary>
        public event Action<bool> FallEnded;

        private void OnValidate() => ConfigAutoAssign.Fill(ref config, this);

        private void Awake()
        {
            ConfigAutoAssign.Fill(ref config, this);
            body = GetComponent<Rigidbody2D>();
            health = GetComponent<Health>();
            enemy = GetComponent<EnemyBase>();
            airborneSources = GetComponents<IAirborne>();
            lastSafe = transform.position;
            if (config == null) Debug.LogError($"{name}: {nameof(PitFaller)} has no {nameof(PitConfig)}.", this);
        }

        private void OnDisable()
        {
            if (falling) EndFall(cameBack: false);
        }

        private void FixedUpdate()
        {
            if (config == null) return;
            if (health.IsDead) { if (falling) EndFall(cameBack: false); return; }
            if (!falling) FellIn = false; // revived (gym respawn)

            if (falling)
            {
                body.linearVelocity = Vector2.zero;
                fallTime += Time.fixedDeltaTime;
                if (fallTime >= config.FallDuration) Land();
                return;
            }

            if (outcome == Outcome.Defeated && !config.EnemiesFall) return;
            Vector2 feet = transform.position;
            bool airborne = IsAirborne();
            if (!airborne && Pit.AnyContains(feet))
            {
                overPitFor += Time.fixedDeltaTime;
                if (overPitFor >= config.EdgeGrace) StartFall();
                return;
            }
            overPitFor = 0f;
            if (!airborne && !Pit.AnyNear(feet, config.SafeGroundMargin)) lastSafe = feet;
        }

        private bool IsAirborne()
        {
            foreach (IAirborne source in airborneSources)
                if (source != null && source.IsAirborne) return true;
            return false;
        }

        private void StartFall()
        {
            falling = true;
            fallTime = 0f;
            overPitFor = 0f;
            falls++;
            body.linearVelocity = Vector2.zero;
            if (enemy != null) enemy.Hold(this); // no thinking on the way down
            GameLog.Write(LogCategory.World, $"{name} fell into a pit ({config.FallDuration:0.##}s drop).", this);
            SafeEvent.Raise(FallStarted, this);
        }

        private void Land()
        {
            if (outcome == Outcome.ComeBack)
            {
                transform.position = lastSafe;
                body.position = lastSafe;
                EndFall(cameBack: true);
                if (config.PlayerDamage > 0f)
                    health.ApplyDamage(new HitInfo
                    {
                        Damage = config.PlayerDamage, NoHitstun = true, IgnoresDefenses = true,
                        AttackerTeam = Team.Enemy, Source = gameObject, Origin = lastSafe,
                    });
                GameLog.Write(LogCategory.World, $"{name} climbed back out at {lastSafe:F1}, -{config.PlayerDamage:0} HP.", this);
                return;
            }

            FellIn = true;
            EndFall(cameBack: false);
            health.ApplyDamage(new HitInfo
            {
                Damage = health.Current + 1f, IgnoresDefenses = true, NoHitstun = true,
                AttackerTeam = Team.Enemy, Source = gameObject,
            });
            GameLog.Write(LogCategory.World, $"{name} is gone (fell in).", this);
        }

        private void EndFall(bool cameBack)
        {
            falling = false;
            fallTime = 0f;
            if (enemy != null) enemy.Release(this);
            SafeEvent.Raise(FallEnded, cameBack, this);
        }

        public string DebugTitle => "Pits";

        public void AppendDebugInfo(StringBuilder into)
        {
            into.Append(falling ? $"FALLING {FallProgress * 100f:0}%" : IsAirborne() ? "airborne (crosses pits)" : "grounded")
                .Append("   falls: ").Append(falls).AppendLine();
            into.Append("safe ground: ").AppendLine(lastSafe.ToString("F1"));
        }
    }
}
