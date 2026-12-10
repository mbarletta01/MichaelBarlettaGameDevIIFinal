using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>At least one met (empty = not met).</summary>
    [CreateAssetMenu(fileName = "AnyOf", menuName = "GarlicGame/Quests/Conditions/Any Of")]
    public class AnyOfCondition : StoryCondition
    {
        [SerializeField] private List<StoryCondition> conditions = new List<StoryCondition>();

        public AnyOfCondition Setup(params StoryCondition[] list)
        {
            conditions = new List<StoryCondition>(list);
            return this;
        }

        public override bool IsMet(IQuestFacts facts) => conditions.Any(c => c != null && c.IsMet(facts));
        public override string Describe() => "any of (" + string.Join(", ", conditions.Where(c => c != null).Select(c => c.Describe())) + ")";
    }
}
