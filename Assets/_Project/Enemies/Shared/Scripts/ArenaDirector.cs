using System;
using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Enemies;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GarlicGame.Systems
{
    /// <summary>
    /// One arena fight: waves, then the boss.
    /// Idle -> delay -> each wave: spawn, wait until cleared, pause -> wake boss -> boss dies -> Victory.
    /// Enemies spawn from prefabs at scene spawn points; the boss is in the scene, off until its turn.
    /// </summary>
    public class ArenaDirector : MonoBehaviour, IGuiDrawer
    {
        /// <summary>One enemy type and count in a wave.</summary>
        [Serializable]
        public struct SpawnEntry
        {
            [Tooltip("Enemy prefab to spawn (Prefabs/Enemies).")]
            public GameObject Prefab;
            [Min(1)] public int Count;
        }

        /// <summary>Enemies that must all die before the next wave.</summary>
        [Serializable]
        public class Wave
        {
            [Tooltip("Shown in the on-screen banner.")]
            public string Label = "Wave";
            public SpawnEntry[] Spawns = Array.Empty<SpawnEntry>();
            [Tooltip("Extra delay before this wave, on top of Time Between Waves.")]
            [Min(0f)] public float ExtraDelay;
        }

        [Header("Fight")]
        [SerializeField] private Wave[] waves = Array.Empty<Wave>();

        [Tooltip("Scene boss, off until the last wave is cleared. Optional.")]
        [SerializeField] private GameObject boss;

        [Tooltip("Spawn points, cycled in order, skipping ones near the player.")]
        [SerializeField] private Transform[] spawnPoints = Array.Empty<Transform>();

        [Header("Timing (seconds)")]
        [Tooltip("Pause after the fight starts before the first wave.")]
        [SerializeField, Min(0f)] private float startDelay = 1.5f;
        [Tooltip("Pause between waves (s).")]
        [SerializeField, Min(0f)] private float timeBetweenWaves = 2.5f;
        [Tooltip("Gap between each enemy appearing within one wave.")]
        [SerializeField, Min(0f)] private float spawnStagger = 0.25f;
        [Tooltip("Pause after the last wave before the boss wakes up.")]
        [SerializeField, Min(0f)] private float delayBeforeBoss = 3f;

        [Header("Rules")]
        [Tooltip("Min spawn distance from the player (tiles).")]
        [SerializeField, Min(0f)] private float minSpawnDistanceFromPlayer = 6f;
        [Tooltip("Start on scene play. Off = call StartFight().")]
        [SerializeField] private bool startOnPlay = true;
        [Tooltip("Testing: restart the arena.")]
        [SerializeField] private Key restartKey = Key.R;
        [Tooltip("Story flag raised on victory. Empty = none.")]
        [SerializeField] private string victoryFlag = "Arena_01_Cleared";
        [Tooltip("Victory prompt title. Empty = 'Victory!'.")]
        [SerializeField] private string victoryTitle = "";

        [Header("Debug")]
        [SerializeField] private bool showBanner = true;

        private enum Stage { Idle, Waiting, Fighting, BossIncoming, BossFight, Victory }

        private Stage stage = Stage.Idle;
        private float timer;
        private int waveIndex = -1;
        private int nextSpawnPoint;

        // Current wave's live enemies; empty = cleared.
        private readonly List<EnemyBase> alive = new List<EnemyBase>();
        // Queued spawns for the current wave.
        private readonly List<GameObject> pendingSpawns = new List<GameObject>();
        private Health bossHealth;
        private EnemyBase bossEnemy;

        public bool IsFightOver => stage == Stage.Victory;
        public string VictoryTitle => victoryTitle;

        /// <summary>Any arena won. GameOverScreen shows Victory.</summary>
        public static event Action<ArenaDirector> AnyVictory;

        private void Awake()
        {
            if (boss != null)
            {
                bossHealth = boss.GetComponent<Health>();
                bossEnemy = boss.GetComponent<EnemyBase>();
                boss.SetActive(false); // asleep until the waves are done
            }
        }

        private void Start()
        {
            if (startOnPlay) StartFight();
        }

        private void OnEnable()
        {
            ImmediateGui.Add(this);
            EnemyBase.AnySpawnedFrom += OnEnemySpawned;
        }
        private void OnDisable()
        {
            ImmediateGui.Remove(this);
            EnemyBase.AnySpawnedFrom -= OnEnemySpawned;
        }

        // A wave enemy made another (split): the wave isn't over until it's down too.
        private void OnEnemySpawned(EnemyBase parent, EnemyBase spawned)
        {
            if (alive.Contains(parent) && !alive.Contains(spawned)) alive.Add(spawned);
        }

        /// <summary>Begin (or restart) the fight from wave 1.</summary>
        public void StartFight()
        {
            ClearSpawnedEnemies();
            // Else leftovers from the last attempt land on the new one.
            TransientEffect.DestroyAll();
            waveIndex = -1;
            timer = startDelay;
            stage = Stage.Waiting;
            if (boss != null) boss.SetActive(false);
        }

        private void Update()
        {
            // Testing restart key (new Input System). Not during Game Over / Victory.
            if (DebugTools.Allowed && restartKey != Key.None && Keyboard.current != null && Keyboard.current[restartKey].wasPressedThisFrame &&
                !GameOverScreen.IsShowing)
                StartFight();
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;

            switch (stage)
            {
                case Stage.Waiting: // counting down to the next wave
                    timer -= dt;
                    if (timer <= 0f) BeginNextWave();
                    break;

                case Stage.Fighting:
                    // Trickle in any enemies still queued for this wave.
                    if (pendingSpawns.Count > 0)
                    {
                        timer -= dt;
                        if (timer <= 0f)
                        {
                            SpawnOne(pendingSpawns[0]);
                            pendingSpawns.RemoveAt(0);
                            timer = spawnStagger;
                        }
                    }

                    PruneDead();
                    if (pendingSpawns.Count == 0 && alive.Count == 0)
                    {
                        bool lastWave = waveIndex >= waves.Length - 1;
                        stage = lastWave ? Stage.BossIncoming : Stage.Waiting;
                        timer = lastWave ? delayBeforeBoss : timeBetweenWaves;
                        if (lastWave && boss == null) Win(); // no boss assigned: the waves were the fight
                    }
                    break;

                case Stage.BossIncoming:
                    timer -= dt;
                    if (timer <= 0f)
                    {
                        if (boss == null) { Win(); break; }
                        boss.SetActive(true);
                        // Restarted fight gets a fresh boss.
                        if (bossEnemy != null) bossEnemy.Revive();
                        stage = Stage.BossFight;
                    }
                    break;

                case Stage.BossFight:
                    if (bossHealth != null && bossHealth.IsDead)
                    {
                        Win();
                        // Off so its respawn timer can't revive it mid-victory.
                        boss.SetActive(false);
                    }
                    break;
            }
        }

        private void Win()
        {
            stage = Stage.Victory;
            if (!string.IsNullOrEmpty(victoryFlag)) GameSession.Instance.SetFlag(victoryFlag);
            SafeEvent.Raise(AnyVictory, this, this);
        }

        private void BeginNextWave()
        {
            waveIndex++;
            if (waveIndex >= waves.Length)
            {
                if (boss != null) { stage = Stage.BossIncoming; timer = delayBeforeBoss; }
                else Win();
                return;
            }

            Wave wave = waves[waveIndex];
            pendingSpawns.Clear();
            foreach (SpawnEntry entry in wave.Spawns)
            {
                if (entry.Prefab == null) continue;
                for (int i = 0; i < Mathf.Max(1, entry.Count); i++) pendingSpawns.Add(entry.Prefab);
            }

            stage = Stage.Fighting;
            timer = wave.ExtraDelay; // first enemy appears after this
        }

        private void SpawnOne(GameObject prefab)
        {
            Vector2 point = PickSpawnPoint();
            GameObject spawned = Instantiate(prefab, point, Quaternion.identity);
            spawned.SetActive(true);
            if (spawned.TryGetComponent(out EnemyBase enemy)) alive.Add(enemy);
        }

        /// <summary>Next spawn point, skipping ones near the player.</summary>
        private Vector2 PickSpawnPoint()
        {
            if (spawnPoints.Length == 0) return transform.position;

            for (int attempt = 0; attempt < spawnPoints.Length; attempt++)
            {
                Transform point = spawnPoints[nextSpawnPoint];
                nextSpawnPoint = (nextSpawnPoint + 1) % spawnPoints.Length;
                if (point == null) continue;
                if (FarFromEveryPlayer(point.position)) return point.position;
            }
            // All too close: use the next anyway.
            Transform fallback = spawnPoints[nextSpawnPoint];
            return fallback != null ? (Vector2)fallback.position : (Vector2)transform.position;
        }

        private void PruneDead()
        {
            for (int i = alive.Count - 1; i >= 0; i--)
            {
                EnemyBase enemy = alive[i];
                if (enemy == null) { alive.RemoveAt(i); continue; }
                if (enemy.IsDead)
                {
                    Destroy(enemy.gameObject, 0.5f); // dead enemies are already hidden by EnemyBase
                    alive.RemoveAt(i);
                }
            }
        }

        private void ClearSpawnedEnemies()
        {
            foreach (EnemyBase enemy in alive)
                if (enemy != null) Destroy(enemy.gameObject);
            alive.Clear();
            pendingSpawns.Clear();
        }

        public void DrawGui()
        {
            if (!showBanner) return;

            string text = stage switch
            {
                Stage.Waiting => waveIndex < 0 ? "Get ready..." : "Wave cleared",
                Stage.Fighting => $"{CurrentWaveLabel}   ({waveIndex + 1}/{waves.Length})   enemies left: {alive.Count + pendingSpawns.Count}",
                Stage.BossIncoming => "Something big is waking up...",
                Stage.BossFight => "",   // the boss draws its own health bar
                Stage.Victory => $"VICTORY   (press {restartKey} to restart)",
                _ => "",
            };
            if (text.Length == 0) return;

            Rect screen = DebugGUI.ScreenArea;
            GUI.Label(new Rect(screen.x, screen.y + 44f, screen.width, 24f), text, DebugGUI.CenteredLabel);
        }

        private string CurrentWaveLabel =>
            waveIndex >= 0 && waveIndex < waves.Length ? waves[waveIndex].Label : "Wave";

        private void OnDrawGizmos()
        {
            // Draw spawn points and their min-distance radius.
            Gizmos.color = new Color(0.3f, 1f, 0.5f, 0.8f);
            foreach (Transform point in spawnPoints)
            {
                if (point == null) continue;
                Gizmos.DrawWireSphere(point.position, 0.4f);
                Gizmos.DrawLine(transform.position, point.position);
            }
        }
        /// <summary>No player within Min Spawn Distance From Player of `point`.</summary>
        private bool FarFromEveryPlayer(Vector2 point)
        {
            IReadOnlyList<CombatTarget> players = CombatTarget.Players; // index loop: no enumerator garbage
            for (int i = 0; i < players.Count; i++)
                if (Vector2.Distance(point, players[i].transform.position) < minSpawnDistanceFromPlayer) return false;
            return true;
        }
    }
}
