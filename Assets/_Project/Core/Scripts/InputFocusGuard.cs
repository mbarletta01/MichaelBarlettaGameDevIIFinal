using System;
using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GarlicGame.Systems
{
    /// <summary>
    /// Stops buttons getting stuck "held" when the release never arrives.
    /// Seen in playtest: holding X (heavy charge) on a DualSense, then fullscreening the editor. Unity reset the pad on
    /// focus loss, the release was lost, Attack stayed down: the charge hung, then X was dead until a mouse click.
    /// - Window loses or gets focus back: every held button counts as let go. In the Editor this also fires when
    ///   clicking between panels (Game view, Inspector...): same rule.
    /// - A device drops out, is switched off, or comes back: buttons it was holding are let go.
    /// Logged (State). Installs itself; nothing to place in scenes.
    /// </summary>
    public static class InputFocusGuard
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Install()
        {
            // Unsubscribe first: statics survive Play mode without a domain reload.
            Application.focusChanged -= OnFocusChanged;
            Application.focusChanged += OnFocusChanged;
            InputSystem.onDeviceChange -= OnDeviceChange;
            InputSystem.onDeviceChange += OnDeviceChange;
        }

        private static void OnFocusChanged(bool focused) =>
            LetGo(focused ? "window got focus back" : "window lost focus", _ => true);

        private static void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            bool dropsOrReturns = change == InputDeviceChange.Removed || change == InputDeviceChange.Disconnected ||
                                  change == InputDeviceChange.Disabled || change == InputDeviceChange.Reconnected ||
                                  change == InputDeviceChange.Enabled || change == InputDeviceChange.HardReset ||
                                  change == InputDeviceChange.SoftReset;
            if (dropsOrReturns) LetGo($"{device.displayName} {change}", action => HeldBy(action, device));
        }

        /// <summary>Let go of every held button now. Returns how many.</summary>
        public static int LetGoOfAll(string why) => LetGo(why, _ => true);

        private static int LetGo(string why, Func<InputAction, bool> shouldLetGo)
        {
            var letGo = new List<string>();
            foreach (InputAction action in InputSystem.ListEnabledActions())
            {
                // Buttons only: sticks and the pointer re-read themselves on the next change.
                if (action.type != InputActionType.Button) continue;
                bool held = action.phase == InputActionPhase.Started || action.phase == InputActionPhase.Performed;
                if (!held || !shouldLetGo(action)) continue;
                action.Reset(); // back to waiting, still enabled: the next real press counts
                letGo.Add(action.name);
            }
            if (letGo.Count > 0) GameLog.Write(LogCategory.State, $"Input: {why}: let go of {string.Join(", ", letGo)}");
            return letGo.Count;
        }

        // Driven by this device, or by a device that's gone / switched off.
        private static bool HeldBy(InputAction action, InputDevice device)
        {
            InputControl control = action.activeControl;
            return control == null || control.device == device || !control.device.added || !control.device.enabled;
        }
    }
}
