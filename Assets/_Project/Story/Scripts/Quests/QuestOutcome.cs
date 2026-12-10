using System;
using System.Collections.Generic;
using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// One possible quest ending; first met wins (special first, fallback last).
    /// Remembered and saved by Id for later conditions.
    /// </summary>
    [Serializable]
    public class QuestOutcome
    {
        [Tooltip("Permanent ending id (Saved, Spared...). Don't rename once used.")]
        public string Id = "";
        public string Title = "";
        [TextArea] public string Description = "";
        [Tooltip("Ends this way when met. Empty = always (fallback).")]
        public StoryCondition Condition;

        [Header("What this ending gives (on top of the quest's own rewards)")]
        [Min(0)] public int RewardCoins;
        public List<ItemReward> RewardItems = new List<ItemReward>();
        [Tooltip("Flag raised for this ending. Empty = none.")]
        public string SetFlag = "";
        [Tooltip("Quest started by this ending. Empty = none.")]
        public QuestDefinition FollowUpQuest;
    }

    /// <summary>Picks a quest's outcome. Plain C#, tested.</summary>
    public static class QuestOutcomeRules
    {
        /// <summary>First outcome met (or unconditioned); null if none.</summary>
        public static QuestOutcome Choose(IReadOnlyList<QuestOutcome> outcomes, IQuestFacts facts)
        {
            if (outcomes == null) return null;
            foreach (QuestOutcome o in outcomes)
                if (o != null && (o.Condition == null || (facts != null && o.Condition.IsMet(facts)))) return o;
            return null;
        }
    }
}
