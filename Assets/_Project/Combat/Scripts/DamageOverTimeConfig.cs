using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// Damage over time (burn, poison...). Unguarded hits only; skipped if immune.
    /// Fixed tick count (Duration / Tick Interval): frame-rate independent.
    /// Tick = Tick Damage x stacks, then resistances (armor if set), then DamageRules. No stun / knockback / hitstop.
    /// Re-apply: +1 stack, count restarts, next tick not delayed.
    /// </summary>
    [CreateAssetMenu(fileName = "DamageOverTime", menuName = "GarlicGame/Combat/Damage Over Time")]
    public class DamageOverTimeConfig : ScriptableObject
    {
        [Tooltip("Type of the tick damage (for resistances). Empty = untyped.")]
        [SerializeField] private DamageType damageType;
        [Tooltip("Damage per tick, per stack, before the target's resistances.")]
        [SerializeField, Min(0f)] private float tickDamage = 3f;
        [Tooltip("Seconds between ticks; first tick one interval in.")]
        [SerializeField, Min(0.05f)] private float tickInterval = 0.5f;
        [Tooltip("Length (s). Ticks = Duration / Tick Interval, min 1. Re-apply restarts.")]
        [SerializeField, Min(0.05f)] private float duration = 3f;
        [Tooltip("Max stacks. 1 = re-apply only refreshes.")]
        [SerializeField, Min(1)] private int maxStacks = 1;
        [Tooltip("Armor reduces ticks. Off (usual) = ticks ignore armor.")]
        [SerializeField] private bool armorApplies;
        [Tooltip("On: ticks land through invulnerability (usual). Off: lost.")]
        [SerializeField] private bool ticksThroughInvulnerability = true;

        [Tooltip("Worked out from the numbers above. Read only.")]
        [SerializeField, ReadOnly] private string summary = "";

        public DamageType DamageType => damageType;
        public float TickDamage => tickDamage;
        public float TickInterval => tickInterval;
        public float Duration => duration;
        public int MaxStacks => maxStacks;
        public bool ArmorApplies => armorApplies;
        public bool TicksThroughInvulnerability => ticksThroughInvulnerability;

        /// <summary>How many ticks one application does.</summary>
        public int TickCount => Mathf.Max(1, Mathf.RoundToInt(duration / Mathf.Max(0.05f, tickInterval)));

        /// <summary>Total damage of one application at one stack, before defenses.</summary>
        public float TotalDamagePerStack => tickDamage * TickCount;

        private void OnValidate()
        {
            summary = $"{TickCount} ticks over {TickCount * tickInterval:0.##}s = {TotalDamagePerStack:0.#} damage per stack" +
                      (maxStacks > 1 ? $" ({TotalDamagePerStack * maxStacks:0.#} at {maxStacks} stacks)" : "") +
                      ", before resistances";
        }
    }
}
