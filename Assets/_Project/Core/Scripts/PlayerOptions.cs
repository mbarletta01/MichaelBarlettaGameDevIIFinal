using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>Who gets aim assist.</summary>
    public enum AimAssistMode
    {
        Off,
        /// <summary>All but mouse aim: controllers and keyboard-only. Default.</summary>
        ControllerOnly,
        /// <summary>Mouse and trackpad too.</summary>
        Always,
    }

    /// <summary>
    /// Player settings, in PlayerPrefs (per computer, not the save). Only scale the design numbers.
    ///   volumes        SoundPlayer
    ///   screen shake   CameraShake
    ///   camera motion  GameCamera (CameraEffects)
    ///   flashing       HitFlash, ricochet screen effect
    ///   CRT filter     CrtOverlay
    ///   controls       ControlRemapping
    /// </summary>
    public static class PlayerOptions
    {
        // ---------- Gameplay / accessibility ----------

        public static AimAssistMode AimAssist
        {
            get => (AimAssistMode)GetInt("Options.AimAssist", (int)AimAssistMode.ControllerOnly);
            set => SetInt("Options.AimAssist", (int)value);
        }

        /// <summary>Camera shake 0..1 (0 = none). Motion sensitivity.</summary>
        public static float ScreenShake
        {
            get => GetFloat("Options.ScreenShake", 1f);
            set => SetFloat("Options.ScreenShake", Mathf.Clamp01(value));
        }

        /// <summary>Skill camera zoom / punch / lean 0..1 (0 = follow only).</summary>
        public static float CameraMotion
        {
            get => GetFloat("Options.CameraMotion", 1f);
            set => SetFloat("Options.CameraMotion", Mathf.Clamp01(value));
        }

        /// <summary>Menu and text size, 0.75..1.5 (1 = as designed). Readability.</summary>
        public static float UiScale
        {
            get => GetFloat("Options.UiScale", 1f);
            set => SetFloat("Options.UiScale", Mathf.Clamp(value, 0.75f, 1.5f));
        }

        /// <summary>Softer flashes and screen effects. Light sensitivity.</summary>
        public static bool ReduceFlashing
        {
            get => GetInt("Options.ReduceFlashing", 0) == 1;
            set => SetInt("Options.ReduceFlashing", value ? 1 : 0);
        }

        // ---------- Audio (0..1) ----------

        public static float MasterVolume
        {
            get => GetFloat("Options.MasterVolume", 1f);
            set => SetFloat("Options.MasterVolume", Mathf.Clamp01(value));
        }

        public static float EffectsVolume
        {
            get => GetFloat("Options.EffectsVolume", 1f);
            set => SetFloat("Options.EffectsVolume", Mathf.Clamp01(value));
        }

        /// <summary>Stored; no music yet.</summary>
        public static float MusicVolume
        {
            get => GetFloat("Options.MusicVolume", 1f);
            set => SetFloat("Options.MusicVolume", Mathf.Clamp01(value));
        }

        // ---------- Video ----------

        public static bool Fullscreen
        {
            get => GetInt("Options.Fullscreen", 1) == 1;
            set { SetInt("Options.Fullscreen", value ? 1 : 0); ApplyDisplay(); }
        }

        public static bool VSync
        {
            get => GetInt("Options.VSync", 1) == 1;
            set { SetInt("Options.VSync", value ? 1 : 0); ApplyDisplay(); }
        }

        /// <summary>Window size when not fullscreen. Default / no longer fits = largest that fits.</summary>
        public static Vector2Int WindowSize
        {
            get => DisplayResolutions.Resolve(new Vector2Int(GetInt("Options.WindowWidth", 0), GetInt("Options.WindowHeight", 0)), WindowSizes);
            set
            {
                SetInt("Options.WindowWidth", value.x);
                SetInt("Options.WindowHeight", value.y);
                ApplyDisplay();
            }
        }

        /// <summary>Window sizes that fit this monitor.</summary>
        public static List<Vector2Int> WindowSizes => DisplayResolutions.WindowSizes(Monitor, DisplayResolutions.PixelArtScreen);

        private static Vector2Int Monitor => new Vector2Int(Display.main.systemWidth, Display.main.systemHeight);

        /// <summary>CRT look. Off by default.</summary>
        public static bool CrtFilter
        {
            get => GetInt("Options.CrtFilter", 0) == 1;
            set => SetInt("Options.CrtFilter", value ? 1 : 0);
        }

        /// <summary>0..1: how strong the CRT look is.</summary>
        public static float CrtStrength
        {
            get => GetFloat("Options.CrtStrength", 0.6f);
            set => SetFloat("Options.CrtStrength", Mathf.Clamp01(value));
        }

        // ---------- Applying ----------

        /// <summary>Apply window mode, window size and vsync (the rest is read live).</summary>
        public static void ApplyDisplay()
        {
            QualitySettings.vSyncCount = VSync ? 1 : 0;
#if !UNITY_EDITOR
            // Fullscreen at the monitor's size: lower would blur the pixel art.
            Vector2Int size = Fullscreen ? Monitor : WindowSize;
            Screen.SetResolution(size.x, size.y, Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
#endif
            GameLog.Write(LogCategory.State, $"Display: {(Fullscreen ? "fullscreen" : "window")} {DisplayResolutions.Describe(Fullscreen ? Monitor : WindowSize)}, vsync {(VSync ? "on" : "off")}.");
        }

        /// <summary>Reset to defaults (controls reset separately).</summary>
        public static void ResetToDefaults()
        {
            foreach (string key in new[] { "Options.AimAssist", "Options.ScreenShake", "Options.CameraMotion", "Options.ReduceFlashing", "Options.UiScale",
                         "Options.MasterVolume", "Options.EffectsVolume", "Options.MusicVolume", "Options.Fullscreen",
                         "Options.VSync", "Options.WindowWidth", "Options.WindowHeight", "Options.CrtFilter", "Options.CrtStrength" })
                PlayerPrefs.DeleteKey(key);
            ints.Clear();
            floats.Clear();
            PlayerPrefs.Save();
            ApplyDisplay();
        }

        public static string Describe(AimAssistMode mode) =>
            mode == AimAssistMode.Off ? "Off" : mode == AimAssistMode.Always ? "Always (mouse too)" : "Controller only";

        // Apply saved display settings and controls at start.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void ApplyOnStart()
        {
            ApplyDisplay();
            ControlRemapping.Load();
        }

        /// <summary>Write to disk (on Options close).</summary>
        public static void Save() => PlayerPrefs.Save();

        // Cached after first read: read every frame, and PlayerPrefs on Windows is the registry.
        private static readonly Dictionary<string, int> ints = new Dictionary<string, int>();
        private static readonly Dictionary<string, float> floats = new Dictionary<string, float>();

        private static int GetInt(string key, int fallback)
        {
            if (!ints.TryGetValue(key, out int value)) ints[key] = value = PlayerPrefs.GetInt(key, fallback);
            return value;
        }

        private static float GetFloat(string key, float fallback)
        {
            if (!floats.TryGetValue(key, out float value)) floats[key] = value = PlayerPrefs.GetFloat(key, fallback);
            return value;
        }

        private static void SetInt(string key, int value)
        {
            ints[key] = value;
            PlayerPrefs.SetInt(key, value);
        }

        private static void SetFloat(string key, float value)
        {
            floats[key] = value;
            PlayerPrefs.SetFloat(key, value);
        }
    }
}
