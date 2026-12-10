using System;
using System.Collections.Generic;
using System.Text;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Enemies;
using GarlicGame.Systems;
using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>
    /// A room's fight: enemies under this object, and a signal that's on once they're all down. Point a Gate at it.
    /// Use: place the prefab, size its trigger, parent the enemies to it.
    /// Starts on entering the trigger or any enemy noticing the player. Ambush: hidden, then appear one by one.
    /// Waves: EncounterWave children hold later waves (rules: WaveSchedule). Enemies straight under this = the first wave.
    /// Remembered: cleared rooms stay cleared. Retry reloads the room uncleared.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class RoomEncounter : WorldSignal
    {
        [Tooltip("Hide enemies until the fight, then bring them in one by one.")]
        [SerializeField] private bool ambush;
        [Tooltip("Ambush and later waves: seconds between each enemy appearing.")]
        [SerializeField, Min(0f)] private float ambushStagger = 0.3f;
        [Tooltip("Last enemy down to cleared (s). Short pause = reads as a reward.")]
        [SerializeField, Min(0f)] private float clearDelay = 0.8f;
        [Tooltip("Story flag raised when cleared. Empty = none.")]
        [SerializeField] private string clearedFlag = "";

        /// <summary>The fight's last enemy just went down (same frame): (encounter, where it fell). Feedback only.</summary>
        public static event Action<RoomEncounter, Vector2> AnyLastEnemyDown;

        // Domain reload may be off: forget old listeners each Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetListeners() => AnyLastEnemyDown = null;

        private readonly List<EnemyBase> enemies = new List<EnemyBase>();
        private bool deathToCheck;      // one of ours died this frame: look in LateUpdate (after splits join)
        private Vector2 lastDeathAt;
        private bool lastDownAnnounced; // once per fight
        private readonly HashSet<EnemyBase> down = new HashSet<EnemyBase>(); // seen dead once = down for good
        private readonly EncounterProgress progress = new EncounterProgress();
        private readonly List<List<EnemyBase>> waveEnemies = new List<List<EnemyBase>>(); // [0] = straight under this
        private WaveSchedule schedule;
        private readonly Queue<EnemyBase> toReveal = new Queue<EnemyBase>();
        private float nextRevealAt;

        public EncounterStage Stage => progress.Stage;
        public int EnemiesLeft => progress.Left;
        public int WaveCount => schedule != null ? schedule.Count : 1;
        public int WavesStarted => schedule != null ? schedule.Started : 0;

        protected override string OnWord => "cleared";
        protected override string OffWord => "not cleared";

        protected override void Awake()
        {
            // Gather first: restoring a cleared room hides them.
            GetComponentsInChildren(true, enemies);
            BuildWaves();
            WarnAboutRespawners();
            base.Awake();
            if (IsOn) return;

            GetComponent<Collider2D>().isTrigger = true; // the fight area, not a wall
            for (int w = 0; w < waveEnemies.Count; w++)
                if (w > 0 || ambush)
                    foreach (EnemyBase enemy in waveEnemies[w]) enemy.gameObject.SetActive(false); // until their turn
        }

        // Wave 0 = enemies not under an EncounterWave; then each EncounterWave in hierarchy order.
        private void BuildWaves()
        {
            var markers = new List<EncounterWave>(GetComponentsInChildren<EncounterWave>(true));
            var plan = new List<WaveSchedule.Wave>();
            waveEnemies.Add(new List<EnemyBase>());
            plan.Add(new WaveSchedule.Wave());
            foreach (EncounterWave marker in markers)
            {
                waveEnemies.Add(new List<EnemyBase>());
                plan.Add(new WaveSchedule.Wave { StartWhenLeft = marker.StartWhenLeft, Delay = marker.Delay });
            }
            foreach (EnemyBase enemy in enemies)
            {
                EncounterWave marker = enemy.GetComponentInParent<EncounterWave>(true);
                waveEnemies[marker != null ? markers.IndexOf(marker) + 1 : 0].Add(enemy);
            }
            for (int w = 0; w < plan.Count; w++) plan[w] = new WaveSchedule.Wave
                { Size = waveEnemies[w].Count, StartWhenLeft = plan[w].StartWhenLeft, Delay = plan[w].Delay };
            schedule = new WaveSchedule(plan);
        }

        protected override void OnRestored(bool on)
        {
            if (!on) return;
            progress.MarkCleared();
            foreach (EnemyBase enemy in enemies) enemy.gameObject.SetActive(false); // beaten earlier: stay beaten
        }

        // Override, not hide: the base registers this signal (world state, debug list).
        protected override void OnEnable()
        {
            base.OnEnable();
            EnemyBase.AnySpawnedFrom += OnEnemySpawned;
            Health.AnyDied += OnAnyDied;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            EnemyBase.AnySpawnedFrom -= OnEnemySpawned;
            Health.AnyDied -= OnAnyDied;
        }

        // One of ours made another (split): it joins this fight.
        private void OnEnemySpawned(EnemyBase parent, EnemyBase spawned)
        {
            if (!enemies.Contains(parent) || enemies.Contains(spawned)) return;
            enemies.Add(spawned);
            progress.AddEnemies(1);
            schedule.AddToStarted(1);
            GameLog.Write(LogCategory.World, $"{name}: {parent.name} made {spawned.name}; {progress.Left} enemies left", this);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (progress.Stage != EncounterStage.Waiting) return;
            if (other.attachedRigidbody == null) return;
            if (CombatTarget.IsPlayer(other.attachedRigidbody.gameObject)) Begin("a player walked in");
        }

        private void FixedUpdate()
        {
            switch (progress.Stage)
            {
                case EncounterStage.Waiting:
                    if (!ambush && AnyEnemyNoticedPlayer()) Begin("an enemy noticed the player");
                    break;
                case EncounterStage.Fighting:
                    int down = CountDown();
                    int wave = schedule.Tick(down, Time.fixedDeltaTime);
                    if (wave >= 0) StartWave(wave);
                    RevealNext();
                    progress.SetDefeated(down, clearDelay);
                    break;
            }

            if (progress.Tick(Time.fixedDeltaTime))
            {
                if (!string.IsNullOrEmpty(clearedFlag)) GameSession.Instance.SetFlag(clearedFlag);
                SetOn(true, $"all {progress.Total} enemies down");
            }
        }

        private void OnAnyDied(Health health)
        {
            if (progress.Stage == EncounterStage.Waiting) return;
            if (!health.TryGetComponent(out EnemyBase enemy) || !enemies.Contains(enemy)) return; // not ours (boss adds)
            deathToCheck = true;
            lastDeathAt = health.transform.position;
        }

        // Same frame as the death, after its handlers: a splitter's halves have joined by now.
        private void LateUpdate()
        {
            if (!deathToCheck) return;
            deathToCheck = false;
            // Any started stage: this frame's FixedUpdate may already have moved the fight on to Clearing.
            if (lastDownAnnounced || progress.Stage == EncounterStage.Waiting || CountDown() < progress.Total) return;
            lastDownAnnounced = true;
            GameLog.Write(LogCategory.World, $"{name}: last enemy down ({progress.Total} total)", this);
            SafeEvent.Raise(AnyLastEnemyDown, this, lastDeathAt, this);
        }

        private void Begin(string why)
        {
            progress.Begin(enemies.Count, clearDelay);
            lastDownAnnounced = false;
            nextRevealAt = Time.time;
            GameLog.Write(LogCategory.World, $"{name} started ({why}): {enemies.Count} enemies" +
                (schedule.Count > 1 ? $" in {schedule.Count} waves" : "") +
                (ambush ? $", ambush, one every {ambushStagger:0.##}s" : ""), this);
            int first = schedule.Begin();
            if (first >= 0 && ambush) StartWave(first);
        }

        private void StartWave(int wave)
        {
            foreach (EnemyBase enemy in waveEnemies[wave]) toReveal.Enqueue(enemy);
            if (wave > 0)
                GameLog.Write(LogCategory.World, $"{name}: wave {wave + 1} of {schedule.Count} coming in " +
                                                 $"({waveEnemies[wave].Count} enemies)", this);
        }

        // Hidden enemies appear one at a time.
        private void RevealNext()
        {
            if (toReveal.Count == 0 || Time.time < nextRevealAt) return;
            EnemyBase enemy = toReveal.Dequeue();
            if (enemy != null) enemy.gameObject.SetActive(true);
            nextRevealAt = Time.time + ambushStagger;
        }

        /// <summary>Enemies dead or gone. Hidden ambushers aren't down.</summary>
        private int CountDown()
        {
            foreach (EnemyBase enemy in enemies)
                if (enemy == null || (enemy.gameObject.activeInHierarchy && enemy.IsDead)) down.Add(enemy);
            return down.Count;
        }

        private bool AnyEnemyNoticedPlayer()
        {
            foreach (EnemyBase enemy in enemies)
                if (enemy != null && enemy.HasNoticedTarget) return true;
            return false;
        }

        // Respawning gym enemies count as down on first death.
        private void WarnAboutRespawners()
        {
            foreach (EnemyBase enemy in enemies)
                if (enemy.RespawnsAfterDeath)
                    Debug.LogWarning($"{name}: {enemy.name} respawns after dying (Respawn Delay). It counts as down " +
                                     "the first time it dies; set Respawn Delay to -1 for a real room.", enemy);
        }

        public override void AppendDebugInfo(StringBuilder into)
        {
            base.AppendDebugInfo(into);
            into.Append("fight: ").Append(progress.Stage).Append("   enemies down ").Append(progress.Defeated)
                .Append('/').Append(progress.Stage == EncounterStage.Waiting ? enemies.Count : progress.Total)
                .AppendLine(ambush ? "   (ambush)" : "");
            if (schedule != null && schedule.Count > 1)
                into.Append("waves: ").Append(schedule.Started).Append('/').Append(schedule.Count)
                    .AppendLine(schedule.NextIn >= 0f ? $"   next in {schedule.NextIn:0.0}s" : "");
        }

        private void OnDrawGizmos()
        {
            // The fight area, and a line to each enemy that belongs to it.
            Gizmos.color = new Color(1f, 0.4f, 0.3f, 0.8f);
            if (TryGetComponent(out BoxCollider2D box))
                Gizmos.DrawWireCube(box.bounds.center, box.bounds.size);
            foreach (EnemyBase enemy in GetComponentsInChildren<EnemyBase>(true))
                Gizmos.DrawLine(transform.position, enemy.transform.position);
        }
    }
}
