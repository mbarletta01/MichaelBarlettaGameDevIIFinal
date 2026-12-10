using System.Collections.Generic;
using GarlicGame.World;
using UnityEngine;

namespace GarlicGame.Player
{
    /// <summary>Pass through soft ground while drilling, so half-dug edges never snag. Restored once clear. Uses BodyPassThrough.</summary>
    public class SoftGroundPassThrough : BodyPassThrough
    {
        protected override void GatherTheirs(List<Collider2D> into)
        {
            foreach (SoftGround ground in SoftGround.Active)
                if (ground != null) AddCollidersOf(ground.gameObject, into);
        }
    }
}
