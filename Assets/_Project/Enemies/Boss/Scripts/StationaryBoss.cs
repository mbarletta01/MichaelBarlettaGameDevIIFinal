using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Enemies
{
    /// <summary>
    /// Boss that never moves. Intro -> [Gap -> Cast (tell) -> Attack] ...
    /// Attacks: Add Wave (immune meanwhile), Meteor Rain, Crusher (tracks, locks, drops). Numbers: StationaryBossConfig.
    /// Immunity via IHitInterceptor: hits clang. Add Wave: StationaryBoss.Adds.cs.
    /// </summary>
    public partial class StationaryBoss : EnemyBase, IHitInterceptor, IBossBar
    {
        [SerializeField] private StationaryBossConfig config;

        [Tooltip("Enemy prefab launched by Add Wave.")]
        [SerializeField] private GameObject addPrefab;

        [Tooltip("Arena area (e.g. camera bounds). Meteors and adds stay inside.")]
        [SerializeField] private Collider2D arenaBounds;

        [Tooltip("The boss's body sprite: the crusher and launched adds borrow its look.")]
        [SerializeField] private SpriteRenderer bodyRenderer;

        // Tints, immune ring, health bar: BossView. Ground warnings: GroundWarningStyle (shared).
        [Tooltip("Where adds are launched from, above the boss's feet (tiles).")]
        [SerializeField] private float launchHeight = 3f;
        [Tooltip("Base half-width (tiles). Adds land at least this + 1 away.")]
        [SerializeField, Min(0f)] private float footprintRadius = 2f;

        private enum Phase { Intro, Gap, Cast, Attack }
        private enum Attack { AddWave, Meteors, Crusher }

        private Phase phase = Phase.Intro;
        private Attack current;
        private Attack lastNonAdd = Attack.Crusher;
        private float phaseTime;
        private int spawnedThisAttack;
        private float spawnTimer;

        private float addCooldownRemaining;
        private float meteorCooldownRemaining;
        private float crusherCooldownRemaining;

        private readonly List<EnemyBase> adds = new List<EnemyBase>();
        private readonly List<LobbedProjectile> addsInFlight = new List<LobbedProjectile>();

        protected override EnemyConfigBase BaseConfig => config;

        public int AliveAdds => adds.Count + addsInFlight.Count;

        /// <summary>No dodging through the base.</summary>
        public override bool CanBeDodgedThrough => false;
        public bool IsImmune => config != null && config.InvulnerableWhileAddsAlive && AliveAdds > 0;

        /// <summary>What the boss is casting (tell), for its view.</summary>
        public enum CastKind { None, AddWave, Meteors, Crusher }
        public CastKind Casting => phase != Phase.Cast ? CastKind.None
            : current == Attack.AddWave ? CastKind.AddWave : current == Attack.Meteors ? CastKind.Meteors : CastKind.Crusher;

        /// <summary>A hit clanged off while immune. Views flash.</summary>
        public event System.Action ImmuneHit;

        // ---------- HUD boss bar (BossBars) ----------
        public Health BarHealth => Health;
        public bool BarImmune => IsImmune;
        public bool BarShown => !IsDead && isActiveAndEnabled;

        private void OnValidate() => ConfigAutoAssign.Fill(ref config, this);

        protected override void Awake()
        {
            ConfigAutoAssign.Fill(ref config, this);
            base.Awake();
            if (bodyRenderer == null) bodyRenderer = GetComponentInChildren<SpriteRenderer>();
            if (addPrefab == null) Debug.LogError($"{name}: {nameof(StationaryBoss)} has no add prefab assigned.", this);
            if (arenaBounds == null)
                Debug.LogWarning($"{name}: {nameof(StationaryBoss)} has no Arena Bounds, so adds and meteors don't know where " +
                                 "the walls are and adds may land out of reach. Assign the room's bounds collider.", this);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Health.Died += OnBossDied;
            BossBars.Add(this);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            Health.Died -= OnBossDied;
            BossBars.Remove(this);
            ClearFight(); // switched off mid-fight: clear adds and projectiles
        }

        protected override void Think(float dt)
        {
            Body.linearVelocity = Vector2.zero;
            phaseTime += dt;
            PruneAdds();

            meteorCooldownRemaining -= dt;
            crusherCooldownRemaining -= dt;
            if (AliveAdds == 0) addCooldownRemaining -= dt; // wave cooldown only runs once the adds are cleared

            switch (phase)
            {
                case Phase.Intro:
                    DebugState = "Intro";
                    if (phaseTime >= config.StartDelay) EnterPhase(Phase.Gap);
                    break;

                case Phase.Gap:
                    DebugState = "Idle";
                    if (phaseTime >= config.AttackGap && TryChooseAttack(out Attack next))
                    {
                        current = next;
                        EnterPhase(Phase.Cast);
                    }
                    break;

                case Phase.Cast:
                    DebugState = $"Cast {current}";
                    if (phaseTime >= config.CastTime) EnterPhase(Phase.Attack);
                    break;

                case Phase.Attack:
                    DebugState = current.ToString();
                    RunAttack(dt);
                    break;
            }
        }

        private void EnterPhase(Phase next)
        {
            phase = next;
            phaseTime = 0f;
            spawnedThisAttack = 0;
            spawnTimer = 0f;
        }

        protected override void OnInterrupted()
        {
            // No hitstun (stats); only runs on respawn. Reset the fight.
            EnterPhase(Phase.Intro);
            addCooldownRemaining = meteorCooldownRemaining = crusherCooldownRemaining = 0f;
        }

        // ---------- Attack selection ----------

        /// <summary>Pick an attack: adds if none alive and ready, else alternate Meteors / Crusher. False if none ready.</summary>
        private bool TryChooseAttack(out Attack next)
        {
            next = Attack.AddWave;
            if (AliveAdds == 0 && addCooldownRemaining <= 0f && addPrefab != null) return true;

            bool meteorReady = meteorCooldownRemaining <= 0f;
            bool crusherReady = crusherCooldownRemaining <= 0f && Target != null;
            if (!meteorReady && !crusherReady) return false;

            if (meteorReady && crusherReady) next = lastNonAdd == Attack.Meteors ? Attack.Crusher : Attack.Meteors;
            else next = meteorReady ? Attack.Meteors : Attack.Crusher;
            lastNonAdd = next;
            return true;
        }

        /// <summary>Spawn N things at `interval` (shared by all attacks), then cooldown and back to Gap.</summary>
        private void RunAttack(float dt)
        {
            int total;
            float interval;
            switch (current)
            {
                case Attack.AddWave:
                    total = Mathf.Min(config.AddsPerWave, Mathf.Max(0, config.MaxAliveAdds - AliveAdds + spawnedThisAttack));
                    interval = config.AddLaunchInterval;
                    break;
                case Attack.Meteors:
                    total = config.MeteorCount;
                    interval = config.MeteorSpawnInterval;
                    break;
                default:
                    total = config.CrusherCount;
                    interval = config.CrusherInterval;
                    break;
            }

            spawnTimer -= dt;
            if (spawnedThisAttack < total && spawnTimer <= 0f)
            {
                SpawnOne(current, spawnedThisAttack);
                spawnedThisAttack++;
                spawnTimer = interval;
            }

            if (spawnedThisAttack >= total)
            {
                switch (current)
                {
                    case Attack.AddWave: addCooldownRemaining = config.AddWaveCooldown; break;
                    case Attack.Meteors: meteorCooldownRemaining = config.MeteorCooldown; break;
                    case Attack.Crusher: crusherCooldownRemaining = config.CrusherCooldown; break;
                }
                EnterPhase(Phase.Gap);
            }
        }

        private void SpawnOne(Attack attack, int index)
        {
            switch (attack)
            {
                case Attack.AddWave: LaunchAdd(); break;
                case Attack.Meteors: SpawnMeteor(aimed: index < config.MeteorsAimedAtPlayer); break;
                case Attack.Crusher: SpawnCrusher(); break;
            }
        }

        private void OnBossDied() => ClearFight();

        /// <summary>Remove adds and airborne things (death, switch-off).</summary>
        private void ClearFight()
        {
            foreach (EnemyBase add in adds)
                if (add != null) Destroy(add.gameObject);
            adds.Clear();
            addsInFlight.Clear();
            // Else in-flight things land in the next attempt.
            TransientEffect.DestroyAllFrom(gameObject);
        }

        // ---------- Meteor Rain ----------

        private void SpawnMeteor(bool aimed)
        {
            Vector2 position;
            if (aimed && Target != null)
                position = (Vector2)Target.position + Random.insideUnitCircle * config.MeteorAimScatter;
            else
                position = RandomPointInArena(config.MeteorRadius * 0.5f);

            SpawnStrike(ClampToArena(position, 0.5f), null, new TelegraphedStrike.Settings
            {
                Radius = config.MeteorRadius,
                TrackDuration = 0f,
                LockDuration = config.MeteorWarningTime,
                FallTime = config.MeteorFallTime,
                Damage = config.MeteorDamage,
                KnockbackSpeed = config.MeteorKnockback,
                Hitstop = config.MeteorHitstop,
                Unblockable = config.MeteorsUnblockable,
                HitsAllies = config.MeteorsHitAdds,
                Kind = GroundWarningKind.Meteor,
            });
        }

        // ---------- Crusher ----------

        private void SpawnCrusher()
        {
            if (Target == null) return;
            SpawnStrike(Target.position, Target, new TelegraphedStrike.Settings
            {
                Radius = config.CrusherRadius,
                TrackDuration = config.CrusherTrackDuration,
                TrackSpeed = config.CrusherTrackSpeed,
                LockDuration = config.CrusherLockDuration,
                FallTime = config.CrusherFallTime,
                Damage = config.CrusherDamage,
                KnockbackSpeed = config.CrusherKnockback,
                Hitstop = config.CrusherHitstop,
                Unblockable = config.CrusherUnblockable,
                HitsAllies = config.CrusherHitsAdds,
                Kind = GroundWarningKind.Crusher,
            });
        }

        private void SpawnStrike(Vector2 position, Transform track, TelegraphedStrike.Settings settings)
        {
            settings.Source = gameObject;
            settings.FallingSprite = bodyRenderer != null ? bodyRenderer.sprite : null;
            settings.SpriteMaterial = bodyRenderer != null ? bodyRenderer.sharedMaterial : null;

            var go = new GameObject($"{name}_{current}");
            go.AddComponent<TelegraphedStrike>().Init(position, track, settings);
        }

        // ---------- Immunity ----------

        public HitOutcome Intercept(ref HitInfo hit)
        {
            if (!IsImmune) return HitOutcome.Hit;
            hit.Damage = 0f;
            hit.KnockbackSpeed = 0f;
            if (hit.AttackerTeam == Team.Player) HitStop.Request(config.ImmuneHitstop);
            SafeEvent.Raise(ImmuneHit, this);
            return HitOutcome.Blocked;
        }

        // ---------- Arena helpers ----------

        private Vector2 RandomPointInArena(float margin)
        {
            if (arenaBounds == null) return (Vector2)transform.position + Random.insideUnitCircle * 8f;
            Bounds b = arenaBounds.bounds;
            return new Vector2(Random.Range(b.min.x + margin + 1f, b.max.x - margin - 1f),
                               Random.Range(b.min.y + margin + 1f, b.max.y - margin - 1f));
        }

        /// <summary>Clamp a point inside the arena, off the walls.</summary>
        private Vector2 ClampToArena(Vector2 point, float margin)
        {
            if (arenaBounds == null) return point;
            Bounds b = arenaBounds.bounds;
            return new Vector2(Mathf.Clamp(point.x, b.min.x + 1f + margin, b.max.x - 1f - margin),
                               Mathf.Clamp(point.y, b.min.y + 1f + margin, b.max.y - 1f - margin));
        }

        // No floating label: BossView draws a health bar at the top of the screen.
        public override void DrawGui() { }
    }
}
