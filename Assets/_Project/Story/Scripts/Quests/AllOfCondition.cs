using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>All listed conditions met (empty = met).</summary>
    [CreateAssetMenu(fileName = "AllOf", menuName = "GarlicGame/Quests/Conditions/All Of")]
    public class AllOfCondition : StoryCondition
    {
        [SerializeField] private List<StoryCondition> conditions = new List<StoryCondition>();

        public AllOfCondition Setup(params StoryCondition[] list)
        {
            conditions = new List<StoryCondition>(list);
            return this;
        }

        public override bool IsMet(IQuestFacts facts) => conditions.All(c => c == null || c.IsMet(facts));
        public override string Describe() => "all of (" + string.Join(", ", conditions.Where(c => c != null).Select(c => c.Describe())) + ")";
    }
}
