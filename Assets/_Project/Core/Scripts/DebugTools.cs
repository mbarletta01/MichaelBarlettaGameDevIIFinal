using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>
    /// Debug tools allowed? (F1, F2, quick save / load, game speed, arena restart.)
    /// On in Editor, Development builds and GARLIC_DEBUG_TOOLS (Internal Playtest). Off in Public Playtest.
    /// </summary>
    public static class DebugTools
    {
        public static bool Allowed
        {
            get
            {
#if GARLIC_DEBUG_TOOLS
                return true;
#else
                return Application.isEditor || Debug.isDebugBuild;
#endif
            }
        }

        private static bool autoPerfect;

        // Cheat is off at every Play start, even with domain reload off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => autoPerfect = false;

        /// <summary>Cheat (F3): every timed press is PERFECT, automatically. Debug builds only. Not saved.</summary>
        public static bool AutoPerfect
        {
            get => autoPerfect && Allowed;
            set => autoPerfect = value;
        }
    }
}
