using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>Story flag set (or unset, with Must Be Set off).</summary>
    [CreateAssetMenu(fileName = "Flag", menuName = "GarlicGame/Quests/Conditions/Flag")]
    public class FlagCondition : StoryCondition
    {
        [SerializeField] private string flag = "";
        [Tooltip("On: met when the flag IS set. Off: met when it is NOT.")]
        [SerializeField] private bool mustBeSet = true;

        /// <summary>For code-made conditions and tests.</summary>
        public FlagCondition Setup(string flagName, bool set = true)
        {
            flag = flagName;
            mustBeSet = set;
            return this;
        }

        public override bool IsMet(IQuestFacts facts) => facts.HasFlag(flag) == mustBeSet;
        public override string Describe() => $"flag {flag} is {(mustBeSet ? "set" : "not set")}";
    }
}
