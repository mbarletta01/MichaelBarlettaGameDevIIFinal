using System.Collections.Generic;
using GarlicGame.Combat;
using UnityEngine;

namespace GarlicGame.Player
{
    /// <summary>Pass through RicochetPassThrough objects (switches) mid-trip. Bookkeeping: BodyPassThrough.</summary>
    public class RicochetPassThroughBodies : BodyPassThrough
    {
        protected override void GatherTheirs(List<Collider2D> into)
        {
            foreach (RicochetPassThrough marked in RicochetPassThrough.Active)
                if (marked != null) AddCollidersOf(marked.gameObject, into);
        }
    }
}
