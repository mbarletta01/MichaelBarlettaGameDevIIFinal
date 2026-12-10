using System.Text;
using GarlicGame.Data;
using GarlicGame.Systems;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GarlicGame.UI
{
    /// <summary>Journal (Q / d-pad up): active quests with progress, then finished ones. Read-only; up / down scrolls.</summary>
    public class JournalScreen : UIScreen
    {
        [SerializeField] private TMP_Text body;
        [SerializeField] private ScrollRect scroll;
        [Tooltip("Scroll speed with stick / d-pad / arrows (reference px per real second).")]
        [SerializeField, Min(0f)] private float scrollSpeed = 220f;

        private InputAction navigate;

        public override Selectable FirstSelected => null; // nothing to press

        public override void OnOpened()
        {
            navigate = InputSystem.actions != null ? InputSystem.actions.FindAction("UI/Navigate") : null;
            body.text = Describe(GameSession.Instance.Quests);
            scroll.verticalNormalizedPosition = 1f;
        }

        private void Update()
        {
            if (!IsOpen || navigate == null) return;
            float y = navigate.ReadValue<Vector2>().y;
            if (Mathf.Abs(y) > 0.1f) scroll.content.anchoredPosition -= new Vector2(0f, y * scrollSpeed * Time.unscaledDeltaTime);
        }

        private static string Describe(QuestLog quests)
        {
            var text = new StringBuilder();
            if (quests.Active.Count == 0) text.AppendLine("<color=#a6a199>No active quests.</color>");
            foreach (QuestLog.ActiveQuest a in quests.Active)
            {
                text.Append("<b>").Append(a.Quest.Title).AppendLine("</b>");
                if (!string.IsNullOrEmpty(a.Quest.Description)) text.Append("<size=85%>").Append(a.Quest.Description).AppendLine("</size>");
                for (int i = 0; i < a.Progress.Length; i++)
                {
                    QuestObjective o = a.Quest.Objectives[i];
                    string count = o.RequiredCount > 1 ? $"  {a.Progress[i]}/{o.RequiredCount}" : "";
                    text.Append(a.IsObjectiveDone(i) ? "  [x] <s>" : "  [ ] ").Append(o.DescriptionOrDefault)
                        .Append(a.IsObjectiveDone(i) ? "</s>" : "").AppendLine(count);
                }
                text.AppendLine();
            }

            if (quests.Completed.Count > 0)
            {
                text.AppendLine("<b>Completed</b>");
                ContentCatalog catalog = ContentCatalog.Load();
                foreach (string id in quests.Completed)
                {
                    QuestDefinition quest = catalog != null ? catalog.FindQuest(id) : null;
                    text.Append("  <color=#a6a199>").Append(quest != null ? quest.Title : id).AppendLine("</color>");
                }
            }
            return text.ToString();
        }
    }
}
