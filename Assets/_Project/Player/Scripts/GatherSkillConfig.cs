using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// Gather: hold to aim, release to throw a vortex. It lands, drags enemies to its centre, then lets go;
    /// caught enemies are staggered a moment after. Sets up a ricochet. Wind-up / cost sections from WindUpSkillConfig.
    /// </summary>
    [CreateAssetMenu(fileName = "GatherSkillConfig", menuName = "GarlicGame/Player/Gather Skill Config")]
    public class GatherSkillConfig : WindUpSkillConfig
    {
        [Header("Throw")]
        [Tooltip("Farthest throw (tiles). Stick / keys always throw this far; the cursor picks a spot up to it.")]
        [SerializeField, Min(0.5f)] private float throwRange = 6f;
        [Tooltip("Flight speed to the spot (tiles/s). Walls stop it early.")]
        [SerializeField, Min(0.5f)] private float throwSpeed = 16f;
        [Tooltip("Locked after the throw (s), before you can move.")]
        [SerializeField, Min(0f)] private float throwRecovery = 0.15f;

        [Header("Vortex")]
        [Tooltip("Reach (tiles, from the centre).")]
        [SerializeField, Min(0.5f)] private float pullRadius = 3.5f;
        [Tooltip("Caught enemies stop this close to the centre (tiles).")]
        [SerializeField, Min(0f)] private float coreRadius = 0.6f;
        [Tooltip("Pull speed (tiles/s), before enemy weight.")]
        [SerializeField, Min(0f)] private float pullSpeed = 8f;
        [Tooltip("Vortex lasts (s).")]
        [SerializeField, Min(0.05f)] private float duration = 1.2f;
        [Tooltip("Caught enemies stay stunned this long after it ends (s).")]
        [SerializeField, Min(0f)] private float stagger = 0.8f;
        [Tooltip("Heavier enemies pulled slower (stats' Knockback Multiplier). Weight 0 (boss) never moves.")]
        [SerializeField] private bool useEnemyWeight = true;
        [Tooltip("Walls between the vortex and an enemy block the pull.")]
        [SerializeField] private bool requireLineOfSight = true;

        public GatherSkillConfig()
        {
            energyCost = 25f;
            cooldown = 4f;
            minWindUpTime = 0f;   // a tap throws straight away
            windUpTimeScale = 0.5f; // gentle slow-mo while aiming
            maxSlowMotionTime = 1.5f;
        }

        public float ThrowRange => throwRange;
        public float ThrowSpeed => throwSpeed;
        public float ThrowRecovery => throwRecovery;
        public float PullRadius => pullRadius;
        public float CoreRadius => coreRadius;
        public float PullSpeed => pullSpeed;
        public float Duration => duration;
        public float Stagger => stagger;
        public bool UseEnemyWeight => useEnemyWeight;
        public bool RequireLineOfSight => requireLineOfSight;
    }
}
