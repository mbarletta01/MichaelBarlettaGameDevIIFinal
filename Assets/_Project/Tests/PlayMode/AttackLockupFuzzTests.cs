using System.Collections;
using System.Collections.Generic;
using System.Text;
using GarlicGame.Combat;
using GarlicGame.Player;
using GarlicGame.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace GarlicGame.Tests
{
    /// <summary>
    /// Hunts the "X stopped attacking" playtest bug. Plays the tutorial room on a pretend gamepad: random skills, dodges,
    /// guards, attacks, interacts, while the enemies hit back. Every few actions: let go, wait for Normal, tap X.
    /// An attack must start. Fails with the seed, the last inputs, the recent log and live values when it doesn't,
    /// or when a safety net (watchdog, attack resync) fires. Actions: .Actions.cs. Run: GarlicGame > Run Play Mode Tests.
    /// </summary>
    public partial class AttackLockupFuzzTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Rooms/Playtest/PT_01_Tutorial.unity";
        private const float PlaySeconds = 300f;    // real s of mashing
        private const int ActionsPerProbe = 5;
        private const int FixedSeed = 0;           // 0 = new seed each run; set to a failure's seed to replay it

        private FuzzPad pad;
        private System.Random random;
        private int seed;
        private PlayerStateController state;
        private PlayerAttack attack;
        private string safetyNetFired;             // first watchdog / resync warning seen
        private readonly List<string> history = new List<string>();

        // Explicit: 5 minutes, so only its own menu runs it (GarlicGame > Run Lockup Fuzz).
        [UnityTest, Explicit, Timeout(600000)]
        public IEnumerator RandomPlay_XAlwaysStartsAnAttack()
        {
            yield return LoadRoom();
            float end = Time.realtimeSinceStartup + PlaySeconds;
            int probes = 0;
            while (Time.realtimeSinceStartup < end)
            {
                for (int i = 0; i < ActionsPerProbe; i++)
                {
                    yield return RandomAction();
                    if (safetyNetFired != null) Assert.Fail(Report($"Safety net fired: {safetyNetFired}"));
                }
                string failure = null;
                yield return Probe(f => failure = f);
                if (failure != null) Assert.Fail(Report(failure));
                probes++;
            }
            Debug.Log($"[Fuzz] seed {seed}: {probes} X checks passed, {history.Count} recent actions, no lockup.");
        }

        // ---------- Setup ----------

        private IEnumerator LoadRoom()
        {
            Application.runInBackground = true; // keep playing while the Editor isn't focused
            seed = FixedSeed != 0 ? FixedSeed : System.Environment.TickCount;
            random = new System.Random(seed);
            Application.logMessageReceived += WatchForSafetyNets;
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            float giveUp = Time.realtimeSinceStartup + 10f;
            while (CombatTarget.Lead == null && Time.realtimeSinceStartup < giveUp) yield return null;
            Assert.IsNotNull(CombatTarget.Lead, "No player in " + ScenePath);
            state = CombatTarget.Lead.GetComponent<PlayerStateController>();
            attack = CombatTarget.Lead.GetComponent<PlayerAttack>();
            pad = new FuzzPad();
            for (int i = 0; i < 10; i++) yield return null; // let Start run everywhere
            Debug.Log($"[Fuzz] seed {seed}: mashing {ScenePath} for {PlaySeconds:0}s");
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= WatchForSafetyNets;
            pad?.Remove();
            pad = null;
        }

        private void WatchForSafetyNets(string message, string stackTrace, LogType type)
        {
            if (safetyNetFired != null || type != LogType.Warning) return;
            if (message.Contains("WATCHDOG") || message.Contains("Attack was still")) safetyNetFired = message;
        }

        // ---------- The check ----------

        /// <summary>Hands off, back to Normal, tap X: the attack must start. A hit during the tap = try again.</summary>
        private IEnumerator Probe(System.Action<string> fail)
        {
            for (int attempt = 0; attempt < 3; attempt++)
            {
                pad.ReleaseAll();
                yield return WaitForCalm(fail);
                if (state.Current != PlayerState.Normal) yield break; // WaitForCalm reported it

                bool started = false, interrupted = false;
                void Watch(PlayerState from, PlayerState to)
                {
                    if (to == PlayerState.Attacking || to == PlayerState.HeavyCharging) started = true;
                    else if (to == PlayerState.Hitstun) interrupted = true;
                }
                state.StateChanged += Watch;
                yield return Tap(GamepadButton.West);
                yield return WaitReal(0.6f);
                state.StateChanged -= Watch;

                if (started) yield break;
                if (!interrupted)
                {
                    fail("Tapped X in Normal and no attack started");
                    yield break;
                }
                Note("probe hit mid-tap, retrying");
            }
        }

        /// <summary>Wait for Normal with no menu and no borrowed button. Talking: keep pressing Y to finish.</summary>
        private IEnumerator WaitForCalm(System.Action<string> fail)
        {
            float giveUp = Time.realtimeSinceStartup + 5f;
            while (Time.realtimeSinceStartup < giveUp)
            {
                KeepEveryoneAlive();
                bool menuOpen = UIRoot.Current != null && UIRoot.Current.AnyOpen;
                if (state.Current == PlayerState.Normal && !menuOpen && !state.AttackButtonBorrowed)
                {
                    yield return WaitReal(0.2f);
                    if (state.Current == PlayerState.Normal) yield break;
                }
                if (state.Current == PlayerState.Interacting) yield return Tap(GamepadButton.North);
                yield return WaitReal(0.25f);
            }
            fail($"Never got back to Normal: stuck in {state.Current} for 5 s with no buttons held");
        }

        // ---------- Report ----------

        private string Report(string failure)
        {
            var text = new StringBuilder();
            text.AppendLine($"[Fuzz] LOCKUP: {failure}");
            text.AppendLine($"seed {seed} (set FixedSeed to replay)   time scale {Time.timeScale:0.00}   paused {HitStop.IsPaused}" +
                            $"   menu open {UIRoot.Current != null && UIRoot.Current.AnyOpen}");
            text.AppendLine("--- live values (F1) ---");
            foreach (IDebugInfo info in CombatTarget.Lead.GetComponents<IDebugInfo>())
            {
                text.AppendLine($"[{info.DebugTitle}]");
                info.AppendDebugInfo(text);
            }
            text.AppendLine("--- last inputs ---");
            foreach (string line in history) text.AppendLine(line);
            text.AppendLine("--- recent log ---");
            IReadOnlyList<string> log = GameLog.RecentLines;
            for (int i = Mathf.Max(0, log.Count - 40); i < log.Count; i++) text.AppendLine(log[i]);
            return text.ToString();
        }

        private void Note(string what)
        {
            history.Add($"{Time.time:0.00}s [{state.Current}] {what}");
            if (history.Count > 40) history.RemoveAt(0);
        }

        private static IEnumerator WaitReal(float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until) yield return null;
        }
    }
}
