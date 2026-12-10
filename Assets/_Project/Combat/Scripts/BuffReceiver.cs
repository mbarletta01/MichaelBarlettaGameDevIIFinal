using System;
using System.Collections.Generic;
using System.Text;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>
    /// Holds timed buffs (BuffDefinition) on a fighter. General, like Energy: no component = no buffs.
    /// Read by Energy (gain), Health (damage dealt / taken) and the ricochet skill (auto-perfect).
    /// Lead player's buffs ride through doors via GameSession; never saved.
    /// </summary>
    public class BuffReceiver : MonoBehaviour, IDebugInfo
    {
        private readonly BuffSet buffs = new BuffSet();
        private readonly List<BuffDefinition> ended = new List<BuffDefinition>();

        /// <summary>(buff, refreshed). Refreshed = was already running.</summary>
        public event Action<BuffDefinition, bool> Started;
        public event Action<BuffDefinition> Ended;

        public IReadOnlyList<BuffSet.Active> Active => buffs.All;
        public float EnergyGainMultiplier => buffs.EnergyGainMultiplier;
        public float DamageDealtMultiplier => buffs.DamageDealtMultiplier;
        public float DamageTakenMultiplier => buffs.DamageTakenMultiplier;
        public bool RicochetAutoPerfect => buffs.RicochetAutoPerfect;

        /// <summary>Damage-dealt multiplier of whoever made a hit. 1 = no buffs / no source.</summary>
        public static float DamageDealtBy(GameObject source)
        {
            if (source == null) return 1f;
            BuffReceiver receiver = source.GetComponentInParent<BuffReceiver>();
            return receiver != null ? receiver.DamageDealtMultiplier : 1f;
        }

        /// <summary>Start a buff for its full duration (or refresh it).</summary>
        public void Apply(BuffDefinition buff) => Apply(buff, buff != null ? buff.Duration : 0f);

        /// <summary>Start a buff with `seconds` left (carried through a door).</summary>
        public void Apply(BuffDefinition buff, float seconds)
        {
            if (buff == null || seconds <= 0f) return;
            bool refreshed = buffs.Apply(buff, seconds);
            GameLog.Write(LogCategory.State, $"Buff: {buff.DisplayName} {(refreshed ? "refreshed" : "started")} on {name}, " +
                $"{seconds:0.#}s ({buff.Describe()})", this);
            SafeEvent.Raise(Started, buff, refreshed, this);
        }

        /// <summary>Remove every buff silently (no Ended events).</summary>
        public void ClearAll() => buffs.Clear();

        private void Update()
        {
            if (buffs.Count == 0) return;
            ended.Clear();
            buffs.Tick(Time.deltaTime, ended);
            foreach (BuffDefinition buff in ended)
            {
                GameLog.Write(LogCategory.State, $"Buff: {buff.DisplayName} ended on {name}", this);
                SafeEvent.Raise(Ended, buff, this);
            }
        }

        public string DebugTitle => "Buffs";

        public void AppendDebugInfo(StringBuilder into)
        {
            if (buffs.Count == 0) { into.AppendLine("none"); return; }
            foreach (BuffSet.Active a in buffs.All)
                into.Append(a.Buff.DisplayName).Append(": ").Append(a.TimeLeft.ToString("0.0")).AppendLine("s");
            into.Append("energy x").Append(EnergyGainMultiplier.ToString("0.##"))
                .Append(", dealt x").Append(DamageDealtMultiplier.ToString("0.##"))
                .Append(", taken x").AppendLine(DamageTakenMultiplier.ToString("0.##"));
            if (RicochetAutoPerfect) into.AppendLine("ricochet: auto-perfect");
        }
    }
}
