using UnityEngine;
using UnityEngine.Serialization;

namespace GarlicGame.Data
{
    /// <summary>
    /// Ricochet tuning. Cost / wind-up: WindUpSkillConfig (top of the Inspector).
    /// Fights: Flow chain. Puzzle chains (first target a switch): rhythm segment, then quick replay.
    /// Headers say which: "Fight:" / "Puzzle:" only affect that kind of chain; the rest are shared.
    /// </summary>
    [CreateAssetMenu(fileName = "RicochetSkillConfig", menuName = "GarlicGame/Skills/Ricochet")]
    public class RicochetSkillConfig : WindUpSkillConfig
    {
        [Header("Fight: Beat")]
        [Tooltip("Hits on the steady beat before it speeds up.")]
        [FormerlySerializedAs("flowSteadyHits")]
        [SerializeField, Min(0)] private int steadyHits = 4;
        [Tooltip("Steady beat (s). Whole hop flies in this time.")]
        [FormerlySerializedAs("flowGap")]
        [SerializeField, Min(0.05f)] private float steadyBeat = 0.5f;
        [Tooltip("Beat shrink per hit after the steady hits. 0.04 = 4%.")]
        [FormerlySerializedAs("flowSpeedUpPerBounce")]
        [SerializeField, Range(0f, 0.5f)] private float speedUpPerHit = 0.04f;
        [Tooltip("Fastest beat (s).")]
        [FormerlySerializedAs("flowFastestGap")]
        [SerializeField, Min(0.05f)] private float fastestBeat = 0.3f;
        [Tooltip("Hit cap, even without a miss.")]
        [FormerlySerializedAs("flowMaxHits")]
        [SerializeField, Min(1)] private int maxHits = 30;

        [Header("Fight: Energy")]
        [Tooltip("Energy per bounce. Can't pay = that hit is the last. 0 = off.")]
        [SerializeField, Min(0f)] private float energyPerHit = 8f;

        [Header("Timed Press")]
        [Tooltip("Fights. Off = chain runs itself. Puzzles always need presses.")]
        [SerializeField] private bool requireTimedPress = true;
        [Tooltip("Attack button also counts as the press.")]
        [SerializeField] private bool attackButtonCounts = true;
        [Tooltip("Attack presses ignored this long after the chain (s).")]
        [SerializeField, Min(0f)] private float attackButtonGraceAfter = 0.3f;

        [Header("Fight: Press Windows")]
        [Tooltip("Full GOOD window, before + after the hit (game s). Hit freeze is free time.")]
        [SerializeField, Min(0f)] private float window = 0.5f;
        [Tooltip("Share of the window before the hit. 0.5 = centred; higher = more room for early presses.")]
        [SerializeField, Range(0f, 1f)] private float earlyShare = 0.6f;
        [Tooltip("Early presses per beat you may follow with another press. 0 = first early press locks out.")]
        [SerializeField, Min(0)] private int earlyRetries = 1;
        [Tooltip("PERFECT window, either side (s).")]
        [SerializeField, Min(0f)] private float perfectWindow = 0.05f;
        [Tooltip("Window shrink per hit after the steady hits. 0.2 = 20%.")]
        [FormerlySerializedAs("flowWindowShrinkPerBounce")]
        [SerializeField, Range(0f, 0.9f)] private float windowShrinkPerHit = 0.2f;
        [Tooltip("Narrowest total window (game s). 0.017 = 1 frame at 60 fps.")]
        [FormerlySerializedAs("flowTightestWindow")]
        [SerializeField, Min(0.001f)] private float tightestWindow = 0.017f;
        [Tooltip("Too-early press once the retries are used: on = a miss, off = ignored + lockout.")]
        [SerializeField] private bool earlyPressFails = false;
        [Tooltip("Lockout after a too-early press (s).")]
        [SerializeField, Min(0f)] private float earlyPressLockout = 0.2f;
        [Tooltip("PERFECT damage bonus on the next hit. 0.25 = +25%.")]
        [SerializeField, Min(0f)] private float perfectDamageBonus = 0.25f;

        [Tooltip("Perfect extends by adding 8 energy allowing repeated perfects to extend the combo")]
        [SerializeField, Min(0f)] private float energyOnPerfect = 8f;
        

