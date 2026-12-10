using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// Yes/no question about the story (flag, quest ending, items). Picks quest outcomes and gates starts.
    /// Small reusable assets, combinable (All Of / Any Of / Not). New kind = subclass with IsMet and Describe.
    /// </summary>
    public abstract class StoryCondition : ScriptableObject
    {
        public abstract bool IsMet(IQuestFacts facts);

        /// <summary>One line for logs / validator.</summary>
        public abstract string Describe();
    }
}
