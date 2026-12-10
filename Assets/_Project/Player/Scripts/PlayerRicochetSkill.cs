using System;
using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Player
{
    /// <summary>
    /// RICOCHET (Skill2). Wind-up shared with the other spinning tops: PlayerWindUpSkill. Numbers: RicochetSkillConfig.
    ///   Wind-up: route preview. Cursor / keys pick the first target.
    ///   Fight chain: hits on a beat, steady then faster; press on each hit; runs until a miss, empty energy or Max Hits.
    ///   Puzzle chain (first target a switch): rhythm segment, then quick replay (.Replay.cs).
    /// Press: inside the window = GOOD / PERFECT. Too early = press again (Early Retries), then ignored + lockout.
    /// Too late / none = MISS.
    /// Invulnerable during the chain. Hops only to the first target's team.
    /// Nothing here draws: RicochetSkillView reads .ViewData.
    /// Files: .Trip motion glue · .Flow beat, windows, energy, knockback · .Timing presses · .Targeting route, walls ·
    /// .Prediction / .PathPrediction wind-up preview · .Replay puzzles · .Pinning held enemies · .ViewData for views.
    /// </summary>
    public partial class PlayerRicochetSkill : PlayerWindUpSkill, IKeepsOwnBeat
    {
        [SerializeField] private RicochetSkillConfig config;

        /// <summary>Hits so far this chain.</summary>
        public int ComboCount => hitsDone;

        /// <summary>Every hit, with the count so far.</summary>
        public event Action<int> Bounced;
        /// <summary>A fight chain just ended on a miss (closing beat: views shake, sounds play).</summary>
        public event Action ChainMissed;

        private enum Motion { Trip, Stumble, Rhythm } // Rhythm: puzzle segment (.Replay.cs)

        private Motion motion;
        private float motionTime;          // game s in this motion (stumble)

        private bool puzzleChain;          // first target a switch: segment + replay
        private int hitsTotal;
        private int hitsDone;
        private Hurtbox target;            // next hit
        private Hurtbox lastHit;
        private bool lastHitWasFinal;      // for views: the big finish
        private Vector2 travelDirection = Vector2.down;

        // The beat, all Time.time (game s).
        private float beatStartTime;
        private float nextHitTime;
        private float lastImpactTime;
        private float pressLockedUntil;    // after a too-early press
        private bool awaitingLatePress;    // hit landed, no press yet

        private int planIndex;             // index in plannedRoute; -1 = off plan
        private readonly List<Hurtbox> plannedRoute = new List<Hurtbox>();
        private readonly HashSet<Hurtbox> visited = new HashSet<Hurtbox>();
        private readonly HashSet<Hurtbox> unreachable = new HashSet<Hurtbox>(); // given up on this chain
        private readonly BounceTiming timing = new BounceTiming();
        private int hopsOnPlan, hopsOffPlan; // logged at the end

        // Scratch lists, no garbage.
        private readonly List<Hurtbox> scanned = new List<Hurtbox>();
        private readonly List<Hurtbox> candidates = new List<Hurtbox>();
        private readonly List<RouteCandidate> scored = new List<RouteCandidate>();
        private readonly List<RaycastHit2D> wallHits = new List<RaycastHit2D>();

        protected override WindUpSkillConfig Settings => config;
        public override PlayerState State => PlayerState.Ricocheting;
        public override string SkillName => "Ricochet";
        protected override string FallbackActionName => "Player/Skill2";
        public override int ReadoutLine => 2;

        private bool Tripping => IsActive && motion == Motion.Trip;
        protected override bool PassThroughEnemies => motion == Motion.Trip;
        protected override bool PassThroughMarkedObjects => motion == Motion.Trip; // switches mustn't nudge us off the beat
        protected override bool NoBodyCollision => config.NoCollisionDuringChain && motion == Motion.Trip;
        public override float SpinRingAmount => Tripping || (IsActive && motion == Motion.Rhythm) ? 1f : 0f;
        protected override string WindUpStatus => $"wound {Charge * 100f:0}%";
        protected override string ActiveStatus =>
            motion == Motion.Stumble ? "stumbling"
            : motion == Motion.Rhythm ? $"rhythm {rhythm.Next}/{rhythm.Beats.Count}"
            : replaying ? $"replaying {hitsDone}/{hitsTotal}"
            : $"bouncing {hitsDone}";

        /// <summary>Committed mid-flight. Cancels only right after a hit (before pressing) or in a stumble.</summary>
        protected override bool CanActiveBeCancelledBy(PlayerState next)
        {
            if (motion == Motion.Stumble) return next == PlayerState.Dodging && config.DodgeCancelsStumble;
            if (motion == Motion.Rhythm || replaying) return false;
            if (!awaitingLatePress) return false;
            if (next == PlayerState.Dodging) return config.DodgeCancelsBounce;
            if (next == PlayerState.Attacking) return config.AttackCancelsBounce && !config.AttackButtonCounts; // attack = press
            return PlayerStateController.IsSkill(next) && config.SkillsCancelBounce;
        }

        private void OnValidate() => ConfigAutoAssign.Fill(ref config, this);

        protected override void Awake()
        {
            ConfigAutoAssign.Fill(ref config, this); // before base.Awake
            base.Awake();
            trip = new RicochetTripMotion(config, this);
            buffs = GetComponent<BuffReceiver>();
        }

        // ---------- Wind-up and launch ----------

        protected override void OnWindUpStarted() => unreachable.Clear();

        protected override void UpdateWindUp() => PlanRoute();

        protected override bool AttackButtonCountsAsPress => config.AttackButtonCounts;
        protected override float AttackButtonGraceAfter => config.AttackButtonGraceAfter;
        
        //no cast without at least energy for 1 bounce sir
        

        protected override bool CanLaunch(out string reason)
        {
            RemoveDestroyedTargets();
            reason = plannedRoute.Count == 0 ? "NO TARGET" : null;
            return plannedRoute.Count > 0;
        }

        protected override void Launch()
        {
            puzzleChain = IsPuzzleChain(plannedRoute[0]);
            hitsTotal = puzzleChain ? config.PuzzleHitsFor(Charge) : config.MaxHits;
            if (plannedRoute.Count > hitsTotal) plannedRoute.RemoveRange(hitsTotal, plannedRoute.Count - hitsTotal);
            beatWindowScale = landedWindowScale = 1f;
            hitsDone = 0;
            hopsOnPlan = hopsOffPlan = 0;
            visited.Clear();
            unreachable.Clear();
            lastHit = null;
            lastImpactTime = Time.time;
            pressLockedUntil = 0f;
            awaitingLatePress = false;
            timing.Reset();
            perfectBonusReady = false;
            missWasLate = false;
            lateReported = false;
            replaying = false;
            replayEndsInMiss = false;
            GameLog.Write(LogCategory.Skills, $"Ricochet launch: {plannedRoute.Count} planned, " +
                (puzzleChain ? $"puzzle chain, {hitsTotal} hits" : "fight chain"), this);
            if (puzzleChain)
            {
                StartRhythmSegment(); // .Replay.cs: chain starts after the segment
                return;
            }
            SetInvulnerable(config.InvulnerableDuringChain);
            AskEnemiesToHoldFire(true);
            BeginChain();
        }

        // Enemy target this player is known by (CombatTarget), for Hold Fire.
        private Transform holdFireTarget;

        /// <summary>Fight chain: enemies don't start new attacks on us (Encounter Pacing decides if they listen).</summary>
        private void AskEnemiesToHoldFire(bool ask)
        {
            if (ask)
            {
                CombatTarget me = GetComponentInParent<CombatTarget>();
                holdFireTarget = me != null ? me.transform : transform;
                HoldFire.Begin(holdFireTarget, this);
                GameLog.Write(LogCategory.Skills, "Ricochet chain: enemies asked to hold fire", this);
                return;
            }
            if (holdFireTarget == null) return;
            HoldFire.End(holdFireTarget, this);
            holdFireTarget = null;
        }

        /// <summary>First target a world object (switch) = puzzle chain.</summary>
        private static bool IsPuzzleChain(Hurtbox first) => first != null && first.Team == Team.World;

        /// <summary>Off toward the first target. Fights: at launch. Puzzles: after the segment.</summary>
        private void BeginChain()
        {
            chainSlowStart = Time.unscaledTime;
            tripVelocity = Vector2.zero;
            if (config.ChainTimeScale < 0.999f && !replaying)
                GameLog.Write(LogCategory.Skills, $"Ricochet chain slow motion: x{config.ChainTimeScale:0.##}", this);

            motion = Motion.Trip;
            planIndex = 0;
            target = plannedRoute[0];
            routeTeam = target.Team; // later picks stay on this team
            GameLog.Write(LogCategory.Skills, $"Ricochet chain: {routeTeam} targets, first {target.name}", this);
            PinRoute();
            if (replaying)
            {
                ScheduleBeat(Time.time + QuickGap(target)); // .Replay.cs: straight dash
                return;
            }
            ScheduleBeat(Time.time + (config.FirstHitOnArrival ? FirstHitDelay(target, FeetCenter) : Gap(0)));
            StartTrip(TripKind.Launch, AimDirection);
        }

        protected override void OnStopped()
        {
            if (hopsOnPlan + hopsOffPlan > 0)
                GameLog.Write(LogCategory.Skills, $"Ricochet route: {hopsOnPlan}/{hopsOnPlan + hopsOffPlan} hops as previewed" +
                    (hopsOffPlan > 0 ? $", {hopsOffPlan} re-picked" : ""), this);
            hopsOnPlan = hopsOffPlan = 0;
            AskEnemiesToHoldFire(false);
            ReleasePins();
            target = null;
            awaitingLatePress = false;
            replaying = false;
        }

        // ---------- The chain (physics steps) ----------

        protected override void FixedUpdateActive(float dt)
        {
            motionTime += dt;
            if (motion == Motion.Rhythm)
            {
                body.linearVelocity = Vector2.zero; // rooted during the segment
                return;
            }
            if (motion == Motion.Trip)
            {
                TripStep(dt);
                return;
            }

            // Stumble.
            body.linearVelocity = Vector2.MoveTowards(body.linearVelocity, Vector2.zero, config.PopOffDeceleration * dt);
            if (motionTime >= config.StumbleTime) EndSkill();
        }

        /// <summary>Next hit lands at `hitTime`.</summary>
        private void ScheduleBeat(float hitTime)
        {
            beatStartTime = Time.time;
            nextHitTime = hitTime;
            beatWindowScale = WindowScaleFor(hitsDone); // .Flow.cs
            GameLog.Write(LogCategory.Timing, $"Ricochet beat: hit {hitsDone + 1} in {hitTime - Time.time:0.00}s" +
                (Fighting ? $", window {(UpcomingWindowBefore + UpcomingWindowAfter) * 1000f:0}ms: " +
                            $"opens {UpcomingWindowBefore * 1000f:0}ms before, closes {UpcomingWindowAfter * 1000f:0}ms after" : ""), this);
        }

        /// <summary>F1 overlay.</summary>
        protected override void AppendSkillDebug(System.Text.StringBuilder into)
        {
            into.Append("motion: ").Append(motion).Append(replaying ? " (replay)" : "").Append("   hits: ").Append(hitsDone)
                .AppendLine(puzzleChain ? $"/{hitsTotal}" : "");
            if (motion == Motion.Rhythm)
                into.Append("segment: beat ").Append(rhythm.Next + 1).Append('/').Append(rhythm.Beats.Count).Append("   clock ")
                    .Append(rhythm.Clock.ToString("0.00")).Append("s   landed ").AppendLine(rhythm.Landed.ToString());
            if (motion != Motion.Trip) return;
            into.Append("next hit in: ").Append((nextHitTime - Time.time).ToString("0.00")).Append("s of ")
                .Append((nextHitTime - beatStartTime).ToString("0.00")).AppendLine("s");
            into.Append("target: ").Append(target != null ? target.name : "-")
                .Append("   team: ").AppendLine(routeTeam?.ToString() ?? "any");
            into.Append("time scale: ").Append(Time.timeScale.ToString("0.00"))
                .Append("   corner slips: ").Append(cornerSlips.ToString())
                .Append("   steered launches: ").AppendLine(steeredLaunches.ToString());
            into.Append("arcs bent around bodies: ").Append(bodyBends)
                .Append("   through bodies: ").AppendLine(bodyPassThroughs.ToString());
            into.Append("stopped at a wall: ").Append(wallStops)
                .Append("   launches turned off walls: ").Append(turnedLaunches)
                .Append("   touch sides skipped: ").AppendLine(touchSidesSkipped.ToString());
            into.Append("press: ").Append(timing.Pressed ? "counted" : timing.Failed ? "ruined (early)"
                : awaitingLatePress ? "LATE WINDOW OPEN" : Time.time < pressLockedUntil ? "locked (early)" : "waiting")
                .AppendLine(perfectBonusReady ? $"   PERFECT bonus +{config.PerfectDamageBonus * 100f:0}%" : "");
            into.Append("speed: ").Append(body.linearVelocity.magnitude.ToString("0.0")).Append(" tiles/s")
                .AppendLine(BodyCollisionIsOff ? "   collision: off" : "");
            AppendFlowDebug(into); // .Flow.cs
        }

        /// <summary>On the beat: hit if touching, else re-aim.</summary>
        private void HitOnBeat()
        {
            if (EdgeDistance(bodyCollider, target.Collider) <= config.ContactDistance)
            {
                Impact();
                return;
            }

            GameLog.Write(LogCategory.Skills, $"Ricochet MISSED CONTACT with {target.name} " +
                $"({EdgeDistance(bodyCollider, target.Collider):0.00} tiles, needs {config.ContactDistance:0.##}): rerouting", this);
            unreachable.Add(target);
            if (!PickReplacement()) return;
            ScheduleBeat(Time.time + config.FastestBeat);
            StartTrip(TripKind.Reroute, travelDirection);
        }

        private void Impact()
        {
            float now = Time.time;
            Hurtbox struck = target;
            int index = hitsDone;

            // Decide now if another bounce follows: the last hit gets the big finish.
            Hurtbox next = null;
            int nextPlanIndex = -1;
            if (index + 1 < hitsTotal) next = ChooseNext(struck, out nextPlanIndex);
            bool final = next == null;
            if (!final && !CanAffordNextHop()) final = true; // .Flow.cs: out of energy

            HitOutcome outcome = DealHit(struck, index, final);
            if (outcome == HitOutcome.Ignored)
            {
                GameLog.Write(LogCategory.Skills, $"Ricochet: {struck.name} ignored the hit: rerouting", this);
                unreachable.Add(struck);
                if (!PickReplacement()) return;
                ScheduleBeat(now + config.FastestBeat);
                StartTrip(TripKind.Reroute, travelDirection);
                return;
            }

            // The hit killed the next target: pick again, or this is the last hit.
            if (!final && !IsTargetable(next))
            {
                next = ChooseNext(struck, out nextPlanIndex);
                if (next == null)
                {
                    final = true;
                    if (outcome == HitOutcome.Hit) Freeze(config.FinalHitstop, "last hit");
                    GameLog.Write(LogCategory.Skills, "Ricochet: hit took out the next target, nothing left: last hit", this);
                }
            }

            hitsDone++;
            GameLog.Write(LogCategory.Skills, $"Ricochet hit {hitsDone} on {struck.name}: {outcome}" + (final ? " (last)" : ""), this);
            visited.Add(struck);
            lastHit = struck;
            lastImpactTime = now;
            landedWindowScale = beatWindowScale; // late press judged with this hit's window
            lastHitWasFinal = final;
            SafeEvent.Raise(Bounced, hitsDone, this);

            if (final)
            {
                Finish(struck);
                return;
            }

            PayForNextHop(); // .Flow.cs
            Vector2 carom = RicochetRules.CaromDirection(travelDirection, FeetCenter, TargetCenter(struck));
            target = next;
            Pin(target);
            planIndex = nextPlanIndex;
            if (replaying) ScheduleBeat(now + QuickGap(target)); // .Replay.cs
            else
            {
                ScheduleBeat(now + Gap(hitsDone));
                StartTrip(TripKind.AfterHit, carom);
            }

            if (!config.RequireTimedPress || replaying)
            {
                timing.Reset();
                return;
            }
            if (AutoPerfect) // cheat or buff: dead-on press
            {
                Record(0f, Verdict.Perfect);
                Confirm(Verdict.Perfect, TargetCenter(struck), alreadyAnnounced: false);
                timing.Reset();
                return;
            }
            switch (timing.AtImpact())
            {
                case ImpactDecision.Continue:
                    Confirm(pendingVerdict, TargetCenter(struck), alreadyAnnounced: true); // judged at the press; burst now
                    timing.Reset();
                    break;
                case ImpactDecision.Fail:
                    missWasLate = false;
                    Miss("EARLY");
                    break;
                default:
                    awaitingLatePress = true;
                    break;
            }
        }

        private HitOutcome DealHit(Hurtbox struck, int index, bool final)
        {
            float damage = Mathf.Lerp(config.DamageMin, config.DamageMax, Charge) * (1f + config.DamageRampPerHit * index);
            if (perfectBonusReady)
            {
                damage *= 1f + config.PerfectDamageBonus;
                perfectBonusReady = false;
                GameLog.Write(LogCategory.Skills, $"Ricochet PERFECT bonus: hit {index + 1} " +
                    $"+{config.PerfectDamageBonus * 100f:0}% -> {damage:0.#}", this);
            }
            var hit = new HitInfo
            {
                Damage = damage,
                KnockbackDirection = travelDirection,
                KnockbackSpeed = replaying ? (final ? config.FinalKnockback : 0f) : Knockback(final), // .Flow.cs
                AttackerTeam = OwnTeam,
                Source = gameObject,
                Origin = transform.position, // for guards
                BreaksGuard = Charge >= config.GuardBreakMinCharge,
                GuardDamage = config.GuardDamage,
                Type = config.DamageType,
                ApplyDamageOverTime = config.OnHitDamageOverTime,
                Tag = config.AttackTag,
            };

            HitOutcome outcome = struck.TryReceiveHit(hit);
            // Fixed freeze, not RequestForHit: part of the beat.
            if (outcome == HitOutcome.Hit)
                Freeze(final ? config.FinalHitstop : replaying ? config.PuzzleReplayFreeze : EscalatedHitFreeze(),
                    final ? "last hit" : replaying ? "puzzle replay" : $"hit {hitsDone + 1}");
            return outcome;
        }

        /// <summary>Target died mid-flight: re-aim, same beat. False = chain ended.</summary>
        private bool Reroute()
        {
            if (!PickReplacement()) return false;
            StartTrip(TripKind.Reroute, travelDirection);
            return true;
        }

        /// <summary>New target from here. None: finish.</summary>
        private bool PickReplacement()
        {
            Hurtbox next = PickNextTarget(bodyCollider, FeetCenter, travelDirection, lastHit, visited);
            if (next == null)
            {
                Finish(lastHit);
                return false;
            }
            target = next;
            Pin(target);
            planIndex = -1;
            return true;
        }

        /// <summary>Late, none, or too early (Early Press Fails). Ends cleanly, or damage + stumble.</summary>
        private void Miss(string label)
        {
            ShowResult(label, ResultKind.Miss);
            lateReported = false;
            SetInvulnerable(false);
            AskEnemiesToHoldFire(false); // stumbling: fair game again (after the grace)
            if (!puzzleChain) ClosingBeat();
            awaitingLatePress = false;
            target = null;
            if (config.MissEndsCleanly)
            {
                GameLog.Write(LogCategory.Skills, $"Ricochet ended on a miss after {hitsDone} hits " +
                    $"(window {config.Window * beatWindowScale * 1000f:0}ms)", this);
                Finish(lastHit);
                return;
            }
            HurtSelf(config.MissDamage);
            if (!IsActive) return; // died from it

            if (config.StumbleTime <= 0f)
            {
                Finish(lastHit);
                return;
            }
            motion = Motion.Stumble;
            motionTime = 0f;
            body.linearVelocity = AwayFrom(lastHit) * config.StumbleSpeed;
        }

        /// <summary>Done: pop off, control back, momentum kept.</summary>
        private void Finish(Hurtbox popOffFrom)
        {
            if (replaying && replayEndsInMiss)
            {
                StumbleOff(popOffFrom); // replay reached the missed beat
                return;
            }
            body.linearVelocity = AwayFrom(popOffFrom) * config.ExitSpeed;
            EndSkill();
        }
    }
}