        [Header("Fight: Hop (launch + parabola)")]
        [Tooltip("Launch distance per tile came from. Keep under 1.")]
        [FormerlySerializedAs("flowReboundPerTile")]
        [SerializeField, Range(0f, 0.95f)] private float reboundPerTile = 0.4f;
        [Tooltip("Shortest launch (tiles).")]
        [FormerlySerializedAs("flowMinRebound")]
        [SerializeField, Min(0f)] private float minRebound = 0.75f;
        [Tooltip("Longest launch (tiles).")]
        [FormerlySerializedAs("flowMaxRebound")]
        [SerializeField, Min(0f)] private float maxRebound = 2.5f;
        [Tooltip("Launch at least this far off the next target (deg). Stops slow, sideways hits. 0 = off.")]
        [SerializeField, Range(0f, 180f)] private float minLaunchAngleToTarget = 90f;

        [Header("Fight: Room Off Walls")]
        [Tooltip("Turn step when a wall blocks a launch, or a touch side has no room (deg). Placeholder.")]
        [SerializeField, Range(1f, 90f)] private float launchFanStep = 15f;
        [Tooltip("Most a blocked launch or touch side is turned (deg). 0 = off: a wall just shortens the launch. Placeholder.")]
        [SerializeField, Range(0f, 180f)] private float launchFanMaxTurn = 90f;
        [Tooltip("Free space needed behind a touch point for the next launch (tiles). 0 = off.")]
        [SerializeField, Min(0f)] private float minRoomBehindTouch = 0f;

        [Header("Fight: Keep Arcs Off Bodies")]
        [Tooltip("Share of the garlic's radius that must clear enemy bodies. 0 = off. No clear bend: flies through.")]
        [SerializeField, Range(0f, 1f)] private float bodyClearance = 0.7f;
        [Tooltip("Sideways step per bend tried (tiles).")]
        [SerializeField, Min(0.05f)] private float bodyBendStep = 0.4f;
        [Tooltip("Bends tried per side.")]
        [SerializeField, Min(1)] private int bodyBendSteps = 6;
        [Tooltip("Bend rejected if it touches the target more than this off-centre (deg). 0 = dead on, 90 = sideways.")]
        [SerializeField, Range(0f, 90f)] private float bendMaxArrivalAngle = 60f;

        [Header("Fight: First Hit (release rush)")]
        [Tooltip("Rush straight in on release, hit on arrival. Off = first hit on the steady beat.")]
        [SerializeField] private bool firstHitOnArrival = true;
        [Tooltip("Rush speed (tiles/s).")]
        [SerializeField, Min(0.1f)] private float launchSpeed = 16f;
        [Tooltip("Pull-back before the rush (s). 0 = none.")]
        [SerializeField, Min(0f)] private float launchPullBackTime = 0.18f;
        [Tooltip("Pull-back distance (tiles).")]
        [SerializeField, Min(0f)] private float launchPullBackDistance = 0.3f;
        [Tooltip("Earliest first hit after release (s).")]
        [SerializeField, Min(0f)] private float firstHitMinDelay = 0.15f;

        [Header("Hits")]
        [Tooltip("Damage per hit at min wind-up.")]
        [SerializeField, Min(0f)] private float damageMin = 10f;
        [Tooltip("Damage per hit at full wind-up.")]
        [SerializeField, Min(0f)] private float damageMax = 18f;
        [Tooltip("Extra damage per hit. 0.05 = +5% each.")]
        [FormerlySerializedAs("flowDamageRampPerBounce")]
        [SerializeField, Min(0f)] private float damageRampPerHit = 0.05f;
        [Tooltip("Knockback = hit speed × this, before enemy weight.")]
        [FormerlySerializedAs("flowKnockbackTransfer")]
        [SerializeField, Min(0f)] private float knockbackTransfer = 0.5f;
        [Tooltip("Knockback cap (tiles/s), before enemy weight.")]
        [FormerlySerializedAs("flowMaxKnockback")]
        [SerializeField, Min(0f)] private float maxKnockback = 20f;
        [Tooltip("Minimum knockback on every hit (tiles/s), before enemy weight. 0 = none.")]
        [SerializeField, Min(0f)] private float minKnockback = 6f;
        [Tooltip("Minimum knockback on the last hit (tiles/s).")]
        [SerializeField, Min(0f)] private float finalKnockback = 10f;
        [Tooltip("Freeze per hit (real s). Keep tiny: presses during it count as on the beat.")]
        [FormerlySerializedAs("flowHitstop")]
        [SerializeField, Min(0f)] private float hitFreeze = 0.03f;
        [Tooltip("Extra freeze on a PERFECT (real s). 0 = none.")]
        [FormerlySerializedAs("flowPerfectHitstop")]
        [SerializeField, Min(0f)] private float perfectFreeze = 0f;
        [Tooltip("Freeze on the last hit (real s).")]
        [SerializeField, Min(0f)] private float finalHitstop = 0.15f;
        [Tooltip("Fight chains: hit freeze grows this much per hit before it (0.1 = +10% each). 0 = flat.")]
        [SerializeField, Min(0f)] private float freezeEscalationPerHit = 0.1f;
        [Tooltip("Biggest escalated hit freeze, as a multiple of Hit Freeze.")]
        [SerializeField, Min(1f)] private float freezeEscalationMax = 2f;
        [Tooltip("Wind-up needed to break shields. 1 = full only.")]
        [SerializeField, Range(0f, 1f)] private float guardBreakMinCharge = 1f;
        [Tooltip("Guard worn off a blocking enemy per blocked hit that doesn't break it.")]
        [SerializeField, Min(0f)] private float guardDamage = 10f;
        [Tooltip("Damage type. Empty = untyped.")]
        [SerializeField] private DamageType damageType;
        [Tooltip("DoT on unguarded hits. Empty = none.")]
        [SerializeField] private DamageOverTimeConfig onHitDamageOverTime;
        [Tooltip("Attack tag, for switches that need one.")]
        [SerializeField] private AttackTag attackTag;

