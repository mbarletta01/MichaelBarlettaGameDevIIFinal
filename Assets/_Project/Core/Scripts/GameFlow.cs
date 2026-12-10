using GarlicGame.Combat;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GarlicGame.Systems
{
    /// <summary>
    /// Scene changes, with a fade (SceneFade). Housekeeping on every load: carry health, clear projectiles, unfreeze time.
    /// Arriving at a spot: GameSession.TravelTo.
    /// </summary>
    public static class GameFlow
    {
        /// <summary>Load a scene by name (must be in the build list).</summary>
        /// <param name="keepPlayerState">Carry current health. Off when loading a save.</param>
        public static void LoadScene(string sceneName, bool keepPlayerState = true)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                Debug.LogError("GameFlow: no scene name given.");
                return;
            }

            if (IsChangingScene) return; // already leaving (e.g. double interact)

            // Fade out first; load once covered.
            SceneFade.CoverThen(() =>
            {
                if (keepPlayerState && GameSession.Current != null) GameSession.Current.CapturePlayerState();
                PrepareForLoad();
                SceneManager.LoadScene(sceneName);
            });
        }

        /// <summary>Fading out toward a scene change. New loads ignored.</summary>
        public static bool IsChangingScene => SceneFade.IsFadingOut;

        /// <summary>Restart the current scene: arrival spot and arrival health (or full if `fullHealth`). Pickups kept.</summary>
        public static void ReloadCurrentScene(bool fullHealth = false)
        {
            if (IsChangingScene) return;
            SceneFade.CoverThen(() =>
            {
                if (GameSession.Current != null) GameSession.Current.PrepareRetry(fullHealth);
                PrepareForLoad();
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            });
        }

        /// <summary>Quit. Editor only logs.</summary>
        public static void Quit()
        {
            PrepareForLoad();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private static void PrepareForLoad()
        {
            HitStop.ClearSlowMotion(); // a death/victory slow-mo must not carry into the next scene
            HitStop.SetPaused(false);  // also cancels any freeze-frame in progress
            TransientEffect.DestroyAll();
        }
    }
}
