using System;
using GarlicGame.Combat;
using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// Game-wide hit-size scaling (ImpactRules). Per-attack / per-target values are for a normal hit; this scales them.
    ///   Feedback  — freeze, shake, sparks
    ///   Knockback — flight distance
    ///   Hitstun   — stagger length
    /// Resources/ImpactSettings; defaults if missing.
    /// </summary>
    public class ImpactSettings : ScriptableObject
    {
        public const string ResourceName = "ImpactSettings";

        /// <summary>One hit-size scale: on/off and limits.</summary>
        [Serializable]
        public class Scale
        {
            [Tooltip("Off: the normal value is used whatever the damage.")]
            [SerializeField] private bool scaleByDamage = true;
            [Tooltip("Min multiplier for tiny hits.")]
            [SerializeField, Range(0f, 1f)] private float smallestMultiplier;
            [Tooltip("Max multiplier for huge hits.")]
            [SerializeField, Min(1f)] private float biggestMultiplier;

            public Scale(float smallest, float biggest)
            {
                smallestMultiplier = smallest;
                biggestMultiplier = biggest;
            }

            public float MultiplierFor(float damage, float referenceDamage) =>
                scaleByDamage ? ImpactRules.SizeMultiplier(damage, referenceDamage, smallestMultiplier, biggestMultiplier) : 1f;
        }

        [Tooltip("Damage of a normal-size hit (x1). Basic swing = 10.")]
        [SerializeField, Min(0.1f)] private float referenceDamage = 10f;

        [Header("Feedback: freeze-frame, camera shake, sparks")]
        [SerializeField] private Scale feedback = new Scale(0.6f, 2f);

        [Header("Knockback: how far the target flies")]
        [Tooltip("Narrower by default: big knockback swings read as enemies vanishing.")]
        [SerializeField] private Scale knockback = new Scale(0.75f, 1.5f);

        [Header("Hitstun: how long the target is staggered")]
        [SerializeField] private Scale hitstun = new Scale(0.75f, 1.5f);

        public float ReferenceDamage => referenceDamage;

        /// <summary>Feedback multiplier for this damage (1 if off).</summary>
        public float FeedbackMultiplier(float damage) => feedback.MultiplierFor(damage, referenceDamage);
        public float KnockbackMultiplier(float damage) => knockback.MultiplierFor(damage, referenceDamage);
        public float HitstunMultiplier(float damage) => hitstun.MultiplierFor(damage, referenceDamage);

        private static ImpactSettings loaded;
        private static bool triedLoading;
        private static ImpactSettings fallback;

        /// <summary>Settings from Resources, or defaults.</summary>
        public static ImpactSettings Current
        {
            get
            {
                if (!triedLoading)
                {
                    loaded = Resources.Load<ImpactSettings>(ResourceName);
                    triedLoading = true;
                }
                if (loaded != null) return loaded;
                if (fallback == null) fallback = CreateInstance<ImpactSettings>();
                return fallback;
            }
        }
    }
}