        [Header("Missing")]
        [Tooltip("Closing beat when a fight chain ends on a miss: freeze (real s). 0 = none.")]
        [SerializeField, Min(0f)] private float missFreeze = 0.08f;
        [Tooltip("On = a miss just ends the chain. Off = damage + stumble.")]
        [FormerlySerializedAs("flowMissEndsCleanly")]
        [SerializeField] private bool missEndsCleanly = true;
        [Tooltip("Stumble time (s). 0 = none.")]
        [SerializeField, Min(0f)] private float stumbleTime = 0.4f;
        [Tooltip("Stumble speed (tiles/s).")]
        [SerializeField, Min(0f)] private float stumbleSpeed = 6f;
        [Tooltip("Stumble slowdown (tiles/s²).")]
        [SerializeField, Min(0f)] private float popOffDeceleration = 30f;
        [Tooltip("Self-damage on a miss.")]
        [SerializeField, Min(0f)] private float missDamage = 5f;
        [Tooltip("Dodge out of a stumble.")]
        [SerializeField] private bool dodgeCancelsStumble = false;

        [Header("Targeting (tiles, edge to edge)")]
        [Tooltip("Hops planned in the preview.")]
        [SerializeField, Min(1)] private int previewHits = 6;
        [Tooltip("First target reach.")]
        [SerializeField, Min(0.1f)] private float firstTargetRange = 6f;
        [Tooltip("Reach per hop.")]
        [SerializeField, Min(0.1f)] private float hopRange = 4.5f;
        [Tooltip("Keys/stick aim cone (degrees).")]
        [SerializeField, Range(10f, 360f)] private float aimConeAngle = 90f;
        [Tooltip("Prefer targets ahead. 0 = nearest.")]
        [SerializeField, Range(0f, 3f)] private float forwardBias = 1f;
        [Tooltip("Hit already-hit targets again once all are hit.")]
        [SerializeField] private bool allowRevisits = true;
        [Tooltip("Lone target: bounce off and hit it again.")]
        [SerializeField] private bool bounceBackOffLoneTarget = true;
        [Tooltip("Route enemies can't walk or attack during the chain.")]
        [SerializeField] private bool pinRouteEnemies = true;
        [Tooltip("Skip targets behind walls.")]
        [SerializeField] private bool requireLineOfSight = true;
        [Tooltip("Corner grazes up to this overlap slide you past instead of stopping (tiles). 0 = walls always stop.")]
        [SerializeField, Min(0f)] private float cornerSlip = 0.3f;
        [Tooltip("Counts as touching within this gap (tiles).")]
        [SerializeField, Min(0f)] private float contactDistance = 0.5f;

        [Header("Slow Motion")]
        [Tooltip("Game speed during the chain. 1 = off.")]
        [SerializeField, Range(0.2f, 1f)] private float chainTimeScale = 0.75f;
        [Tooltip("Ease into chain slow-mo (real s).")]
        [SerializeField, Min(0f)] private float chainSlowEase = 0.15f;
        [Tooltip("Wind-up slow-mo lasts one full preview.")]
        [SerializeField] private bool slowMotionCoversPreview = true;
        [Tooltip("Extra slow-mo after the preview (real s).")]
        [SerializeField, Min(0f)] private float slowMotionAfterPreview = 0.75f;

