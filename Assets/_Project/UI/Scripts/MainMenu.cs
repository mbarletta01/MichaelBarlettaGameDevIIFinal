using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>Front end: one button per SceneCatalog scene. Placeholder IMGUI.</summary>
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] private SceneCatalog catalog;
        [SerializeField] private string title = "GARLIC GAME";
        [SerializeField] private string subtitle = "vertical slice - greybox";

        private void OnValidate() => ConfigAutoAssign.Fill(ref catalog, this);

        private void Awake()
        {
            ConfigAutoAssign.Fill(ref catalog, this);
            // Back from a paused scene: unfreeze.
            HitStop.SetPaused(false);
            if (catalog == null) Debug.LogError($"{nameof(MainMenu)}: no {nameof(SceneCatalog)} found.", this);
        }

        private bool optionsOpen;

        private void OnGUI()
        {
            if (catalog == null) return;
            if (optionsOpen)
            {
                optionsOpen = OptionsScreen.Draw();
                return;
            }

            GameSession session = GameSession.Instance;
            const float width = 460f;
            float height = 180f + catalog.Entries.Length * 58f + (session.HasSave ? 44f : 0f);
            Rect screen = DebugGUI.ScreenArea;
            var area = new Rect(screen.center.x - width * 0.5f, Mathf.Max(screen.y + 20f, screen.center.y - height * 0.5f), width, height);

            GUILayout.BeginArea(area);
            GUILayout.Label(title);
            GUILayout.Label(subtitle);
            GUILayout.Space(14f);

            // Picking a scene = fresh session; Continue loads the save.
            if (session.HasSave)
            {
                if (GUILayout.Button("Continue (load save)", GUILayout.Height(28f))) session.Load();
                GUILayout.Space(10f);
            }

            foreach (SceneCatalog.Entry entry in catalog.Entries)
            {
                if (string.IsNullOrEmpty(entry.SceneName)) continue;
                // Only list scenes this build has.
                if (!Application.CanStreamedLevelBeLoaded(entry.SceneName)) continue;

                if (GUILayout.Button(entry.Label, GUILayout.Height(28f)))
                {
                    session.NewGame();
                    GameFlow.LoadScene(entry.SceneName);
                }

                if (!string.IsNullOrEmpty(entry.Description))
                    GUILayout.Label("     " + entry.Description);
                GUILayout.Space(6f);
            }

            GUILayout.Space(10f);
            if (GUILayout.Button("Options", GUILayout.Height(24f))) optionsOpen = true;
            if (GUILayout.Button("Quit", GUILayout.Height(24f))) GameFlow.Quit();
            GUILayout.EndArea();
        }
    }
}
