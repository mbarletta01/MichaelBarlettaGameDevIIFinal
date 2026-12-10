using GarlicGame.Systems;
using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// One thing a used item does (heal, start a buff). An asset; a ConsumableItem lists any number.
    /// New kind = new subclass, no switch.
    /// </summary>
    public abstract class ItemEffect : ScriptableObject
    {
        /// <summary>Do it. True = something happened.</summary>
        public abstract bool Apply(IInteractor user);

        /// <summary>Short player-facing line for menus ("Heals 30").</summary>
        public abstract string Describe();
    }
}
