using System.Collections.Generic;
using GarlicGame.Data;

namespace GarlicGame.Combat
{
    /// <summary>
    /// Running buffs and their time left. Plain rules, tested; BuffReceiver drives it.
    /// Same buff again = time reset to full; different buffs run together and their multipliers multiply.
    /// </summary>
    public class BuffSet
    {
        public struct Active
        {
            public BuffDefinition Buff;
            public float TimeLeft;
        }

        private readonly List<Active> active = new List<Active>();

        public IReadOnlyList<Active> All => active;
        public int Count => active.Count;

        /// <summary>Start `buff` for `seconds`. True = it was already running (refreshed).</summary>
        public bool Apply(BuffDefinition buff, float seconds)
        {
            if (buff == null) return false;
            for (int i = 0; i < active.Count; i++)
            {
                if (active[i].Buff != buff) continue;
                active[i] = new Active { Buff = buff, TimeLeft = seconds };
                return true;
            }
            active.Add(new Active { Buff = buff, TimeLeft = seconds });
            return false;
        }

        /// <summary>Count down; ended buffs are removed and added to `ended`.</summary>
        public void Tick(float seconds, List<BuffDefinition> ended)
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                float left = active[i].TimeLeft - seconds;
                if (left > 0f)
                {
                    active[i] = new Active { Buff = active[i].Buff, TimeLeft = left };
                    continue;
                }
                ended?.Add(active[i].Buff);
                active.RemoveAt(i);
            }
        }

        public void Clear() => active.Clear();

        public float EnergyGainMultiplier
        {
            get { float m = 1f; foreach (Active a in active) m *= a.Buff.EnergyGainMultiplier; return m; }
        }

        public float DamageDealtMultiplier
        {
            get { float m = 1f; foreach (Active a in active) m *= a.Buff.DamageDealtMultiplier; return m; }
        }

        public float DamageTakenMultiplier
        {
            get { float m = 1f; foreach (Active a in active) m *= a.Buff.DamageTakenMultiplier; return m; }
        }

        public bool RicochetAutoPerfect
        {
            get { foreach (Active a in active) if (a.Buff.RicochetAutoPerfect) return true; return false; }
        }
    }
}