        [Header("Ending and Cancels")]
        [Tooltip("Pop-off speed at the end (tiles/s).")]
        [SerializeField, Min(0f)] private float exitSpeed = 7f;
        [Tooltip("Invulnerable during the chain.")]
        [SerializeField] private bool invulnerableDuringChain = true;
        [Tooltip("No body collision while flying.")]
        [SerializeField] private bool noCollisionDuringChain = true;
        [Tooltip("Dodge can cancel right after a hit.")]
        [SerializeField] private bool dodgeCancelsBounce = true;
        [Tooltip("Attack can cancel right after a hit. Ignored if Attack Button Counts.")]
        [SerializeField] private bool attackCancelsBounce = true;
        [Tooltip("Other skills can cancel right after a hit.")]
        [SerializeField] private bool skillsCancelBounce = true;

        [Header("Puzzle: Chains (rhythm segment, then quick replay)")]
        [Tooltip("Puzzle hits at min wind-up.")]
        [FormerlySerializedAs("hitsMin")]
        [SerializeField, Min(1)] private int puzzleHitsMin = 2;
        [Tooltip("Puzzle hits at full wind-up.")]
        [FormerlySerializedAs("hitsMax")]
        [SerializeField, Min(1)] private int puzzleHitsMax = 6;
        [Tooltip("First switch reach.")]
        [SerializeField, Min(0.1f)] private float puzzleFirstTargetRange = 8f;
        [Tooltip("Reach per puzzle hop.")]
        [SerializeField, Min(0.1f)] private float puzzleHopRange = 7f;
        [Tooltip("Game speed during the segment. 0.05 = nearly frozen.")]
        [SerializeField, Range(0f, 1f)] private float rhythmTimeScale = 0.05f;
        [Tooltip("Release to first beat (real s).")]
        [SerializeField, Min(0.1f)] private float rhythmLeadIn = 0.6f;
        [Tooltip("Segment beat after the first (s).")]
        [FormerlySerializedAs("firstGap")]
        [SerializeField, Min(0.05f)] private float puzzleBeat = 1f;
        [Tooltip("Segment beat shrink per hit. 0.07 = 7%.")]
        [FormerlySerializedAs("speedUpPerBounce")]
        [SerializeField, Range(0f, 0.5f)] private float puzzleSpeedUp = 0.07f;
        [Tooltip("Fastest segment beat (s).")]
        [FormerlySerializedAs("fastestGap")]
        [SerializeField, Min(0.05f)] private float puzzleFastestBeat = 0.55f;
        [Tooltip("Replay dash speed (tiles/s).")]
        [SerializeField, Min(1f)] private float quickReplaySpeed = 28f;
        [Tooltip("Shortest gap between replay hits (s).")]
        [SerializeField, Min(0f)] private float quickReplayMinGap = 0.06f;
        [Tooltip("Freeze per replay hit (real s).")]
        [SerializeField, Min(0f)] private float puzzleReplayFreeze = 0.05f;

        [Header("Puzzle: Press Windows (hit or miss, no PERFECT)")]
        [Tooltip("Hit window before each segment beat (real s).")]
        [SerializeField, Min(0f)] private float puzzleWindowBefore = 0.22f;
        [Tooltip("Hit window after each segment beat (real s).")]
        [SerializeField, Min(0f)] private float puzzleWindowAfter = 0.28f;
        [Tooltip("Lockout after a too-early press (real s).")]
        [SerializeField, Min(0f)] private float puzzleEarlyPressLockout = 0.12f;

        public int SteadyHits => steadyHits;
        public float SteadyBeat => steadyBeat;
        public float SpeedUpPerHit => speedUpPerHit;
        public float FastestBeat => fastestBeat;
        public int MaxHits => maxHits;
        public float EnergyPerHit => energyPerHit;

        public bool RequireTimedPress => requireTimedPress;
        public bool AttackButtonCounts => attackButtonCounts;
        public float AttackButtonGraceAfter => attackButtonGraceAfter;
        public float Window => window;
        public float EarlyShare => earlyShare;
        public int EarlyRetries => earlyRetries;
        /// <summary>Full-size window before / after the beat (s): Window split by Early Share.</summary>
        public float WindowBefore => Player.RicochetPressWindow.Before(window, earlyShare);
        public float WindowAfter => Player.RicochetPressWindow.After(window, earlyShare);
        public float PerfectWindow => perfectWindow;
        public float WindowShrinkPerHit => windowShrinkPerHit;
        public float TightestWindow => tightestWindow;
        public bool EarlyPressFails => earlyPressFails;
        public float EarlyPressLockout => earlyPressLockout;
        public float PerfectDamageBonus => perfectDamageBonus;

        public float EnergyOnPerfect => energyOnPerfect;

