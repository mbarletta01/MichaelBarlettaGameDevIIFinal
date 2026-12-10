using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GarlicGame.Systems
{
    /// <summary>Escape: freeze with Resume / Restart / Main Menu. On the Main Camera. Pauses via HitStop.SetPaused.</summary>
    public class PauseMenu : MonoBehaviour
    {
        [SerializeField] private SceneCatalog catalog;
        [SerializeField] private Key toggleKey = Key.Escape;

        private bool paused;
        private bool optionsOpen;

        private void OnValidate() => ConfigAutoAssign.Fill(ref catalog, this);

        private void Awake() => ConfigAutoAssign.Fill(ref catalog, this);

        private void OnDisable()
        {
            // Never leave the game frozen because this object went away.
            if (paused) HitStop.SetPaused(false);
        }

        private void Update()
        {
            if (Keyboard.current == null || toggleKey == Key.None) return;
            // Game Over / Victory owns the pause.
            if (GameOverScreen.IsShowing && !paused) return;
            if (ControlRemapping.IsRebinding) return; // Escape is cancelling a rebind, not closing the menu
            if (!Keyboard.current[toggleKey].wasPressedThisFrame) return;
            if (optionsOpen) { optionsOpen = false; PlayerOptions.Save(); } // Escape backs out of Options first
            else SetPaused(!paused);
        }

        private void SetPaused(bool value)
        {
            paused = value;
            HitStop.SetPaused(value);
        }

        private void OnGUI()
        {
            if (!paused) return;
            if (optionsOpen)
            {
                optionsOpen = OptionsScreen.Draw();
                return;
            }

            const float width = 280f, height = 284f;
            Rect screen = DebugGUI.ScreenArea;
            var area = new Rect(screen.center.x - width * 0.5f, screen.center.y - height * 0.5f, width, height);
            GUI.Box(area, GUIContent.none);
            GUILayout.BeginArea(new Rect(area.x + 16f, area.y + 14f, area.width - 32f, area.height - 28f));

            GUILayout.Label("Paused");
            GUILayout.Space(10f);

            if (GUILayout.Button("Resume", GUILayout.Height(26f))) SetPaused(false);
            if (GUILayout.Button("Options", GUILayout.Height(26f))) optionsOpen = true;
            if (GUILayout.Button("Save", GUILayout.Height(26f))) GameSession.Instance.Save();
            if (GameSession.Instance.HasSave && GUILayout.Button("Load", GUILayout.Height(26f)))
            {
                SetPaused(false);
                GameSession.Instance.Load(); // reloads the saved scene
            }
            if (GUILayout.Button("Restart scene", GUILayout.Height(26f)))
            {
                SetPaused(false);
                GameFlow.ReloadCurrentScene();
            }
            if (GUILayout.Button("Main menu", GUILayout.Height(26f)))
            {
                SetPaused(false);
                GameFlow.LoadScene(catalog != null ? catalog.MenuSceneName : "MainMenu");
            }
            if (GUILayout.Button("Quit", GUILayout.Height(24f))) GameFlow.Quit();

            GUILayout.EndArea();
        }
    }
}
