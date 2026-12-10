using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GarlicGame.Systems
{
    /// <summary>
    /// Placeholder IMGUI journal: active quests with progress, then finished. Read-only. On the Main Camera.
    /// Toggled by UI/Journal (Q / d-pad up). Moves to the canvas UI later.
    /// </summary>
    public class QuestJournalScreen : MonoBehaviour
    {
        private InputAction toggle;
        private bool open;

        private void Awake()
        {
            toggle = InputSystem.actions != null ? InputSystem.actions.FindAction("UI/Journal") : null;
            toggle?.Enable();
        }

        private void Update()
        {
            if (toggle != null && toggle.WasPressedThisFrame()) open = !open;
        }

        private void OnGUI()
        {
            if (!open) return;

            QuestLog quests = GameSession.Instance.Quests;
            const float width = 380f, height = 340f;
            Rect screen = DebugGUI.ScreenArea;
            var area = new Rect(screen.xMax - width - 16f, screen.y + 80f, width, height);
            GUI.Box(area, GUIContent.none);
            GUILayout.BeginArea(new Rect(area.x + 12f, area.y + 10f, area.width - 24f, area.height - 20f));

            GUILayout.Label("Journal");
            GUILayout.Space(6f);

            if (quests.Active.Count == 0) GUILayout.Label("(no active quests)");
            foreach (QuestLog.ActiveQuest a in quests.Active)
            {
                GUILayout.Label(a.Quest.Title);
                if (!string.IsNullOrEmpty(a.Quest.Description)) GUILayout.Label("   " + a.Quest.Description);
                for (int i = 0; i < a.Progress.Length; i++)
                {
                    QuestObjective o = a.Quest.Objectives[i];
                    string mark = a.IsObjectiveDone(i) ? "[x]" : "[ ]";
                    string count = o.RequiredCount > 1 ? $"   {a.Progress[i]}/{o.RequiredCount}" : "";
                    GUILayout.Label($"   {mark} {o.DescriptionOrDefault}{count}");
                }
                GUILayout.Space(6f);
            }

            if (quests.Completed.Count > 0)
            {
                GUILayout.Space(4f);
                GUILayout.Label("Completed");
                ContentCatalog catalog = ContentCatalog.Load();
                foreach (string id in quests.Completed)
                {
                    QuestDefinition quest = catalog != null ? catalog.FindQuest(id) : null;
                    GUILayout.Label($"   [x] {(quest != null ? quest.Title : id)}");
                }
            }

            GUILayout.FlexibleSpace();
            GUILayout.Label($"[{(toggle != null ? toggle.GetBindingDisplayString() : "Journal")}] close");
            GUILayout.EndArea();
        }
    }
}
