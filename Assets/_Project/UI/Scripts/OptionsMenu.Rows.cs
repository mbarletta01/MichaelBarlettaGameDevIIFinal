using GarlicGame.Systems;
using TMPro;
using UnityEngine;

namespace GarlicGame.UI
{
    // OptionsMenu, ROWS: what each tab holds, bound to PlayerOptions / ControlRemapping. Add a setting = add a line here.
    public partial class OptionsMenu
    {
        private void BuildRows()
        {
            // Gameplay
            Choice(0, "Aim assist", () => PlayerOptions.Describe(PlayerOptions.AimAssist),
                () => PlayerOptions.AimAssist = (AimAssistMode)(((int)PlayerOptions.AimAssist + 1) % 3));
            Note(0, "Light attacks bend toward the enemy you aimed near.");
            Slider(0, "Screen shake", 0f, 1f, () => PlayerOptions.ScreenShake, v => PlayerOptions.ScreenShake = v);
            Slider(0, "Camera motion", 0f, 1f, () => PlayerOptions.CameraMotion, v => PlayerOptions.CameraMotion = v);
            Toggle(0, "Reduce flashing", () => PlayerOptions.ReduceFlashing, v => PlayerOptions.ReduceFlashing = v);

            // Audio
            Slider(1, "Master volume", 0f, 1f, () => PlayerOptions.MasterVolume, v => PlayerOptions.MasterVolume = v);
            Slider(1, "Sound effects", 0f, 1f, () => PlayerOptions.EffectsVolume, v => PlayerOptions.EffectsVolume = v);
            Slider(1, "Music", 0f, 1f, () => PlayerOptions.MusicVolume, v => PlayerOptions.MusicVolume = v);

            // Video
            Toggle(2, "Fullscreen", () => PlayerOptions.Fullscreen, v => PlayerOptions.Fullscreen = v);
            Choice(2, "Window size", () => DisplayResolutions.Describe(PlayerOptions.WindowSize),
                () => PlayerOptions.WindowSize = DisplayResolutions.Next(PlayerOptions.WindowSize, PlayerOptions.WindowSizes));
            Note(2, "Used when not fullscreen. Fullscreen always uses the monitor's size.");
            Toggle(2, "VSync", () => PlayerOptions.VSync, v => PlayerOptions.VSync = v);
            Slider(2, "Menu and text size", 0.75f, 1.5f, () => PlayerOptions.UiScale,
                v => PlayerOptions.UiScale = Mathf.Round(v * 20f) / 20f); // 5% steps
            Toggle(2, "CRT filter", () => PlayerOptions.CrtFilter, v => PlayerOptions.CrtFilter = v);
            Slider(2, "CRT strength", 0f, 1f, () => PlayerOptions.CrtStrength, v => PlayerOptions.CrtStrength = v);

            // Controls: one row per remappable button, keyboard then gamepad.
            Note(3, "Keyboard and mouse");
            foreach (ControlRemapping.Slot slot in ControlRemapping.Slots(gamepad: false)) Rebind(slot);
            Note(3, "Gamepad");
            foreach (ControlRemapping.Slot slot in ControlRemapping.Slots(gamepad: true)) Rebind(slot);
        }

        private void Slider(int page, string label, float min, float max, System.Func<float> get, System.Action<float> set)
        {
            UISliderRow row = Instantiate(sliderRowPrefab, pages[page]);
            row.Bind(label, min, max, get, set);
            pageItems[page].Add(row.Slider);
            refreshers.Add(row.Refresh);
        }

        private void Toggle(int page, string label, System.Func<bool> get, System.Action<bool> set)
        {
            UIToggleRow row = Instantiate(toggleRowPrefab, pages[page]);
            row.Bind(label, get, set);
            pageItems[page].Add(row.Toggle);
            refreshers.Add(row.Refresh);
        }

        /// <summary>A button that steps through choices on each press.</summary>
        private void Choice(int page, string label, System.Func<string> current, System.Action next)
        {
            UIButtonRow row = Instantiate(buttonRowPrefab, pages[page]);
            row.Bind(label, current, next);
            pageItems[page].Add(row.Button);
            refreshers.Add(row.Refresh);
        }

        private void Rebind(ControlRemapping.Slot slot)
        {
            UIButtonRow row = Instantiate(buttonRowPrefab, pages[3]);
            row.Bind(slot.Label, () => slot.Shows, () => ControlRemapping.StartRebind(slot));
            pageItems[3].Add(row.Button);
            refreshers.Add(row.Refresh);
        }

        private void Note(int page, string text)
        {
            TMP_Text note = Instantiate(sectionLabelPrefab, pages[page]);
            note.text = text;
        }
    }
}
