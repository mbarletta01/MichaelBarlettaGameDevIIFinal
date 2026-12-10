using System;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Systems;
using UnityEngine;

namespace GarlicGame.Player
{
    /// <summary>Skill unlocking: locked until a story condition is met (flag, item, quest). Stays unlocked after.</summary>
    public abstract partial class PlayerWindUpSkill
    {
        [Tooltip("Story condition that unlocks this skill. Empty = always unlocked.")]
        [SerializeField] private StoryCondition unlockedWhen;

        private bool unlockChecked;

        /// <summary>Usable now. Locked skills ignore their button and hide from the HUD.</summary>
        public bool IsUnlocked { get; private set; } = true;

        /// <summary>Became unlocked during play (not at scene start). For notices.</summary>
        public event Action<PlayerWindUpSkill> Unlocked;

        /// <summary>
        /// Locked: ask the story again (cheap: a flag lookup). Polled, not event-driven,
        /// so any condition kind works (flags, items, quests, coins).
        /// </summary>
        private void RefreshUnlock()
        {
            if (unlockChecked && IsUnlocked) return;

            bool now = SkillUnlockRules.IsUnlocked(unlockedWhen, GameSession.Instance);
            bool firstCheck = !unlockChecked;
            unlockChecked = true;
            if (firstCheck)
            {
                IsUnlocked = now;
                if (!now) GameLog.Write(LogCategory.Skills, $"{SkillName} locked until {SkillUnlockRules.Describe(unlockedWhen)}", this);
                return;
            }
            if (!now) return;

            IsUnlocked = true;
            GameLog.Write(LogCategory.Skills, $"{SkillName} unlocked ({SkillUnlockRules.Describe(unlockedWhen)})", this);
            SafeEvent.Raise(Unlocked, this, this);
        }

        /// <summary>Locked press: log why, once per press.</summary>
        private void ReportLockedPress() =>
            GameLog.Write(LogCategory.Skills, $"{SkillName} pressed but locked: needs {SkillUnlockRules.Describe(unlockedWhen)}", this);
    }
}
