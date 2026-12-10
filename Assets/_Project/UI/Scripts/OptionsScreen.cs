using System.Collections.Generic;
using GarlicGame.Combat;
using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>
    /// Options (pause / main menu):
    ///   Gameplay  aim assist, shake, camera motion, reduce flashing
    ///   Audio     master, effects, music
    ///   Video     fullscreen, vsync, CRT filter + strength
    ///   Controls  remapping (ControlRemapping)
    /// Placeholder IMGUI. Stored in PlayerOptions, written on close.
    /// </summary>
    public static class OptionsScreen
    {
        private static readonly string[] Tabs = { "Gameplay", "Audio", "Video", "Controls" };
        private static int tab;
        private static Vector2 scroll;

        /// <summary>Draw. False once closed.</summary>
        public static bool Draw()
        {
            const float width = 480f, height = 440f;
            Rect screen = DebugGUI.ScreenArea;
            var area = new Rect(screen.center.x - width * 0.5f, screen.center.y - height * 0.5f, width, height);
            GUI.Box(area, GUIContent.none);
            GUILayout.BeginArea(new Rect(area.x + 16f, area.y + 12f, area.width - 32f, area.height - 24f));

            GUILayout.Label("Options");
            GUI.enabled = !ControlRemapping.IsRebinding;
            tab = GUILayout.Toolbar(tab, Tabs, GUILayout.Height(26f));
            GUI.enabled = true;
            GUILayout.Space(8f);

            scroll = GUILayout.BeginScrollView(scroll, GUILayout.ExpandHeight(true));
            switch (tab)
            {
                case 0: Gameplay(); break;
                case 1: Audio(); break;
                case 2: Video(); break;
                default: Controls(); break;
            }
            GUILayout.EndScrollView();

            bool open = true;
            GUI.enabled = !ControlRemapping.IsRebinding;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(tab == 3 ? "Reset controls" : "Reset to defaults", GUILayout.Height(26f)))
            {
                if (tab == 3) ControlRemapping.ResetAll();
                else PlayerOptions.ResetToDefaults();
            }
            if (GUILayout.Button("Back", GUILayout.Height(26f)))
            {
                PlayerOptions.Save();
                open = false;
            }
            GUILayout.EndHorizontal();
            GUI.enabled = true;

            GUILayout.EndArea();
            return open;
        }

        private static void Gameplay()
        {
            GUILayout.Label("Aim assist");
            int mode = GUILayout.Toolbar((int)PlayerOptions.AimAssist, new[] { "Off", "Controller only", "Always" });
            if (mode != (int)PlayerOptions.AimAssist) PlayerOptions.AimAssist = (AimAssistMode)mode;
            GUILayout.Label("   Light attacks bend toward the enemy you aimed near. 'Always' includes mouse and trackpad.");
            GUILayout.Space(6f);

            PlayerOptions.ScreenShake = Slider("Screen shake", PlayerOptions.ScreenShake);
            PlayerOptions.CameraMotion = Slider("Camera motion (zooms, leans)", PlayerOptions.CameraMotion);
            PlayerOptions.ReduceFlashing = GUILayout.Toggle(PlayerOptions.ReduceFlashing, " Reduce flashing (softer hit flashes and screen effects)");
        }

        private static void Audio()
        {
            PlayerOptions.MasterVolume = Slider("Master volume", PlayerOptions.MasterVolume);
            PlayerOptions.EffectsVolume = Slider("Sound effects", PlayerOptions.EffectsVolume);
            PlayerOptions.MusicVolume = Slider("Music (no music yet)", PlayerOptions.MusicVolume);
        }

        private static void Video()
        {
            bool full = GUILayout.Toggle(PlayerOptions.Fullscreen, " Fullscreen");
            if (full != PlayerOptions.Fullscreen) PlayerOptions.Fullscreen = full;
            bool vsync = GUILayout.Toggle(PlayerOptions.VSync, " VSync (smoother, no tearing)");
            if (vsync != PlayerOptions.VSync) PlayerOptions.VSync = vsync;
            GUILayout.Space(6f);
            // New (canvas) menus only; these old screens stay as they are until they move.
            GUILayout.BeginHorizontal();
            GUILayout.Label("Menu and text size", GUILayout.Width(220f));
            float size = GUILayout.HorizontalSlider(PlayerOptions.UiScale, 0.75f, 1.5f, GUILayout.Width(150f));
            PlayerOptions.UiScale = Mathf.Round(size * 20f) / 20f; // 5% steps
            GUILayout.Label($"{PlayerOptions.UiScale * 100f:0}%", GUILayout.Width(44f));
            GUILayout.EndHorizontal();
            GUILayout.Space(6f);
            PlayerOptions.CrtFilter = GUILayout.Toggle(PlayerOptions.CrtFilter, " CRT filter (scanlines, like an old TV)");
            if (PlayerOptions.CrtFilter) PlayerOptions.CrtStrength = Slider("CRT strength", PlayerOptions.CrtStrength);
        }

        private static void Controls()
        {
            if (ControlRemapping.IsRebinding)
                GUILayout.Label($"Press the new button for {ControlRemapping.WaitingForLabel}...   ({ControlRemapping.CancelHint} cancels)");
            else
                GUILayout.Label("Click a button, then press the new key or button.");
            GUILayout.Space(4f);
            Column("Keyboard and mouse", ControlRemapping.Slots(gamepad: false));
            GUILayout.Space(8f);
            Column("Gamepad", ControlRemapping.Slots(gamepad: true));
        }

        private static void Column(string title, List<ControlRemapping.Slot> slots)
        {
            GUILayout.Label(title);
            GUI.enabled = !ControlRemapping.IsRebinding;
            foreach (ControlRemapping.Slot slot in slots)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("   " + slot.Label, GUILayout.Width(200f));
                if (GUILayout.Button(slot.Shows, GUILayout.Width(180f))) ControlRemapping.StartRebind(slot);
                GUILayout.EndHorizontal();
            }
            GUI.enabled = true;
        }

        private static float Slider(string label, float value)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(220f));
            float v = GUILayout.HorizontalSlider(value, 0f, 1f, GUILayout.Width(150f));
            GUILayout.Label($"{v * 100f:0}%", GUILayout.Width(44f));
            GUILayout.EndHorizontal();
            return v;
        }
    }
}
