using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// Which GameLog categories reach the Console / Player.log, and F1 overlay memory. Resources/DebugSettings.
    /// Missing asset: all on, except busy ones (Hits, Timing, Sound, Feel) in public builds.
    /// </summary>
    public class DebugSettings : ScriptableObject
    {
        public const string ResourceName = "DebugSettings";

        [Header("Console (GameLog categories)")]
        [Tooltip("Every hit: who, result, raw damage.")]
        [SerializeField] private bool logHits = true;
        [Tooltip("Damage actually dealt after defenses, health left, deaths.")]
        [SerializeField] private bool logHealth = true;
        [Tooltip("Player state changes and what ended them.")]
        [SerializeField] private bool logState = true;
        [Tooltip("Skills: wind-up, launch, fizzle, bounces, endings, cooldowns.")]
        [SerializeField] private bool logSkills = true;
        [Tooltip("Timed presses: verdict, offset, beats.")]
        [SerializeField] private bool logTiming = true;
        [Tooltip("Energy spent and gained, with what's left.")]
        [SerializeField] private bool logEnergy = true;
        [Tooltip("Every sound played. Off by default: busy.")]
        [SerializeField] private bool logSound = false;
        [Tooltip("World objects: switches, gates, restored state.")]
        [SerializeField] private bool logWorld = true;
        [Tooltip("Feel: freezes, camera shakes and punches, slow motion. Busy.")]
        [SerializeField] private bool logFeel = true;

        [Header("Public builds (Playtest Public: debug tools off)")]
        [Tooltip("Hits in public builds. Busy: every hit. Needs Log Hits on too.")]
        [SerializeField] private bool publicLogHits = false;
        [Tooltip("Timing in public builds. Busy: every press. Needs Log Timing on too.")]
        [SerializeField] private bool publicLogTiming = false;
        [Tooltip("Sound in public builds. Needs Log Sound on too.")]
        [SerializeField] private bool publicLogSound = false;
        [Tooltip("Feel in public builds. Busy: every freeze and shake. Needs Log Feel on too.")]
        [SerializeField] private bool publicLogFeel = false;
        [Tooltip("Stack traces on plain log lines in public builds. Off = cheaper; warnings and errors keep theirs.")]
        [SerializeField] private bool publicStackTraces = false;

        [Header("Debug text (F2)")]
        [Tooltip("Debug-only text at start (labels, status lines, timing meter). F2 toggles.")]
        [SerializeField] private bool debugTextStartsVisible = false;

        [Header("Overlay (F1)")]
        [Tooltip("How many recent log lines the overlay shows.")]
        [SerializeField, Range(5, 60)] private int overlayLines = 18;
        [Tooltip("Show overlay at start (F1 toggles).")]
        [SerializeField] private bool overlayStartsOpen = false;

        public int OverlayLines => overlayLines;
        public bool OverlayStartsOpen => overlayStartsOpen;
        public bool DebugTextStartsVisible => debugTextStartsVisible;
        public bool PublicStackTraces => publicStackTraces;

        /// <summary>Category on, for a public build (busy ones need their public switch too) or not.</summary>
        public bool IsOn(LogCategory category, bool publicBuild) =>
            IsOn(category) && (!publicBuild || PublicAllows(category, publicLogHits, publicLogTiming, publicLogSound, publicLogFeel));

        /// <summary>Public-build rule without an asset: busy categories (Hits, Timing, Sound, Feel) off.</summary>
        public static bool DefaultOn(LogCategory category, bool publicBuild) =>
            !publicBuild || PublicAllows(category, false, false, false, false);

        private static bool PublicAllows(LogCategory category, bool hits, bool timing, bool sound, bool feel) => category switch
        {
            LogCategory.Hits => hits,
            LogCategory.Timing => timing,
            LogCategory.Sound => sound,
            LogCategory.Feel => feel,
            _ => true,
        };

        public bool IsOn(LogCategory category)
        {
            switch (category)
            {
                case LogCategory.Hits: return logHits;
                case LogCategory.Health: return logHealth;
                case LogCategory.State: return logState;
                case LogCategory.Skills: return logSkills;
                case LogCategory.Timing: return logTiming;
                case LogCategory.Energy: return logEnergy;
                case LogCategory.Sound: return logSound;
                case LogCategory.World: return logWorld;
                case LogCategory.Feel: return logFeel;
                default: return true;
            }
        }
    }

    /// <summary>GameLog categories.</summary>
    public enum LogCategory { Hits, Health, State, Skills, Timing, Energy, Sound, World, Feel }
}
