using System;
using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>
    /// Active / finished quests and objective progress. Plain class in GameSession; saved.
    ///   Events (Kill, Talk To)  counted via ReportKill / ReportTalk
    ///   State (Collect, Flag)   read live, so pre-existing items / flags count
    /// Branching: first met Outcome on completion (QuestOutcomeRules), remembered. Available When gates Start.
    /// </summary>
    public class QuestLog
    {
        /// <summary>Quest in progress: definition + one counter per objective.</summary>
        public class ActiveQuest
        {
            public QuestDefinition Quest;
            public int[] Progress;

            public bool IsObjectiveDone(int i) => Progress[i] >= Quest.Objectives[i].RequiredCount;

            public bool AllDone
            {
                get
                {
                    for (int i = 0; i < Progress.Length; i++)
                        if (!IsObjectiveDone(i)) return false;
                    return true;
                }
            }

            /// <summary>First unfinished objective (-1 = none). In-order quests only advance this one.</summary>
            public int NextObjective
            {
                get
                {
                    for (int i = 0; i < Progress.Length; i++)
                        if (!IsObjectiveDone(i)) return i;
                    return -1;
                }
            }
        }

        private readonly List<ActiveQuest> active = new List<ActiveQuest>();
        private readonly List<string> completed = new List<string>(); // quest Ids
        private readonly Dictionary<string, string> outcomes = new Dictionary<string, string>(); // quest Id -> outcome Id
        private readonly Func<InventoryModel> inventorySource;         // Collect objectives read the bag through this
        private readonly Func<string, bool> hasFlag;                    // Flag objectives read the flags through this

        // Re-entry guard: rewards change the bag, which re-checks quests mid-check. Nested calls rerun the pass.
        private bool resyncing;
        private bool resyncAgain;
        private readonly List<ActiveQuest> finishedThisPass = new List<ActiveQuest>();

        public IReadOnlyList<ActiveQuest> Active => active;
        public IReadOnlyList<string> Completed => completed;

        /// <summary>Anything changed. UI redraws.</summary>
        public event Action Changed;
        public event Action<QuestDefinition> QuestStarted;
        /// <summary>Last objective done. GameSession gives the reward.</summary>
        public event Action<QuestDefinition> QuestCompleted;
        /// <summary>After QuestCompleted, with its ending (null = none).</summary>
        public event Action<QuestDefinition, QuestOutcome> QuestResolved;

        /// <summary>Story facts (GameSession). Without it, conditions count as unmet.</summary>
        public IQuestFacts Facts { get; set; }

        public QuestLog(Func<InventoryModel> inventorySource, Func<string, bool> hasFlag)
        {
            this.inventorySource = inventorySource;
            this.hasFlag = hasFlag;
        }

        public bool IsActive(QuestDefinition quest) => Find(quest) != null;
        public bool IsCompleted(QuestDefinition quest) => quest != null && completed.Contains(quest.Id);
        public bool CanStart(QuestDefinition quest) =>
            quest != null && !IsActive(quest) && !IsCompleted(quest) && IsAvailable(quest);

        /// <summary>Available When met (or none).</summary>
        public bool IsAvailable(QuestDefinition quest) =>
            quest != null && (quest.AvailableWhen == null || (Facts != null && quest.AvailableWhen.IsMet(Facts)));

        public QuestStatus StatusOf(QuestDefinition quest) =>
            IsCompleted(quest) ? QuestStatus.Completed : IsActive(quest) ? QuestStatus.Active : QuestStatus.NotStarted;

        /// <summary>Ending Id of a completed quest ("" if none).</summary>
        public string OutcomeOf(QuestDefinition quest) =>
            quest != null && outcomes.TryGetValue(quest.Id, out string id) ? id : "";

        public ActiveQuest Find(QuestDefinition quest)
        {
            if (quest == null) return null;
            foreach (ActiveQuest a in active)
                if (a.Quest == quest) return a;
            return null;
        }

        /// <summary>Active and waiting on talking to this dialogue (current step, or any unfinished one if unordered). For hand-ins.</summary>
        public bool IsReadyToHandIn(QuestDefinition quest, DialogueDefinition dialogue)
        {
            ActiveQuest a = Find(quest);
            if (a == null || dialogue == null) return false;
            int next = a.NextObjective;
            if (next < 0) return false;
            if (a.Quest.ObjectivesInOrder) return IsTalkToDialogue(a.Quest.Objectives[next], dialogue);

            for (int i = 0; i < a.Progress.Length; i++)
                if (!a.IsObjectiveDone(i) && !IsTalkToDialogue(a.Quest.Objectives[i], dialogue)) return false;
            return true;
        }

        private static bool IsTalkToDialogue(QuestObjective o, DialogueDefinition dialogue) =>
            o.Type == ObjectiveType.TalkTo && o.TargetDialogue == dialogue;

        /// <summary>Start a quest. False if active or done.</summary>
        public bool Start(QuestDefinition quest)
        {
            if (!CanStart(quest)) return false;
            active.Add(new ActiveQuest { Quest = quest, Progress = new int[quest.Objectives.Count] });
            SafeEvent.Raise(QuestStarted, quest);
            // Existing items / flags count at once; empty quests complete immediately.
            ResyncAll(changedAlready: true);
            return true;
        }

        // ---------- What the world tells us ----------

        public void ReportKill(EnemyConfigBase enemyType) =>
            Advance(o => o.Type == ObjectiveType.Kill && (o.TargetEnemy == null || o.TargetEnemy == enemyType));

        /// <summary>Conversation finished. Matches by dialogue asset, or NPC name (old quests).</summary>
        public void ReportTalk(DialogueDefinition dialogue, string npcName) =>
            Advance(o => o.Type == ObjectiveType.TalkTo && (o.TargetDialogue != null
                ? o.TargetDialogue == dialogue
                : !string.IsNullOrEmpty(o.TargetId) && string.Equals(o.TargetId, npcName, StringComparison.OrdinalIgnoreCase)));

        /// <summary>Flag set: re-check Flag objectives.</summary>
        public void ReportFlag(string flag) => ResyncAll();

        /// <summary>Bag changed: recount Collect objectives (can go down).</summary>
        public void ReportInventory() => ResyncAll();

        // ---------- Internals ----------

        /// <summary>Count one event toward every eligible matching objective.</summary>
        private void Advance(Func<QuestObjective, bool> matches)
        {
            bool changed = false;
            for (int q = 0; q < active.Count; q++)
            {
                ActiveQuest a = active[q];
                // Read before the loop: one event can't count twice.
                int current = a.NextObjective;
                for (int i = 0; i < a.Progress.Length; i++)
                {
                    if (a.IsObjectiveDone(i)) continue;
                    if (a.Quest.ObjectivesInOrder && i != current) continue;
                    if (!matches(a.Quest.Objectives[i])) continue;
                    a.Progress[i]++;
                    changed = true;
                }
            }
            ResyncAll(changed);
        }

        /// <summary>Re-read live objectives, complete finished quests, notify on change.</summary>
        private void ResyncAll(bool changedAlready = false)
        {
            if (resyncing) { resyncAgain = true; return; }
            resyncing = true;
            bool changed = changedAlready;
            try
            {
                do
                {
                    resyncAgain = false;
                    finishedThisPass.Clear();
                    for (int q = 0; q < active.Count; q++)
                    {
                        if (SyncLiveObjectives(active[q])) changed = true;
                        if (active[q].AllDone) finishedThisPass.Add(active[q]);
                    }
                    // Complete after the loop: rewards change the list.
                    foreach (ActiveQuest done in finishedThisPass)
                    {
                        Complete(done);
                        changed = true;
                    }
                } while (resyncAgain);
            }
            finally
            {
                resyncing = false;
            }
            if (changed) SafeEvent.Raise(Changed);
        }

        /// <summary>Sync Collect / Flag objectives. In-order quests read only the current step; loops as steps reveal. True if changed.</summary>
        private bool SyncLiveObjectives(ActiveQuest a)
        {
            InventoryModel inventory = inventorySource?.Invoke();
            bool changedAny = false;

            while (true)
            {
                bool changed = false;
                int current = a.NextObjective;
                for (int i = 0; i < a.Progress.Length; i++)
                {
                    if (a.Quest.ObjectivesInOrder && i != current) continue;
                    QuestObjective o = a.Quest.Objectives[i];

                    int value;
                    if (o.Type == ObjectiveType.Collect && o.TargetItem != null && inventory != null)
                        value = Mathf.Min(inventory.CountOf(o.TargetItem), o.RequiredCount);
                    else if (o.Type == ObjectiveType.Flag && hasFlag != null && hasFlag(o.TargetId))
                        value = o.RequiredCount;
                    else
                        continue;

                    if (value == a.Progress[i]) continue;
                    a.Progress[i] = value;
                    changed = true;
                }

                if (!changed) break;
                changedAny = true;
                if (!a.Quest.ObjectivesInOrder) break; // any-order quests see every step in one pass
            }
            return changedAny;
        }

        private void Complete(ActiveQuest a)
        {
            active.Remove(a);
            if (!completed.Contains(a.Quest.Id)) completed.Add(a.Quest.Id);

            // Ending decided from the story at completion.
            QuestOutcome outcome = QuestOutcomeRules.Choose(a.Quest.Outcomes, Facts);
            if (outcome != null) outcomes[a.Quest.Id] = outcome.Id;
            if (a.Quest.Outcomes.Count > 0)
                GameLog.Write(LogCategory.State, $"Quest {a.Quest.Title} ended: " + (outcome != null
                    ? $"'{outcome.Id}' ({(outcome.Condition != null ? outcome.Condition.Describe() : "fallback")})"
                    : "no outcome fit (add a fallback with no condition)"));

            SafeEvent.Raise(QuestCompleted, a.Quest);
            SafeEvent.Raise(QuestResolved, a.Quest, outcome);
            if (a.Quest.FollowUpQuest != null) Start(a.Quest.FollowUpQuest);
            if (outcome?.FollowUpQuest != null) Start(outcome.FollowUpQuest);
        }

        // ---------- Save / load ----------

        public void Clear()
        {
            active.Clear();
            completed.Clear();
            outcomes.Clear();
            SafeEvent.Raise(Changed);
        }

        public List<QuestProgressEntry> ExportActive()
        {
            var list = new List<QuestProgressEntry>(active.Count);
            foreach (ActiveQuest a in active)
                list.Add(new QuestProgressEntry { QuestId = a.Quest.Id, Progress = (int[])a.Progress.Clone() });
            return list;
        }

        public List<string> ExportCompleted() => new List<string>(completed);

        public List<QuestOutcomeEntry> ExportOutcomes()
        {
            var list = new List<QuestOutcomeEntry>(outcomes.Count);
            foreach (KeyValuePair<string, string> pair in outcomes)
                list.Add(new QuestOutcomeEntry { QuestId = pair.Key, OutcomeId = pair.Value });
            return list;
        }

        /// <summary>Restore saved endings (after Import).</summary>
        public void ImportOutcomes(List<QuestOutcomeEntry> entries, ContentCatalog catalog)
        {
            outcomes.Clear();
            if (entries == null) return;
            foreach (QuestOutcomeEntry e in entries)
            {
                QuestDefinition quest = catalog != null ? catalog.FindQuest(e.QuestId) : null;
                outcomes[quest != null ? quest.Id : e.QuestId] = e.OutcomeId ?? "";
            }
        }

        /// <summary>Replace with saved data. Unknown quests dropped with a warning.</summary>
        public void Import(List<QuestProgressEntry> activeEntries, List<string> completedIds, ContentCatalog catalog)
        {
            active.Clear();
            completed.Clear();

            // Old saves used file names; convert to Ids.
            if (completedIds != null)
            {
                foreach (string key in completedIds)
                {
                    QuestDefinition quest = catalog != null ? catalog.FindQuest(key) : null;
                    string id = quest != null ? quest.Id : key;
                    if (!completed.Contains(id)) completed.Add(id);
                }
            }

            if (activeEntries != null && catalog != null)
            {
                foreach (QuestProgressEntry e in activeEntries)
                {
                    QuestDefinition quest = catalog.FindQuest(e.QuestId);
                    if (quest == null) { Debug.LogWarning($"Save refers to unknown quest '{e.QuestId}'. Skipped."); continue; }

                    var a = new ActiveQuest { Quest = quest, Progress = new int[quest.Objectives.Count] };
                    if (e.Progress != null)
                        for (int i = 0; i < Mathf.Min(e.Progress.Length, a.Progress.Length); i++) a.Progress[i] = e.Progress[i];
                    active.Add(a);
                }
            }

            ResyncAll(changedAlready: true); // live objectives follow the loaded bag / flags
        }
    }
}
