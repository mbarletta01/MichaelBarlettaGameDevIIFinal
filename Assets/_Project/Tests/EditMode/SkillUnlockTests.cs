using System.Collections.Generic;
using GarlicGame.Data;
using GarlicGame.Player;
using NUnit.Framework;
using UnityEngine;

namespace GarlicGame.Tests
{
    /// <summary>SkillUnlockRules: skills locked behind story conditions.</summary>
    public class SkillUnlockTests
    {
        private class FakeFacts : IQuestFacts
        {
            public readonly HashSet<string> Flags = new HashSet<string>();
            public bool HasFlag(string flag) => Flags.Contains(flag);
            public QuestStatus StatusOf(QuestDefinition q) => QuestStatus.NotStarted;
            public string OutcomeOf(QuestDefinition q) => "";
            public int ItemCount(ItemDefinition item) => 0;
            public int Coins => 0;
        }

        [Test]
        public void NoCondition_AlwaysUnlocked()
        {
            Assert.IsTrue(SkillUnlockRules.IsUnlocked(null, new FakeFacts()));
            Assert.IsTrue(SkillUnlockRules.IsUnlocked(null, null), "no story at all");
        }

        [Test]
        public void FlagCondition_UnlocksWhenSet()
        {
            var facts = new FakeFacts();
            var when = ScriptableObject.CreateInstance<FlagCondition>().Setup("pinball_unlocked");
            Assert.IsFalse(SkillUnlockRules.IsUnlocked(when, facts));
            facts.Flags.Add("pinball_unlocked");
            Assert.IsTrue(SkillUnlockRules.IsUnlocked(when, facts));
        }

        [Test]
        public void Condition_WithoutStory_StaysLocked()
        {
            var when = ScriptableObject.CreateInstance<FlagCondition>().Setup("pinball_unlocked");
            Assert.IsFalse(SkillUnlockRules.IsUnlocked(when, null));
        }
    }
}
