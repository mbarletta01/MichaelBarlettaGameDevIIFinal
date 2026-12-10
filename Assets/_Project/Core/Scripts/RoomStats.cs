using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Enemies;
using GarlicGame.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GarlicGame.Systems
{
    /// <summary>
    /// Playtest log: one summary line per room on leaving it (State): game time, real time (menus included),
    /// hits and damage taken, light / heavy / skill use, kills. All players. Self-creating; listens only.
    /// Rooms without a player (menus) aren't summed up.
    /// </summary>
    public class RoomStats : MonoBehaviour
    {
        private static RoomStats instance;

        private readonly RoomTally tally = new RoomTally();
        private float startGame, startReal;
        private bool tracking;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (instance != null) return;
            var go = new GameObject("[RoomStats]");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<RoomStats>();
            instance.Begin(SceneManager.GetActiveScene().name); // the first room never fires sceneLoaded for us
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
            Health.AnyDamaged += OnDamaged;
            EnemyBase.AnyDefeated += OnDefeated;
            PlayerAttack.AnyLightStarted += OnLight;
            PlayerAttack.AnyHeavyReleased += OnHeavy;
            PlayerWindUpSkill.AnyLaunched += OnSkill;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            Health.AnyDamaged -= OnDamaged;
            EnemyBase.AnyDefeated -= OnDefeated;
            PlayerAttack.AnyLightStarted -= OnLight;
            PlayerAttack.AnyHeavyReleased -= OnHeavy;
            PlayerWindUpSkill.AnyLaunched -= OnSkill;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single) Begin(scene.name);
        }

        private void OnSceneUnloaded(Scene scene)
        {
            if (scene.name == tally.Room) End("left");
        }

        private void OnApplicationQuit() => End("quit");

        private void Begin(string room)
        {
            tally.Reset(room);
            startGame = Time.time;
            startReal = Time.realtimeSinceStartup;
            tracking = CombatTarget.Lead != null; // menus have no player
        }

        private void End(string reason)
        {
            if (!tracking) return;
            tracking = false;
            GameLog.Write(LogCategory.State,
                tally.Summary(Time.time - startGame, Time.realtimeSinceStartup - startReal, reason), this);
        }

        private void OnDamaged(Health health, float amount, HitInfo hit)
        {
            if (!tracking || health.GetComponent<CombatTarget>() == null) return; // players only
            tally.DamageTaken += amount;
            if (!hit.IsDamageOverTime) tally.HitsTaken++;
        }

        private void OnDefeated(EnemyConfigBase enemy) { if (tracking) tally.Kills++; }
        private void OnLight(PlayerAttack attack, int step, int count) { if (tracking) tally.Lights++; }
        private void OnHeavy(PlayerAttack attack, float power) { if (tracking) tally.Heavies++; }
        private void OnSkill(PlayerWindUpSkill skill) { if (tracking) tally.Skills++; }
    }
}
