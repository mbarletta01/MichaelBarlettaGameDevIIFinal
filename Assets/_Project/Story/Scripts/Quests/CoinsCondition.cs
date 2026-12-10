using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>Met when the player has at least this many coins.</summary>
    [CreateAssetMenu(fileName = "Coins", menuName = "GarlicGame/Quests/Conditions/Coins")]
    public class CoinsCondition : StoryCondition
    {
        [SerializeField, Min(0)] private int atLeast = 1;

        public CoinsCondition Setup(int coins)
        {
            atLeast = coins;
            return this;
        }

        public override bool IsMet(IQuestFacts facts) => facts.Coins >= atLeast;
        public override string Describe() => $"has {atLeast}+ coins";
    }
}
