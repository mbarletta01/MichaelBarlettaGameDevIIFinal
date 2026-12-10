using GarlicGame.Data;
using GarlicGame.Enemies;
using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>Raises max energy on top of the config (energy shards). On the same object as Energy.</summary>
    public interface IMaxEnergyBonus
    {
        float MaxEnergyBonus { get; }
    }

    /// <summary>
    /// Energy pool actions spend. Owner-agnostic, like Health.
    ///   Spend: CanAfford / TrySpend. Pauses regen for Regen Delay.
    ///   Earn:  Gain(amount), from whatever rewards it.
    ///   Regen: Regen Per Second, except during the pause.
    /// Numbers: EnergyConfig. Maths: EnergyPool (tested). Not saved.
    /// No Energy component = free.
    /// </summary>
    public class Energy : MonoBehaviour, IDebugInfo, IGuiDrawer
    {
        public string DebugTitle => "Energy";

        public void AppendDebugInfo(System.Text.StringBuilder into)
        {
            if (pool == null) return;
            into.Append("energy: ").Append(pool.Current.ToString("0.#")).Append(" / ").AppendLine(pool.Max.ToString("0.#"));
            into.Append("regen: ").Append(config != null ? config.RegenPerSecond.ToString("0.#") : "-").Append("/s")
                .AppendLine(pool.RegenPausedFor > 0f ? $"  (paused {pool.RegenPausedFor:0.00}s)" : "");
        }

        public enum ReadoutStyle { None, ScreenCorner, AboveHead }

        [SerializeField] private EnergyConfig config;

        [Header("Debug")]
        [Tooltip("Screen Corner for the player; Above Head for enemies / boss.")]
        [SerializeField] private ReadoutStyle readout = ReadoutStyle.ScreenCorner;
        [Tooltip("Screen Corner: readout line (0 = player HP).")]
        [SerializeField, Min(0)] private int cornerLine = 1;
        [SerializeField] private Color barColor = new Color(0.35f, 0.75f, 1f, 0.9f);

        private EnergyPool pool;
        private bool wasInFight;
        private IMaxEnergyBonus[] bonuses;
        private BuffReceiver buffs; // optional: energy-gain buffs

        public float Current => pool != null ? pool.Current : 0f;
        public float Max => pool != null ? pool.Max : 0f;
        public float Fraction => Max > 0f ? Current / Max : 0f;

        private void OnValidate() => ConfigAutoAssign.Fill(ref config, this);

        private void Awake()
        {
            ConfigAutoAssign.Fill(ref config, this);
            if (config == null) Debug.LogError($"{name}: {nameof(Energy)} has no {nameof(EnergyConfig)} assigned.", this);
            pool = config != null ? new EnergyPool(config.Max, config.StartFraction) : new EnergyPool(0f);
            bonuses = GetComponents<IMaxEnergyBonus>();
            buffs = GetComponent<BuffReceiver>();
        }

        /// <summary>Config max + every bonus (shards).</summary>
        private float MaxWithBonuses
        {
            get
            {
                float max = config.Max;
                foreach (IMaxEnergyBonus b in bonuses) max += b.MaxEnergyBonus;
                return max;
            }
        }

        public bool CanAfford(float cost) => pool.CanAfford(cost);

        /// <summary>Pay `cost` if affordable. False = nothing spent.</summary>
        public bool TrySpend(float cost)
        {
            bool paid = pool.TrySpend(cost, config != null ? config.RegenDelay : 0f);
            if (cost > 0f)
                GameLog.Write(LogCategory.Energy, paid
                    ? $"{name} spent {cost:0.#} -> {pool.Current:0.#}/{pool.Max:0.#} (regen paused {pool.RegenPausedFor:0.##}s)"
                    : $"{name} couldn't pay {cost:0.#} (has {pool.Current:0.#})", this);
            return paid;
        }

        /// <summary>Add energy, times any energy-gain buff.</summary>
        public void Gain(float amount)
        {
            float multiplier = buffs != null ? buffs.EnergyGainMultiplier : 1f;
            float before = pool.Current;
            pool.Gain(amount > 0f ? amount * multiplier : amount); // buffs never scale a drain
            if (amount > 0f && GameLog.IsOn(LogCategory.Energy))
                GameLog.Write(LogCategory.Energy, $"{name} gained {pool.Current - before:0.#} -> {pool.Current:0.#}/{pool.Max:0.#}" +
                    (multiplier != 1f ? $" (x{multiplier:0.##} buff)" : ""), this);
        }

        public void Refill()
        {
            if (config != null) pool.SetMax(MaxWithBonuses); // a new upgrade refills to the new max
            pool.Refill();
        }

        private void FixedUpdate()
        {
            if (config == null) return;
            pool.SetMax(MaxWithBonuses); // picks up live edits to Max and new shards
            pool.Tick(Time.fixedDeltaTime, CurrentRegen);
        }

        private bool InFight
        {
            get
            {
                bool inFight = EnemyBase.AnyHasNoticedTarget;
                if (inFight != wasInFight)
                {
                    wasInFight = inFight;
                    GameLog.Write(LogCategory.Energy, $"{name} regen: {(inFight ? "in a fight" : "out of combat")}, " +
                                                      $"{CurrentRegenFor(inFight):0.#}/s", this);
                }
                return inFight;
            }
        }

        private float CurrentRegen => CurrentRegenFor(InFight);
        
        private float CurrentRegenFor(bool inFight) => inFight ? config.RegenPerSecond : config.OutOfCombatRegenPerSecond;

        private static readonly Unity.Profiling.ProfilerMarker OnGuiMarker = new Unity.Profiling.ProfilerMarker("Garlic.Energy.OnGUI");

        private void OnEnable() => ImmediateGui.Add(this);

        private void OnDisable() => ImmediateGui.Remove(this);

        public void DrawGui()
        {
            using var _ = OnGuiMarker.Auto(); // cost shows in the Profiler and FrameCostProbe
            // Debug text (F2); player energy is on the HUD.
            if (readout == ReadoutStyle.None || pool == null || !DebugGUI.ShowDebugText) return;
            string label = $"Energy {pool.Current:0}/{pool.Max:0}";

            if (readout == ReadoutStyle.ScreenCorner)
            {
                Rect line = DebugGUI.CornerLine(cornerLine);
                GUI.Label(line, label);
                DebugGUI.Bar(new Rect(line.x + 115f, line.y + 6f, 120f, 9f), Fraction, barColor);
            }
            else
            {
                DebugGUI.WorldLabel(transform.position + Vector3.up * (BodyScale.Size(transform) + 0.9f), label, 140f);
            }
        }
    }
}
