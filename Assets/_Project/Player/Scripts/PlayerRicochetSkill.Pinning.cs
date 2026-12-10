using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Enemies;

namespace GarlicGame.Player
{
    // PlayerRicochetSkill, PINNING (Pin Route Enemies): route enemies can't walk or attack during the chain (EnemyBase.Hold).
    // Mid-chain picks pinned when picked. All released when the skill stops. Knockback still slides them.
    public partial class PlayerRicochetSkill
    {
        private readonly HashSet<EnemyBase> pinned = new HashSet<EnemyBase>();

        private void PinRoute()
        {
            foreach (Hurtbox h in plannedRoute) Pin(h);
            if (pinned.Count > 0) GameLog.Write(LogCategory.Skills, $"Ricochet pinned {pinned.Count} enemies on its route", this);
        }

        private void Pin(Hurtbox h)
        {
            if (!config.PinRouteEnemies || h == null) return;
            EnemyBase enemy = h.GetComponentInParent<EnemyBase>();
            if (enemy != null && pinned.Add(enemy)) enemy.Hold(this);
        }

        private void ReleasePins()
        {
            foreach (EnemyBase enemy in pinned)
                if (enemy != null) enemy.Release(this);
            pinned.Clear();
        }
    }
}
