using System;
using System.Collections.Generic;
using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>What an objective waits for.</summary>
    public enum ObjectiveType
    {
        Kill,     // defeat Required Count of Target Enemy's type (any if empty)
        Collect,  // hold Required Count of Target Item (checked live)
        TalkTo,   // finish a conversation from Target Dialogue (or NPC named Target Id)
        Flag,     // story flag Target Id is set
    }

    /// <summary>One quest step.</summary>
    [Serializable]
    public class QuestObjective
    {
        [Tooltip("Journal text. Empty = auto from the fields.")]
        public string Description;
        public ObjectiveType Type;
        [Tooltip("Kill: enemy type (Config asset). Empty = any.")]
        public EnemyConfigBase TargetEnemy;
        [Tooltip("Collect: which item.")]
        public ItemDefinition TargetItem;
        [Tooltip("Talk To: any conversation from this Dialogue asset.")]
        public DialogueDefinition TargetDialogue;
        [Tooltip("Flag: exact flag name. Talk To (no Target Dialogue): NPC Display Name.")]
        public string TargetId;
        [Min(1)] public int RequiredCount = 1;

        /// <summary>Description, or one built from the fields.</summary>
        public string DescriptionOrDefault
        {
            get
            {
                if (!string.IsNullOrEmpty(Description)) return Description;
                switch (Type)
                {
                    case ObjectiveType.Kill: return $"Defeat {RequiredCount} {(TargetEnemy != null ? TargetEnemy.name : "enemies")}";
                    case ObjectiveType.Collect: return $"Collect {RequiredCount} {(TargetItem != null ? TargetItem.DisplayName : "items")}";
                    case ObjectiveType.TalkTo:
                        if (TargetDialogue != null)
                            return $"Talk to {(string.IsNullOrEmpty(TargetDialogue.SpeakerName) ? TargetDialogue.name : TargetDialogue.SpeakerName)}";
                        return $"Talk to {TargetId}";
                    default: return TargetId;
                }
            }
        }
    }

    [Serializable]
    public struct ItemReward
    {
        public ItemDefinition Item;
        [Min(1)] public int Count;
    }

    /// <summary>
    /// One quest: title, objectives, reward. Started by a Dialogue's Start Quest or a Follow-Up Quest.
    /// Hand-ins: Objectives In Order + last objective Talk To the giver; that Dialogue uses Ready To Hand In (+ Take Item).
    /// Branching: first met Outcome wins and is remembered; Available When gates the start.
    /// Saved by Id; progress lives in GameSession's QuestLog. Run Validate Content.
    /// </summary>
    [CreateAssetMenu(fileName = "Quest", menuName = "GarlicGame/Quests/Quest")]
    public class QuestDefinition : ContentAsset
    {
        [SerializeField] private string title = "";
        [TextArea, SerializeField] private string description = "";
        [Tooltip("On: objectives in order (needed for hand-ins). Off: any order.")]
        [SerializeField] private bool objectivesInOrder;
        [SerializeField] private List<QuestObjective> objectives = new List<QuestObjective>();

        [Header("Rewards (given the moment the last objective completes)")]
        [SerializeField, Min(0)] private int rewardCoins;
        [SerializeField] private List<ItemReward> rewardItems = new List<ItemReward>();
        [Tooltip("Auto-started on completion. Empty = none.")]
        [SerializeField] private QuestDefinition followUpQuest;

        [Header("Branching")]
        [Tooltip("Can only start while met. Empty = always.")]
        [SerializeField] private StoryCondition availableWhen;
        [Tooltip("Endings, first met wins. Special first, fallback last. Empty = one ending.")]
        [SerializeField] private List<QuestOutcome> outcomes = new List<QuestOutcome>();

        public string Title => string.IsNullOrEmpty(title) ? name : title;
        public string Description => description;
        public bool ObjectivesInOrder => objectivesInOrder;
        public IReadOnlyList<QuestObjective> Objectives => objectives;
        public int RewardCoins => rewardCoins;
        public IReadOnlyList<ItemReward> RewardItems => rewardItems;
        public QuestDefinition FollowUpQuest => followUpQuest;
        public StoryCondition AvailableWhen => availableWhen;
        public IReadOnlyList<QuestOutcome> Outcomes => outcomes;
    }
}
