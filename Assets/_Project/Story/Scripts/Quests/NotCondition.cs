using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>Met when the other condition is NOT.</summary>
    [CreateAssetMenu(fileName = "Not", menuName = "GarlicGame/Quests/Conditions/Not")]
    public class NotCondition : StoryCondition
    {
        [SerializeField] private StoryCondition condition;

        public NotCondition Setup(StoryCondition c)
        {
            condition = c;
            return this;
        }

        public override bool IsMet(IQuestFacts facts) => condition != null && !condition.IsMet(facts);
        public override string Describe() => $"not ({(condition != null ? condition.Describe() : "nothing")})";
    }
}
