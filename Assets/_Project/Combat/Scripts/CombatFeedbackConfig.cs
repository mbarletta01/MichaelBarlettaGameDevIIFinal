using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// Hit juice: shake and sparks (CombatFeedback). Cosmetic only; tune freely.
    /// Shake in tiles (0.05 ≈ 1.5 px).
    /// </summary>
    [CreateAssetMenu(fileName = "CombatFeedbackConfig", menuName = "GarlicGame/Combat/Combat Feedback Config")]
    public class CombatFeedbackConfig : ScriptableObject
    {
        [Header("Camera Shake (tiles; 0 = none)")]
        [SerializeField, Min(0f)] private float shakeOnEnemyHit = 0.04f;
        [SerializeField, Min(0f)] private float shakeOnPlayerHit = 0.16f;
        [SerializeField, Min(0f)] private float shakeOnBlock = 0.03f;
        [SerializeField, Min(0f)] private float shakeOnPerfectGuard = 0.08f;
        [SerializeField, Min(0f)] private float shakeOnKill = 0.1f;
        [SerializeField, Min(0f)] private float shakeOnBlast = 0.22f;
        [Tooltip("Shake length (s). Overlaps add.")]
        [SerializeField, Min(0.02f)] private float shakeDuration = 0.18f;
        [Tooltip("1 = along knockback; 0 = random.")]
        [SerializeField, Range(0f, 1f)] private float shakeDirectionality = 0.7f;
        [Tooltip("Shake through hitstop (real time). Off: plays after.")]
        [SerializeField] private bool shakeDuringHitstop = true;

        [Header("Kills (an enemy dies; not players)")]
        [Tooltip("Extra freeze on top of the hit's own (real s). 0 = none.")]
        [SerializeField, Min(0f)] private float killFreeze = 0.06f;
        [Tooltip("Camera punch-in on a kill (0.03 = 3% closer). 0 = none. Scaled by Camera Motion option.")]
        [SerializeField, Min(0f)] private float killPunch = 0.03f;
        [Tooltip("Kill punch length (real s).")]
        [SerializeField, Min(0.01f)] private float killPunchTime = 0.18f;

        [Header("Room cleared (last enemy of a RoomEncounter down)")]
        [Tooltip("Freeze instead of the kill freeze (real s). 0 = none.")]
        [SerializeField, Min(0f)] private float clearedFreeze = 0.15f;
        [Tooltip("Slow motion after the freeze: game speed (0.35 = 35%). 1 = none.")]
        [SerializeField, Range(0.05f, 1f)] private float clearedSlowScale = 0.35f;
        [Tooltip("Slow motion length after the freeze (real s). 0 = none.")]
        [SerializeField, Min(0f)] private float clearedSlowSeconds = 0.5f;
        [Tooltip("Camera punch-in on the last kill. Replaces the kill punch. 0 = none.")]
        [SerializeField, Min(0f)] private float clearedPunch = 0.06f;
        [Tooltip("Room-cleared punch length (real s).")]
        [SerializeField, Min(0.01f)] private float clearedPunchTime = 0.35f;

        [Header("Guard Break (an enemy's guard breaks: GuardMeter)")]
        [Tooltip("Freeze (real s). 0 = none.")]
        [SerializeField, Min(0f)] private float guardBreakFreeze = 0.1f;
        [Tooltip("Camera shake (tiles). Scaled by the Screen Shake option. 0 = none.")]
        [SerializeField, Min(0f)] private float shakeOnGuardBreak = 0.14f;
        [Tooltip("Sparks. 0 = none.")]
        [SerializeField, Min(0)] private int sparksOnGuardBreak = 20;
        [Tooltip("Reduce Flashing option: share of the sparks kept. 0 = none, 1 = all.")]
        [SerializeField, Range(0f, 1f)] private float guardBreakSparksReduced = 0.4f;
        [SerializeField] private Color guardBreakColor = new Color(1f, 0.85f, 0.3f, 1f);

        [Header("Hit Shudder (the one you hit shakes on the spot during the freeze-frame)")]
        [Tooltip("Struck sprite jolt (tiles, 0.03 = 1 px). Makes a freeze read as impact. 0 = off.")]
        [SerializeField, Min(0f)] private float shudderAmount = 0.09f;
        [Tooltip("Shudder length (real s). ~freeze-frame plus a bit.")]
        [SerializeField, Min(0.02f)] private float shudderTime = 0.14f;
        [Tooltip("Seconds per jolt. Lower = faster buzz.")]
        [SerializeField, Min(0.01f)] private float shudderPeriod = 0.03f;

        [Header("Sparks (count per event; 0 = none)")]
        [SerializeField, Min(0)] private int sparksOnEnemyHit = 6;
        [SerializeField, Min(0)] private int sparksOnPlayerHit = 8;
        [SerializeField, Min(0)] private int sparksOnBlock = 4;
        [SerializeField, Min(0)] private int sparksOnPerfectGuard = 12;
        [SerializeField, Min(0)] private int sparksOnKill = 16;
        [SerializeField, Min(0)] private int sparksOnBlast = 24;

        [Header("Spark Look")]
        [Tooltip("Spark start speed range (tiles/s).")]
        [SerializeField] private Vector2 sparkSpeed = new Vector2(4f, 9f);
        [Tooltip("Spark deceleration (tiles/s²). Low = long streaks.")]
        [SerializeField, Min(0f)] private float sparkDrag = 14f;
        [SerializeField, Min(0.02f)] private float sparkLifetime = 0.28f;
        [Tooltip("Spark streak length (tiles).")]
        [SerializeField, Min(0.01f)] private float sparkSize = 0.16f;
        [Tooltip("Spark spray angle (deg) around knockback. 360 = all around.")]
        [SerializeField, Range(10f, 360f)] private float sparkSpread = 90f;
        [Tooltip("Kill / blast burst size vs a hit.")]
        [SerializeField, Min(0.1f)] private float burstSizeMultiplier = 1.5f;

        [Header("Spark Colours")]
        [SerializeField] private Color enemyHitColor = new Color(1f, 0.95f, 0.7f, 1f);
        [SerializeField] private Color playerHitColor = new Color(1f, 0.3f, 0.3f, 1f);
        [SerializeField] private Color blockColor = new Color(0.6f, 0.8f, 1f, 1f);
        [SerializeField] private Color perfectGuardColor = new Color(1f, 1f, 0.4f, 1f);
        [SerializeField] private Color killColor = Color.white;
        [SerializeField] private Color blastColor = new Color(1f, 0.6f, 0.2f, 1f);

        public float ShakeOnEnemyHit => shakeOnEnemyHit;
        public float ShakeOnPlayerHit => shakeOnPlayerHit;
        public float ShakeOnBlock => shakeOnBlock;
        public float ShakeOnPerfectGuard => shakeOnPerfectGuard;
        public float ShakeOnKill => shakeOnKill;
        public float ShakeOnBlast => shakeOnBlast;
        public float ShakeDuration => shakeDuration;
        public float ShakeDirectionality => shakeDirectionality;
        public bool ShakeDuringHitstop => shakeDuringHitstop;
        public float KillFreeze => killFreeze;
        public float KillPunch => killPunch;
        public float KillPunchTime => killPunchTime;
        public float ClearedFreeze => clearedFreeze;
        public float ClearedSlowScale => clearedSlowScale;
        public float ClearedSlowSeconds => clearedSlowSeconds;
        public float ClearedPunch => clearedPunch;
        public float ClearedPunchTime => clearedPunchTime;
        public float GuardBreakFreeze => guardBreakFreeze;
        public float ShakeOnGuardBreak => shakeOnGuardBreak;
        public int SparksOnGuardBreak => sparksOnGuardBreak;
        public float GuardBreakSparksReduced => guardBreakSparksReduced;
        public Color GuardBreakColor => guardBreakColor;
        public float ShudderAmount => shudderAmount;
        public float ShudderTime => shudderTime;
        public float ShudderPeriod => shudderPeriod;

        public int SparksOnEnemyHit => sparksOnEnemyHit;
        public int SparksOnPlayerHit => sparksOnPlayerHit;
        public int SparksOnBlock => sparksOnBlock;
        public int SparksOnPerfectGuard => sparksOnPerfectGuard;
        public int SparksOnKill => sparksOnKill;
        public int SparksOnBlast => sparksOnBlast;

        public Vector2 SparkSpeed => sparkSpeed;
        public float SparkDrag => sparkDrag;
        public float SparkLifetime => sparkLifetime;
        public float SparkSize => sparkSize;
        public float SparkSpread => sparkSpread;
        public float BurstSizeMultiplier => burstSizeMultiplier;

        public Color EnemyHitColor => enemyHitColor;
        public Color PlayerHitColor => playerHitColor;
        public Color BlockColor => blockColor;
        public Color PerfectGuardColor => perfectGuardColor;
        public Color KillColor => killColor;
        public Color BlastColor => blastColor;
    }
}
