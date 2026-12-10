using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>A pickup that hops out of where it dropped. Read by DropPopView.</summary>
    public interface IPoppedDrop
    {
        /// <summary>Where the hop starts. Own position = no hop.</summary>
        Vector2 PoppedFrom { get; }

        /// <summary>Seconds since it appeared.</summary>
        float Age { get; }
    }
}
