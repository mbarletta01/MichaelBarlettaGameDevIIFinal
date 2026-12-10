using System.Collections.Generic;
using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// A timed buff: what it changes and for how long. Applied by BuffReceiver (items, later other sources).
    /// 1 = no change for each multiplier. Same buff again = time refreshed; different buffs run together.
    /// Saved by Id (ContentAsset) while running, so renaming is safe.
    /// </summary>
    [CreateAssetMenu(fileName = "Buff", menuName = "GarlicGame/Combat/Buff")]
    public class BuffDefinition : ContentAsset
    {
        [SerializeField] private string displayName = "";
        [Tooltip("How long it lasts (game s).")]
        [SerializeField, Min(0.1f)] private float duration = 30f;

        [Header("What it changes (1 = nothing)")]
        [Tooltip("x energy gained (Energy.Gain). Regen not affected.")]
        [SerializeField, Min(0f)] private float energyGainMultiplier = 1f;
        [Tooltip("x damage this one deals.")]
        [SerializeField, Min(0f)] private float damageDealtMultiplier = 1f;
        [Tooltip("x damage this one takes. Below 1 = tougher.")]
        [SerializeField, Min(0f)] private float damageTakenMultiplier = 1f;
        [Tooltip("Every ricochet timed press is PERFECT.")]
        [SerializeField] private bool ricochetAutoPerfect;

        public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
        public float Duration => duration;
        public float EnergyGainMultiplier => energyGainMultiplier;
        public float DamageDealtMultiplier => damageDealtMultiplier;
        public float DamageTakenMultiplier => damageTakenMultiplier;
        public bool RicochetAutoPerfect => ricochetAutoPerfect;

        /// <summary>Short player-facing summary: "x1.5 energy gain, 30 s".</summary>
        public string Describe()
        {
            var parts = new List<string>();
            if (!Mathf.Approximately(energyGainMultiplier, 1f)) parts.Add($"x{energyGainMultiplier:0.##} energy gain");
            if (!Mathf.Approximately(damageDealtMultiplier, 1f)) parts.Add($"x{damageDealtMultiplier:0.##} damage dealt");
            if (!Mathf.Approximately(damageTakenMultiplier, 1f)) parts.Add($"x{damageTakenMultiplier:0.##} damage taken");
            if (ricochetAutoPerfect) parts.Add("every ricochet press PERFECT");
            parts.Add($"{duration:0.#} s");
            return string.Join(", ", parts);
        }
    }
}
