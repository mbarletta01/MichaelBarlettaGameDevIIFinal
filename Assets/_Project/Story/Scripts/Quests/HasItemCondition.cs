using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>Met when the bag holds at least Count of an item.</summary>
    [CreateAssetMenu(fileName = "HasItem", menuName = "GarlicGame/Quests/Conditions/Has Item")]
    public class HasItemCondition : StoryCondition
    {
        [SerializeField] private ItemDefinition item;
        [SerializeField, Min(1)] private int count = 1;

        public HasItemCondition Setup(ItemDefinition i, int c = 1)
        {
            item = i;
            count = c;
            return this;
        }

        public override bool IsMet(IQuestFacts facts) => item != null && facts.ItemCount(item) >= count;
        public override string Describe() => $"has {count}x {(item != null ? item.name : "(none)")}";
    }
}
