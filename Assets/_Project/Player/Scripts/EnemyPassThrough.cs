using System.Collections.Generic;
using GarlicGame.Enemies;
using UnityEngine;

namespace GarlicGame.Player
{
    /// <summary>Pass through enemy bodies that allow it (CanBeDodgedThrough), incl. mid-move spawns. Uses BodyPassThrough.</summary>
    public class EnemyPassThrough : BodyPassThrough
    {
        protected override void GatherTheirs(List<Collider2D> into)
        {
            // Index loop: foreach over an IReadOnlyList allocates an enumerator.
            IReadOnlyList<EnemyBase> active = EnemyBase.Active;
            for (int i = 0; i < active.Count; i++)
            {
                EnemyBase enemy = active[i];
                if (enemy != null && enemy.CanBeDodgedThrough) AddCollidersOf(enemy.gameObject, into);
            }
        }
    }
}
