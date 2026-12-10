using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GarlicGame.UI
{
    /// <summary>What a badge shows: text, and for pads the control + style (for a glyph sprite later).</summary>
    public readonly struct Badge
    {
        public readonly string Text;
        public readonly bool Gamepad;
        public readonly PadStyle Style;
        public readonly string Control;

        public Badge(string text, bool gamepad, PadStyle style, string control)
        {
            Text = text;
            Gamepad = gamepad;
            Style = style;
            Control = control;
        }

        public static readonly Badge None = new Badge("", false, PadStyle.Xbox, "");
    }

    /// <summary>
    /// Badge for an action: the button it's bound to right now, on the device in use ("LB", "L1", "F").
    /// Follows remaps and device changes. Cached; text rules in ButtonBadgeRules.
    /// </summary>
    public static class ButtonBadge
    {
        private struct Cached
        {
            public InputDevice Device;
            public int Version;
            public Badge Badge;
        }

        private static readonly Dictionary<InputAction, Cached> cache = new Dictionary<InputAction, Cached>();
        private static InputDevice lastDevice; // last device any action was used with (player 1)
        private static int version;            // bumped when any binding changes (remap, reset)

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Init()
        {
            cache.Clear();
            lastDevice = null;
            version++;
            InputSystem.onActionChange -= OnActionChange;
            InputSystem.onActionChange += OnActionChange;
        }

        private static void OnActionChange(object target, InputActionChange change)
        {
            if (change == InputActionChange.BoundControlsChanged) { version++; return; }
            if (change != InputActionChange.ActionPerformed || !(target is InputAction action)) return;
            InputDevice device = action.activeControl?.device;
            if (device is Gamepad || device is Keyboard || device is Mouse) lastDevice = device;
        }

        /// <summary>The device `action`'s player uses now: their own pad (co-op), else the last one touched.</summary>
        public static InputDevice DeviceFor(InputAction action)
        {
            var devices = action?.actionMap?.asset?.devices;
            if (devices.HasValue)
                foreach (InputDevice d in devices.Value)
                    if (d is Gamepad) return d;
            if (lastDevice != null && lastDevice.added) return lastDevice;
            return Gamepad.current != null ? Gamepad.current : (InputDevice)Keyboard.current;
        }

        /// <summary>Badge for `action` on its player's device. None = no binding there.</summary>
        public static Badge For(InputAction action)
        {
            if (action == null) return Badge.None;
            InputDevice device = DeviceFor(action);
            if (cache.TryGetValue(action, out Cached c) && c.Device == device && c.Version == version) return c.Badge;
            Badge badge = Build(action, device);
            cache[action] = new Cached { Device = device, Version = version, Badge = badge };
            return badge;
        }

        /// <summary>Short pad style of the device in use (for glyphs / logs).</summary>
        public static PadStyle StyleOf(InputDevice device) => ButtonBadgeRules.StyleOf(device?.layout);

        private static Badge Build(InputAction action, InputDevice device)
        {
            bool pad = device is Gamepad;
            PadStyle style = StyleOf(device);
            for (int i = 0; i < action.bindings.Count; i++)
            {
                InputBinding b = action.bindings[i];
                if (b.isComposite || b.isPartOfComposite) continue;
                string path = b.effectivePath ?? "";
                if (IsPadPath(path) != pad || (!pad && !IsKeysOrMouse(path))) continue;
                if (pad)
                {
                    string control = ButtonBadgeRules.ControlName(path);
                    return new Badge(ButtonBadgeRules.PadText(control, style), true, style, control);
                }
                return new Badge(ButtonBadgeRules.KeyText(action.GetBindingDisplayString(i)), false, style, "");
            }
            return Badge.None;
        }

        private static bool IsKeysOrMouse(string path) => path.StartsWith("<Keyboard>") || path.StartsWith("<Mouse>");

        // Remaps may name a pad's own layout (<DualSenseGamepadHID>/...).
        private static bool IsPadPath(string path) =>
            path.StartsWith("<Gamepad>") || path.Contains("Gamepad") || path.StartsWith("<XInputController") ||
            path.StartsWith("<DualShock") || path.StartsWith("<SwitchPro");
    }
}
