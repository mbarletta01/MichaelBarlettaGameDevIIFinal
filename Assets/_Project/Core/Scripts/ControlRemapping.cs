using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GarlicGame.Systems
{
    /// <summary>
    /// Button remapping (Options > Controls) via Input System rebinding. Overrides saved as JSON in PlayerPrefs;
    /// the asset is never changed. Reset restores the asset's bindings.
    /// Keyboard / mouse and gamepad are separate. Taken keys swap. Escape / View cancels; 10 s timeout.
    /// </summary>
    public static class ControlRemapping
    {
        private const string PrefsKey = "Options.Bindings";

        /// <summary>One remappable button: action, binding, menu label.</summary>
        public struct Slot
        {
            public InputAction Action;
            public int BindingIndex;
            public string Label;
            public bool Gamepad;
            public string Shows => Action.GetBindingDisplayString(BindingIndex);
        }

        // Remappable buttons, menu order, player-facing names.
        private static readonly (string action, string label)[] Remappable =
        {
            ("Player/Move", "Move"), ("Player/Attack", "Attack"), ("Player/Dodge", "Dodge"), ("Player/Guard", "Guard"),
            ("Player/Interact", "Interact"), ("Player/Skill2", "Ricochet"), ("Player/Skill3", "Ability slot 1"),
            ("Player/Skill4", "Ability slot 2"), ("Player/Consumable", "Consumable"),
        };

        // Bump when the shipped gamepad layout changes: old saved gamepad remaps are cleared once.
        //   2: 2026-11-18 HUD revamp (slots on B / Y, guard RB, consumable RT).
        public const int BindingsVersion = 2;
        private const string VersionKey = "Options.BindingsVersion";

        // Cancel: Escape (keyboard), View / Share / Minus (gamepad).
        private const string KeyboardCancel = "<Keyboard>/escape";
        private const string GamepadCancel = "<Gamepad>/select";

        // Auto-cancel timeout (menu timing).
        private const float WaitSeconds = 10f;

        private static InputActionRebindingExtensions.RebindingOperation operation;
        private static Slot waitingFor;
        private static string previousPath; // previous binding, given to a colliding slot

        // Domain reload may be off: Play stopped mid-rebind would leave IsRebinding stuck on.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            try { operation?.Dispose(); }
            catch (System.Exception) { /* already torn down with the old Play */ }
            operation = null;
            waitingFor = default;
            previousPath = null;
        }

        /// <summary>Waiting for the new button.</summary>
        public static bool IsRebinding => operation != null;
        public static string WaitingForLabel => IsRebinding ? waitingFor.Label : "";
        /// <summary>Cancel button for the menu hint.</summary>
        public static string CancelHint => IsRebinding && waitingFor.Gamepad ? "View / Share / Minus" : "Esc";

        /// <summary>Remappable buttons for one device kind.</summary>
        public static List<Slot> Slots(bool gamepad)
        {
            var slots = new List<Slot>();
            InputActionAsset actions = InputSystem.actions;
            if (actions == null) return slots;
            foreach ((string name, string label) in Remappable)
            {
                InputAction action = actions.FindAction(name);
                if (action == null) continue;
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    InputBinding b = action.bindings[i];
                    if (b.isComposite) continue; // its parts are listed instead (Move up / down / left / right)
                    string path = b.effectivePath ?? "";
                    bool isPad = path.StartsWith("<Gamepad>");
                    bool isKeysOrMouse = path.StartsWith("<Keyboard>") || path.StartsWith("<Mouse>");
                    if (gamepad ? !isPad : !isKeysOrMouse) continue;
                    if (path.EndsWith("/position") || path.EndsWith("/delta")) continue; // pointer aiming isn't a button
                    slots.Add(new Slot
                    {
                        Action = action,
                        BindingIndex = i,
                        Gamepad = gamepad,
                        Label = b.isPartOfComposite ? $"{label} {b.name}" : label,
                    });
                }
            }
            return slots;
        }

        /// <summary>Wait for the next button and bind it to `slot`.</summary>
        public static void StartRebind(Slot slot)
        {
            if (IsRebinding) return;
            waitingFor = slot;
            previousPath = slot.Action.bindings[slot.BindingIndex].effectivePath;
            slot.Action.Disable(); // an action can't be rebound while it's listening
            operation = slot.Action.PerformInteractiveRebinding(slot.BindingIndex)
                .WithCancelingThrough(slot.Gamepad ? GamepadCancel : KeyboardCancel)
                .WithTimeout(WaitSeconds)
                .WithControlsExcluding("<Mouse>/position")
                .WithControlsExcluding("<Mouse>/delta")
                .OnMatchWaitForAnother(0.1f);
            // Keep each device to its own column.
            operation = slot.Gamepad
                ? operation.WithControlsHavingToMatchPath("<Gamepad>")
                : operation.WithControlsHavingToMatchPath("<Keyboard>").WithControlsHavingToMatchPath("<Mouse>");
            operation.OnComplete(_ => Finish(saved: true)).OnCancel(_ => Finish(saved: false)).Start();
        }

        private static void Finish(bool saved)
        {
            InputAction action = waitingFor.Action;
            operation?.Dispose();
            operation = null;
            action.Enable();
            if (!saved) return;
            GameLog.Write(LogCategory.State, $"Controls: {waitingFor.Label} ({(waitingFor.Gamepad ? "gamepad" : "keyboard")}) " +
                $"is now {action.GetBindingDisplayString(waitingFor.BindingIndex)}");
            SwapAwayDuplicates();
            Save();
        }

        /// <summary>Swap: a slot that had the new key gets this slot's old one. Nothing ends up doubled or unbound.</summary>
        private static void SwapAwayDuplicates()
        {
            string newPath = waitingFor.Action.bindings[waitingFor.BindingIndex].effectivePath;
            foreach (Slot other in Slots(waitingFor.Gamepad))
            {
                if (other.Action == waitingFor.Action && other.BindingIndex == waitingFor.BindingIndex) continue;
                if (other.Action.bindings[other.BindingIndex].effectivePath != newPath) continue;
                other.Action.ApplyBindingOverride(other.BindingIndex, previousPath);
                GameLog.Write(LogCategory.State, $"Controls: {other.Label} had that key, so it swapped to {other.Shows}");
            }
        }

        /// <summary>Back to the bindings the game ships with.</summary>
        public static void ResetAll()
        {
            InputSystem.actions?.RemoveAllBindingOverrides();
            PlayerPrefs.DeleteKey(PrefsKey);
            PlayerPrefs.Save();
            GameLog.Write(LogCategory.State, "Controls reset to the defaults");
        }

        /// <summary>Re-apply saved overrides (game start).</summary>
        public static void Load()
        {
            string json = PlayerPrefs.GetString(PrefsKey, "");
            if (!string.IsNullOrEmpty(json) && InputSystem.actions != null) InputSystem.actions.LoadBindingOverridesFromJson(json);
            UpgradeBindingsVersion();
        }

        /// <summary>New shipped layout: drop old gamepad remaps once (keyboard ones stay). Logged.</summary>
        private static void UpgradeBindingsVersion()
        {
            int saved = PlayerPrefs.GetInt(VersionKey, 0);
            if (!BindingsVersionRules.NeedsGamepadReset(saved, BindingsVersion)) return;
            int cleared = InputSystem.actions != null ? ClearGamepadOverrides(InputSystem.actions) : 0;
            PlayerPrefs.SetInt(VersionKey, BindingsVersion);
            if (cleared > 0) Save();
            PlayerPrefs.Save();
            GameLog.Write(LogCategory.State, $"Controls: bindings version {saved} -> {BindingsVersion}, " +
                $"cleared {cleared} saved gamepad remap(s)");
        }

        /// <summary>Removes overrides on gamepad bindings. Returns how many.</summary>
        private static int ClearGamepadOverrides(InputActionAsset actions)
        {
            int cleared = 0;
            foreach (InputActionMap map in actions.actionMaps)
                foreach (InputAction action in map.actions)
                    for (int i = 0; i < action.bindings.Count; i++)
                    {
                        InputBinding b = action.bindings[i];
                        if (!b.hasOverrides || !BindingsVersionRules.IsGamepadPath(b.path)) continue;
                        action.RemoveBindingOverride(i);
                        cleared++;
                    }
            return cleared;
        }

        private static void Save()
        {
            if (InputSystem.actions == null) return;
            PlayerPrefs.SetString(PrefsKey, InputSystem.actions.SaveBindingOverridesAsJson());
            PlayerPrefs.Save();
        }
    }
}