        public float ReboundPerTile => reboundPerTile;
        public float MinRebound => minRebound;
        public float MaxRebound => maxRebound;
        public float MinLaunchAngleToTarget => minLaunchAngleToTarget;
        public float LaunchFanStep => launchFanStep;
        public float LaunchFanMaxTurn => launchFanMaxTurn;
        public float MinRoomBehindTouch => minRoomBehindTouch;
        public float BodyClearance => bodyClearance;
        public float BodyBendStep => bodyBendStep;
        public int BodyBendSteps => bodyBendSteps;
        public float BendMaxArrivalAngle => bendMaxArrivalAngle;

        public bool FirstHitOnArrival => firstHitOnArrival;
        public float LaunchSpeed => launchSpeed;
        public float LaunchPullBackTime => launchPullBackTime;
        public float LaunchPullBackDistance => launchPullBackDistance;
        public float FirstHitMinDelay => firstHitMinDelay;

        public float DamageMin => damageMin;
        public float DamageMax => damageMax;
        public float DamageRampPerHit => damageRampPerHit;
        public float KnockbackTransfer => knockbackTransfer;
        public float MaxKnockback => maxKnockback;
        public float MinKnockback => minKnockback;
        public float FinalKnockback => finalKnockback;
        public float HitFreeze => hitFreeze;
        public float PerfectFreeze => perfectFreeze;
        public float FinalHitstop => finalHitstop;
        public float FreezeEscalationPerHit => freezeEscalationPerHit;
        public float FreezeEscalationMax => freezeEscalationMax;
        public float MissFreeze => missFreeze;
        public float GuardBreakMinCharge => guardBreakMinCharge;
        public float GuardDamage => guardDamage;
        public DamageType DamageType => damageType;
        public DamageOverTimeConfig OnHitDamageOverTime => onHitDamageOverTime;
        public AttackTag AttackTag => attackTag;

        public bool MissEndsCleanly => missEndsCleanly;
        public float StumbleTime => stumbleTime;
        public float StumbleSpeed => stumbleSpeed;
        public float PopOffDeceleration => popOffDeceleration;
        public float MissDamage => missDamage;
        public bool DodgeCancelsStumble => dodgeCancelsStumble;

        public int PreviewHits => previewHits;
        public float FirstTargetRange => firstTargetRange;
        public float HopRange => hopRange;
        public float AimConeAngle => aimConeAngle;
        public float ForwardBias => forwardBias;
        public bool AllowRevisits => allowRevisits;
        public bool BounceBackOffLoneTarget => bounceBackOffLoneTarget;
        public bool PinRouteEnemies => pinRouteEnemies;
        public bool RequireLineOfSight => requireLineOfSight;
        public float CornerSlip => cornerSlip;
        public float ContactDistance => contactDistance;

        public float ChainTimeScale => chainTimeScale;
        public float ChainSlowEase => chainSlowEase;
        public bool SlowMotionCoversPreview => slowMotionCoversPreview;
        public float SlowMotionAfterPreview => slowMotionAfterPreview;

        public float ExitSpeed => exitSpeed;
        public bool InvulnerableDuringChain => invulnerableDuringChain;
        public bool NoCollisionDuringChain => noCollisionDuringChain;
        public bool DodgeCancelsBounce => dodgeCancelsBounce;
        public bool AttackCancelsBounce => attackCancelsBounce;
        public bool SkillsCancelBounce => skillsCancelBounce;

        public int PuzzleHitsMin => puzzleHitsMin;
        public int PuzzleHitsMax => Mathf.Max(puzzleHitsMin, puzzleHitsMax);
        public float PuzzleFirstTargetRange => puzzleFirstTargetRange;
        public float PuzzleHopRange => puzzleHopRange;
        public float RhythmTimeScale => rhythmTimeScale;
        public float RhythmLeadIn => rhythmLeadIn;
        public float PuzzleBeat => puzzleBeat;
        public float PuzzleSpeedUp => puzzleSpeedUp;
        public float PuzzleFastestBeat => puzzleFastestBeat;
        public float QuickReplaySpeed => quickReplaySpeed;
        public float QuickReplayMinGap => quickReplayMinGap;
        public float PuzzleReplayFreeze => puzzleReplayFreeze;
        public float PuzzleWindowBefore => puzzleWindowBefore;
        public float PuzzleWindowAfter => puzzleWindowAfter;
        public float PuzzleEarlyPressLockout => puzzleEarlyPressLockout;

        /// <summary>Puzzle hits for this wind-up (0..1).</summary>
        public int PuzzleHitsFor(float charge) =>
            Mathf.Max(1, Mathf.RoundToInt(Mathf.Lerp(puzzleHitsMin, PuzzleHitsMax, charge)));
    }
}
