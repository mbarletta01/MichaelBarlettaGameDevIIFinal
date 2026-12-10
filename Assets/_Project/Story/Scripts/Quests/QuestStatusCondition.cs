using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>Another quest in a given state, optionally with a given ending.</summary>
    [CreateAssetMenu(fileName = "QuestStatus", menuName = "GarlicGame/Quests/Conditions/Quest Status")]
    public class QuestStatusCondition : StoryCondition
    {
        [SerializeField] private QuestDefinition quest;
        [SerializeField] private QuestStatus status = QuestStatus.Completed;
        [Tooltip("Completed only: required outcome Id. Empty = any.")]
        [SerializeField] private string outcomeId = "";

        public QuestStatusCondition Setup(QuestDefinition q, QuestStatus s, string outcome = "")
        {
            quest = q;
            status = s;
            outcomeId = outcome;
            return this;
        }

        public override bool IsMet(IQuestFacts facts)
        {
            if (quest == null || facts.StatusOf(quest) != status) return false;
            return status != QuestStatus.Completed || string.IsNullOrEmpty(outcomeId) || facts.OutcomeOf(quest) == outcomeId;
        }

        public override string Describe() =>
            $"quest {(quest != null ? quest.name : "(none)")} is {status}" + (string.IsNullOrEmpty(outcomeId) ? "" : $" with outcome {outcomeId}");
    }
}
