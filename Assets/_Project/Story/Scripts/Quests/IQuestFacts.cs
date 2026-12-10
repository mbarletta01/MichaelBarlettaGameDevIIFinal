namespace GarlicGame.Data
{
    /// <summary>Where a quest stands for the player.</summary>
    public enum QuestStatus { NotStarted, Active, Completed }

    /// <summary>
    /// What conditions may ask about the story. GameSession answers; tests fake it.
    /// New fact = method here + GameSession answer + a StoryCondition.
    /// </summary>
    public interface IQuestFacts
    {
        bool HasFlag(string flag);
        QuestStatus StatusOf(QuestDefinition quest);
        /// <summary>Outcome Id a completed quest ended with ("" if none).</summary>
        string OutcomeOf(QuestDefinition quest);
        int ItemCount(ItemDefinition item);
        int Coins { get; }
    }
}
