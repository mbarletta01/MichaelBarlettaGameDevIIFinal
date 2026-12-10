using System.Collections.Generic;
using GarlicGame.Data;
using NUnit.Framework;
using UnityEngine;

namespace GarlicGame.Tests
{
    /// <summary>StoryConditions and QuestOutcomeRules.</summary>
    public class StoryConditionTests
    {
        /// <summary>Fake story, no GameSession.</summary>
        private class FakeFacts : IQuestFacts
        {
            public readonly HashSet<string> Flags = new HashSet<string>();
            public readonly Dictionary<QuestDefinition, QuestStatus> Status = new Dictionary<QuestDefinition, QuestStatus>();
            public readonly Dictionary<QuestDefinition, string> Outcome = new Dictionary<QuestDefinition, string>();
            public int CoinCount;

            public bool HasFlag(string flag) => Flags.Contains(flag);
            public QuestStatus StatusOf(QuestDefinition q) => Status.TryGetValue(q, out QuestStatus s) ? s : QuestStatus.NotStarted;
            public string OutcomeOf(QuestDefinition q) => Outcome.TryGetValue(q, out string o) ? o : "";
            public int ItemCount(ItemDefinition item) => 0;
            public int Coins => CoinCount;
        }

        private static T Make<T>() where T : ScriptableObject => ScriptableObject.CreateInstance<T>();

        [Test]
        public void Flag_SetOrNotSet()
        {
            var facts = new FakeFacts();
            var spared = Make<FlagCondition>().Setup("Spared");
            var notSpared = Make<FlagCondition>().Setup("Spared", set: false);
            Assert.IsFalse(spared.IsMet(facts));
            Assert.IsTrue(notSpared.IsMet(facts));
            facts.Flags.Add("Spared");
            Assert.IsTrue(spared.IsMet(facts));
            Assert.IsFalse(notSpared.IsMet(facts));
        }

        [Test]
        public void QuestStatus_WithAndWithoutOutcome()
        {
            var facts = new FakeFacts();
            var rescue = Make<QuestDefinition>();
            var anyEnding = Make<QuestStatusCondition>().Setup(rescue, QuestStatus.Completed);
            var savedEnding = Make<QuestStatusCondition>().Setup(rescue, QuestStatus.Completed, "Saved");
            Assert.IsFalse(anyEnding.IsMet(facts));

            facts.Status[rescue] = QuestStatus.Completed;
            facts.Outcome[rescue] = "Lost";
            Assert.IsTrue(anyEnding.IsMet(facts));
            Assert.IsFalse(savedEnding.IsMet(facts), "ended the other way");

            facts.Outcome[rescue] = "Saved";
            Assert.IsTrue(savedEnding.IsMet(facts));
        }

        [Test]
        public void AllOf_AnyOf_Not()
        {
            var facts = new FakeFacts { CoinCount = 5 };
            facts.Flags.Add("A");
            var a = Make<FlagCondition>().Setup("A");
            var b = Make<FlagCondition>().Setup("B");
            var rich = Make<CoinsCondition>().Setup(10);

            Assert.IsFalse(Make<AllOfCondition>().Setup(a, b).IsMet(facts));
            Assert.IsTrue(Make<AnyOfCondition>().Setup(a, b).IsMet(facts));
            Assert.IsTrue(Make<NotCondition>().Setup(rich).IsMet(facts));
            Assert.IsTrue(Make<AllOfCondition>().Setup().IsMet(facts), "nothing required = met");
            Assert.IsFalse(Make<AnyOfCondition>().Setup().IsMet(facts), "nothing to pick from = not met");
        }

        [Test]
        public void Outcome_FirstMatchWins_FallbackLast()
        {
            var facts = new FakeFacts();
            var outcomes = new List<QuestOutcome>
            {
                new QuestOutcome { Id = "Spared", Condition = Make<FlagCondition>().Setup("Spared") },
                new QuestOutcome { Id = "Rich", Condition = Make<CoinsCondition>().Setup(1) },
                new QuestOutcome { Id = "Plain" }, // no condition: the fallback
            };
            Assert.AreEqual("Plain", QuestOutcomeRules.Choose(outcomes, facts).Id);

            facts.CoinCount = 3;
            Assert.AreEqual("Rich", QuestOutcomeRules.Choose(outcomes, facts).Id);

            facts.Flags.Add("Spared");
            Assert.AreEqual("Spared", QuestOutcomeRules.Choose(outcomes, facts).Id, "earlier outcomes take priority");
        }

        [Test]
        public void Outcome_NoneFit_IsNull()
        {
            var outcomes = new List<QuestOutcome> { new QuestOutcome { Id = "Only", Condition = Make<FlagCondition>().Setup("X") } };
            Assert.IsNull(QuestOutcomeRules.Choose(outcomes, new FakeFacts()));
            Assert.IsNull(QuestOutcomeRules.Choose(null, new FakeFacts()));
        }
    }
}
