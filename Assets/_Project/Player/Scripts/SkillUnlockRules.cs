using GarlicGame.Data;

namespace GarlicGame.Player
{
    /// <summary>Is a skill unlocked? No condition = always.</summary>
    public static class SkillUnlockRules
    {
        public static bool IsUnlocked(StoryCondition unlockedWhen, IQuestFacts facts)
        {
            if (unlockedWhen == null) return true;
            return facts != null && unlockedWhen.IsMet(facts);
        }

        /// <summary>One line for logs: what it waits on.</summary>
        public static string Describe(StoryCondition unlockedWhen) =>
            unlockedWhen != null ? unlockedWhen.Describe() : "nothing";
    }
}
