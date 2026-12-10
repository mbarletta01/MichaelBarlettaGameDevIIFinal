using System;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>
    /// Hit points and body size, from CombatantStats. Hurtbox calls ApplyDamage.
    /// Others react via Damaged / Died.
    /// </summary>
    public class Health : MonoBehaviour, IDebugInfo
    {
        public string DebugTitle => "Health";

        public void AppendDebugInfo(System.Text.StringBuilder into) =>
            into.Append("HP: ").Append(Current.ToString("0.#")).Append(" / ").Append(Max.ToString("0.#"))
                .Append("   armor ").AppendLine(stats != null ? stats.Armor.ToString("0.#") : "-");

        [SerializeField] private CombatantStats stats;
        private BuffReceiver buffs; // optional: damage-taken buffs

        public float Current { get; private set; }
        public float Max => stats != null ? stats.MaxHealth : 1f;
        public bool IsDead => Current <= 0f;
        public CombatantStats Stats => stats;

        /// <summary>(amount, hit)</summary>
        public event Action<float, HitInfo> Damaged;
        public event Action Died;

        /// <summary>Any Health reached 0. Presentation only; gameplay uses Died.</summary>
        public static event Action<Health> AnyDied;

        /// <summary>Any Health damaged (who, final amount, hit). Presentation only; gameplay uses Damaged.</summary>
        public static event Action<Health, float, HitInfo> AnyDamaged;

        private void OnValidate()
        {
            ConfigAutoAssign.Fill(ref stats, this);
#if UNITY_EDITOR
            // Show size in edit mode. Deferred: OnValidate can't change Transforms.
            UnityEditor.EditorApplication.delayCall += () =>
            {
                // Skip destroyed, Play mode and prefab assets.
                if (this == null || Application.isPlaying || !gameObject.scene.IsValid()) return;
                if (ApplySize())
                    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene); // so Save keeps it
            };
#endif
        }

        private void Awake()
        {
            ConfigAutoAssign.Fill(ref stats, this);
            if (stats == null) Debug.LogError($"{name}: {nameof(Health)} has no {nameof(CombatantStats)} assigned.", this);
            buffs = GetComponent<BuffReceiver>();
            Current = Max;
            ApplySize();
        }

        // Re-apply size when the stats asset changes.
        private void OnEnable()
        {
            if (stats != null) stats.Changed += OnStatsChanged;
        }

        private void OnDisable()
        {
            if (stats != null) stats.Changed -= OnStatsChanged;
        }

        private void OnStatsChanged() => ApplySize();

        /// <summary>Apply size via root scale. True if it changed.</summary>
        private bool ApplySize()
        {
            if (stats == null || stats.Size <= 0f) return false;
            var scale = new Vector3(stats.Size, stats.Size, 1f);
            if (transform.localScale == scale) return false;
            transform.localScale = scale;
            return true;
        }

        /// <summary>Apply damage after defenses. Damaged reports the final amount.</summary>
        public void ApplyDamage(in HitInfo hit)
        {
            if (IsDead) return;
            float taken = buffs != null ? buffs.DamageTakenMultiplier : 1f;
            float buff = DamageCalculator.BuffMultiplier(BuffReceiver.DamageDealtBy(hit.Source), taken);
            float amount = DamageCalculator.Calculate(hit, stats, DamageRules.Current, buff);
            Current = Mathf.Max(0f, Current - amount);
            if (GameLog.IsOn(LogCategory.Health))
                GameLog.Write(LogCategory.Health,
                    $"{name} took {amount:0.#} (raw {hit.Damage:0.#}{(hit.Type != null ? " " + hit.Type.name : "")}{(buff != 1f ? $", buffs x{buff:0.##}" : "")}) -> HP {Current:0.#}/{Max:0.#}", this);
            SafeEvent.Raise(Damaged, amount, hit, this);
            SafeEvent.Raise(AnyDamaged, this, amount, hit, this);
            if (IsDead)
            {
                GameLog.Write(LogCategory.Health, $"{name} died", this);
                SafeEvent.Raise(Died, this);
                SafeEvent.Raise(AnyDied, this, this);
            }
        }

        public void RestoreFull() => Current = Max;

        /// <summary>Set health directly (scene carry-over). Clamped; never kills (0 or less ignored).</summary>
        public void SetCurrent(float value)
        {
            if (value <= 0f) return;
            Current = Mathf.Min(value, Max);
        }

        /// <summary>Heal up to Max. Can't revive.</summary>
        public void Heal(float amount)
        {
            if (amount <= 0f || IsDead) return;
            Current = Mathf.Min(Max, Current + amount);
        }
    }
}
