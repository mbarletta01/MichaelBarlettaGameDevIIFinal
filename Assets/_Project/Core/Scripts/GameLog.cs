using System.Collections.Generic;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>
    /// The game's diary: one plain line per event, with numbers.
    ///     GameLog.Write(LogCategory.Skills, "Ricochet launched: 5 hits, charge 80%");
    /// Goes to the Console ("[Skills] 12.40s ...", game time) and the F1 overlay.
    /// Categories toggle in DebugSettings (public builds: busy ones off, no stack traces on plain lines).
    /// An off category isn't printed, but the caller has already built the string:
    /// wrap costly messages in IsOn. Never changes gameplay.
    /// </summary>
    public static class GameLog
    {
        private const int MaxRemembered = 60;

        private static DebugSettings settings;
        private static bool settingsLoaded;
        private static readonly List<string> Recent = new List<string>();

        /// <summary>Recent lines, oldest first.</summary>
        public static IReadOnlyList<string> RecentLines => Recent;

        public static DebugSettings Settings
        {
            get
            {
                if (!settingsLoaded)
                {
                    settings = Resources.Load<DebugSettings>(DebugSettings.ResourceName);
                    settingsLoaded = true;
                }
                return settings;
            }
        }

        /// <summary>A public build: debug tools off (Playtest Public). Busy categories default off there.</summary>
        private static bool PublicBuild => !DebugTools.Allowed;

        /// <summary>Category on? Check before building expensive messages.</summary>
        public static bool IsOn(LogCategory category) =>
            Settings != null ? Settings.IsOn(category, PublicBuild) : DebugSettings.DefaultOn(category, PublicBuild);

        // Public builds: plain log lines without a stack trace (cheaper; Player.log stays readable for bug reports).
        // Warnings and errors keep theirs. Editor and internal builds keep them for click-to-source.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplyStackTraceSetting()
        {
            if (PublicBuild && (Settings == null || !Settings.PublicStackTraces))
                Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
        }

        private static readonly Unity.Profiling.ProfilerMarker WriteMarker = new Unity.Profiling.ProfilerMarker("Garlic.GameLog.Write");

        public static void Write(LogCategory category, string message, Object context = null)
        {
            using var _ = WriteMarker.Auto(); // cost shows in the Profiler and FrameCostProbe
            if (!IsOn(category)) return;
            string line = $"[{category}] {Time.time:0.00}s  {message}";
            Recent.Add(line);
            if (Recent.Count > MaxRemembered) Recent.RemoveAt(0);
            Debug.Log(line, context);
        }

        // Fresh diary every Play (domain reload may be off).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            Recent.Clear();
            settingsLoaded = false;
        }
    }

    /// <summary>Describes live state for the F1 overlay: a few short "name: value" lines.</summary>
    public interface IDebugInfo
    {
        string DebugTitle { get; }
        void AppendDebugInfo(System.Text.StringBuilder into);
    }
}
