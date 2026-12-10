using System.Collections.Generic;
using UnityEngine;

namespace GarlicGame.Enemies
{
    /// <summary>Attack-turn ticket counter. Use via EnemyBase.TryTakeAttackTurn / ReleaseAttackTurn.</summary>
    public static class AttackTurns
    {
        private static readonly List<EnemyBase> Holders = new List<EnemyBase>();

        // Clear statics each Play (domain reload may be off).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Holders.Clear();

        public static int Count
        {
            get { Prune(); return Holders.Count; }
        }

        public static bool TryTake(EnemyBase enemy, int maxAttackers)
        {
            Prune();
            if (Holders.Contains(enemy)) return true;
            if (Holders.Count >= maxAttackers) return false;
            Holders.Add(enemy);
            return true;
        }

        public static void Release(EnemyBase enemy) => Holders.Remove(enemy);

        // Safety net: destroyed, disabled or dead holders lose their turn.
        private static void Prune()
        {
            for (int i = Holders.Count - 1; i >= 0; i--)
            {
                EnemyBase e = Holders[i];
                if (e == null || !e.isActiveAndEnabled || e.IsDead) Holders.RemoveAt(i);
            }
        }
    }
}
