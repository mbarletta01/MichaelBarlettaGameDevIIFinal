using System.Collections;
using GarlicGame.Combat;
using GarlicGame.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace GarlicGame.Tests
{
    /// <summary>
    /// Playtest bug: making the window fullscreen while holding X left X dead. Losing focus makes the Input System
    /// reset and switch off the gamepad. This does the same mid-press, then checks a fresh tap still attacks.
    /// </summary>
    public class FocusLossTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Dev/Gym_Weapons.unity";

        private FuzzPad pad;
        private PlayerStateController state;
        private string safetyNetFired;

        // Seconds X is held before focus is lost: just pressed, deciding tap-or-hold, charging, fully charged.
        private static readonly float[] HoldTimes = { 0.02f, 0.12f, 0.5f, 1.5f };

        [UnityTest, Timeout(120000)]
        public IEnumerator FocusLostWhileHoldingX_XStillAttacksAfter([ValueSource(nameof(HoldTimes))] float holdSeconds)
        {
            yield return LoadRoom();

            pad.Set(GamepadButton.West, true);
            yield return WaitReal(holdSeconds);
            PlayerState before = state.Current;
            yield return LoseFocus(pad.Device, seconds: 0.3f);
            pad.ReleaseAll(); // thumb comes off while the game wasn't looking
            yield return WaitReal(1.5f);

            bool started = false;
            void Watch(PlayerState from, PlayerState to) =>
                started |= to == PlayerState.Attacking || to == PlayerState.HeavyCharging;
            state.StateChanged += Watch;
            pad.Set(GamepadButton.West, true);
            yield return null;
            yield return null;
            pad.Set(GamepadButton.West, false);
            yield return WaitReal(0.6f);
            state.StateChanged -= Watch;

            Assert.IsNull(safetyNetFired, $"Held X {holdSeconds}s ({before}), lost focus: safety net fired: {safetyNetFired}");
            Assert.IsTrue(started, $"Held X {holdSeconds}s ({before}), lost focus: a new tap didn't attack. " +
                                   $"Now {state.Current}. {AttackValues()}");
        }

        /// <summary>The fix (InputFocusGuard): a focus change lets go of held buttons, so a hung charge ends and X works.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator FocusGuardLetsGo_ChargeEnds_XStillAttacks()
        {
            yield return LoadRoom();
            pad.Set(GamepadButton.West, true);
            yield return WaitReal(1f);
            Assert.AreEqual(PlayerState.HeavyCharging, state.Current, "setup: holding X should charge the heavy");

            int letGo = GarlicGame.Systems.InputFocusGuard.LetGoOfAll("test: window lost focus");
            yield return WaitReal(1.5f); // heavy fires, swing ends
            pad.ReleaseAll();
            yield return WaitReal(0.3f);
            Assert.Greater(letGo, 0, "the held Attack button should have been let go");
            Assert.AreNotEqual(PlayerState.HeavyCharging, state.Current, "charge should end once X is let go");

            bool started = false;
            void Watch(PlayerState from, PlayerState to) =>
                started |= to == PlayerState.Attacking || to == PlayerState.HeavyCharging;
            state.StateChanged += Watch;
            pad.Set(GamepadButton.West, true);
            yield return null;
            yield return null;
            pad.Set(GamepadButton.West, false);
            yield return WaitReal(0.6f);
            state.StateChanged -= Watch;
            Assert.IsTrue(started, $"after the guard let go, a new tap didn't attack. Now {state.Current}. {AttackValues()}");
        }

        /// <summary>What the Input System does on focus loss (Background Behavior: reset and disable), then back.</summary>
        private static IEnumerator LoseFocus(InputDevice device, float seconds)
        {
            InputSystem.ResetDevice(device);
            InputSystem.DisableDevice(device);
            yield return WaitReal(seconds);
            InputSystem.EnableDevice(device);
            yield return null;
        }

        private IEnumerator LoadRoom()
        {
            Application.runInBackground = true;
            Application.logMessageReceived += WatchForSafetyNets;
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            float giveUp = Time.realtimeSinceStartup + 10f;
            while (CombatTarget.Lead == null && Time.realtimeSinceStartup < giveUp) yield return null;
            Assert.IsNotNull(CombatTarget.Lead, "No player in " + ScenePath);
            state = CombatTarget.Lead.GetComponent<PlayerStateController>();
            pad = new FuzzPad();
            for (int i = 0; i < 10; i++) yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= WatchForSafetyNets;
            pad?.Remove();
            pad = null;
            safetyNetFired = null;
        }

        private void WatchForSafetyNets(string message, string stackTrace, LogType type)
        {
            if (safetyNetFired == null && type == LogType.Warning &&
                (message.Contains("WATCHDOG") || message.Contains("Attack was still")))
                safetyNetFired = message;
        }

        private static string AttackValues()
        {
            var text = new System.Text.StringBuilder();
            foreach (IDebugInfo info in CombatTarget.Lead.GetComponents<IDebugInfo>())
            {
                if (info.DebugTitle != "Player attack" && info.DebugTitle != "Player state") continue;
                info.AppendDebugInfo(text);
            }
            return text.ToString();
        }

        private static IEnumerator WaitReal(float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until) yield return null;
        }
    }
}
