using System;
using System.Collections.Generic;
using GarlicGame.Systems;
using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>Quest state required for a conversation.</summary>
    public enum QuestCondition
    {
        Any,            // doesn't matter
        NotStarted,     // never started: not active, not completed
        Active,         // in progress
        ReadyToHandIn,  // in progress, waiting on "talk to this dialogue"
        Completed,
        NotCompleted,   // not started yet, or in progress
    }

    /// <summary>One text box: speaker, face, text.</summary>
    public readonly struct DialogueLine
    {
        public readonly string Speaker;    // empty = the character's own name
        public readonly string Expression; // empty = their usual portrait (from a [Name:expression] tag)
        public readonly string Text;

        public DialogueLine(string speaker, string text) : this(speaker, "", text) { }

        public DialogueLine(string speaker, string expression, string text)
        {
            Speaker = speaker;
            Expression = expression;
            Text = text;
        }
    }

    /// <summary>
    /// Everything one character can say. First conversation whose conditions pass plays: specific on top, fallback last.
    /// Lines:
    ///     [Guard] Halt! Who goes there?
    ///     [Guard:angry] I said halt!     (portrait after the colon)
    ///     It's only me.                  (no tag = this character)
    ///     # a note                       (skipped)
    /// One line = one box; \n breaks inside a box.
    /// Effects run after the last line. Run GarlicGame > Validate Content.
    /// </summary>
    [CreateAssetMenu(fileName = "Dialogue", menuName = "GarlicGame/Dialogue")]
    public class DialogueDefinition : ScriptableObject
    {
        public const string ScriptHelp =
            "One line = one text box.\n" +
            "[Name] at the start of a line sets who speaks, e.g. [Guard] Halt! No tag = this character.\n" +
            "[Name:expression] also picks their portrait, e.g. [Guard:angry] (see the Speaker asset).\n" +
            "Lines starting with # are notes for you and are skipped. Blank lines are ignored.\n" +
            "Write \\n to break a line inside one box.";

        [Serializable]
        public class Conversation
        {
            [Tooltip("Label for you. Never shown.")]
            public string Note = "";

            [Header("Only when (leave empty = always)")]
            [Tooltip("Quest this depends on. Empty = none.")]
            public QuestDefinition Quest;
            [Tooltip("Required state of Quest.\nReady To Hand In = waiting on a Talk To for this dialogue.")]
            public QuestCondition QuestIs = QuestCondition.Any;
            [Tooltip("Only if this story flag has been set. Empty = no condition.")]
            public string RequiresFlag = "";
            [Tooltip("Skip once this flag is set. Same as Set Flag = play once.")]
            public string UnlessFlag = "";

            [Header("What is said")]
            [TextArea(4, 30), Tooltip(ScriptHelp)]
            public string Script = "";

            [Header("After the last line")]
            [Tooltip("Story flag to set.")]
            public string SetFlag = "";
            [Tooltip("Quest to start (ignored if it's already active or done).")]
            public QuestDefinition StartQuest;
            [Tooltip("Taken from the bag (only what they have).")]
            public ItemDefinition TakeItem;
            [Min(1)] public int TakeCount = 1;
            [Tooltip("Given to the bag. Prefer quest rewards.")]
            public ItemDefinition GiveItem;
            [Min(1)] public int GiveCount = 1;
            [Min(0)] public int GiveCoins;

            /// <summary>False = always passes; nothing below can play.</summary>
            public bool HasConditions =>
                (Quest != null && QuestIs != QuestCondition.Any) ||
                !string.IsNullOrEmpty(RequiresFlag) || !string.IsNullOrEmpty(UnlessFlag);
        }

        [Tooltip("Name for untagged lines. Empty = NPC Display Name.")]
        [SerializeField] private string speakerName = "";

        [Tooltip("First passing conversation plays. Specific first, fallback last.")]
        [SerializeField] private List<Conversation> conversations = new List<Conversation>();

        public string SpeakerName => speakerName;
        public IReadOnlyList<Conversation> Conversations => conversations;

        /// <summary>Conversation that would play now, or null.</summary>
        public Conversation Pick(GameSession session) => Pick(session.Quests, session.HasFlag);

        /// <summary>Same, from quest log and flag check directly (tests).</summary>
        public Conversation Pick(QuestLog quests, Func<string, bool> hasFlag)
        {
            foreach (Conversation c in conversations)
                if (IsAvailable(c, quests, hasFlag)) return c;
            return null;
        }

        public bool IsAvailable(Conversation c, QuestLog quests, Func<string, bool> hasFlag)
        {
            if (c == null) return false;
            if (!string.IsNullOrEmpty(c.RequiresFlag) && !hasFlag(c.RequiresFlag)) return false;
            if (!string.IsNullOrEmpty(c.UnlessFlag) && hasFlag(c.UnlessFlag)) return false;
            if (c.Quest == null) return true;

            switch (c.QuestIs)
            {
                case QuestCondition.NotStarted: return !quests.IsActive(c.Quest) && !quests.IsCompleted(c.Quest);
                case QuestCondition.Active: return quests.IsActive(c.Quest);
                case QuestCondition.ReadyToHandIn: return quests.IsReadyToHandIn(c.Quest, this);
                case QuestCondition.Completed: return quests.IsCompleted(c.Quest);
                case QuestCondition.NotCompleted: return !quests.IsCompleted(c.Quest);
                default: return true;
            }
        }

        /// <summary>Run effects: take, give, coins, flag, quest.</summary>
        public static void RunEndActions(Conversation c, GameSession session)
        {
            InventoryModel bag = session.Inventory;
            if (c.TakeItem != null)
            {
                int take = Mathf.Min(bag.CountOf(c.TakeItem), c.TakeCount);
                if (take > 0) bag.Remove(c.TakeItem, take);
            }
            if (c.GiveItem != null)
            {
                int leftOver = bag.Add(c.GiveItem, c.GiveCount);
                if (leftOver > 0) Debug.LogWarning($"Bag full: {leftOver} x {c.GiveItem.DisplayName} from a conversation were lost.");
            }
            session.AddCoins(c.GiveCoins);
            session.SetFlag(c.SetFlag);
            if (c.StartQuest != null) session.Quests.Start(c.StartQuest);
        }

        /// <summary>Parse a conversation's text into lines.</summary>
        public static void ParseScript(string script, List<DialogueLine> into)
        {
            into.Clear();
            if (string.IsNullOrEmpty(script)) return;

            foreach (string raw in script.Split('\n'))
            {
                string line = raw.Trim(); // also drops the \r of Windows line endings
                if (line.Length == 0 || line[0] == '#') continue;

                string speaker = "";
                string expression = "";
                if (line[0] == '[')
                {
                    int close = line.IndexOf(']');
                    if (close > 0)
                    {
                        speaker = line.Substring(1, close - 1).Trim();
                        line = line.Substring(close + 1).Trim();

                        // [Name:expression]
                        int colon = speaker.IndexOf(':');
                        if (colon >= 0)
                        {
                            expression = speaker.Substring(colon + 1).Trim();
                            speaker = speaker.Substring(0, colon).Trim();
                        }
                    }
                }
                if (line.Length == 0) continue; // a lone "[Name]" with nothing to say

                into.Add(new DialogueLine(speaker, expression, line.Replace("\\n", "\n")));
            }
        }
    }
}
