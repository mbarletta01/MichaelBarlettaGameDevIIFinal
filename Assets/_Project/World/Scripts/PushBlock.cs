using System;
using System.Collections.Generic;
using System.Text;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;
using UnityEngine.Serialization;

namespace GarlicGame.World
{
    /// <summary>
    /// A block you push and pull with hits. Moves on the tile grid (PushRules):
    ///   pushed (hammer, Smash): away from the hit; a light hit = one tile, a heavy hit = slides until stopped.
    ///   pulled (whip crack, Lash): toward the puller, until it's next to them.
    /// Stops at anything solid: walls, closed gates, blocks, breakables, soft ground, characters.
    /// Sliding into an enemy after moving a tile hurts it. Not remembered: back in place when the room reloads.
    /// </summary>
    [RequireComponent(typeof(Hurtbox), typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class PushBlock : MonoBehaviour, IAutoTargetRules, IDebugInfo
    {
        private static readonly ContactFilter2D SolidOnly = new ContactFilter2D { useTriggers = false };

        [SerializeField] private PushBlockConfig config;

        [Tooltip("Which hits push it. Usually Only Attacks = Smash.")]
        [FormerlySerializedAs("filter")]
        [SerializeField] private HitFilter pushFilter = new HitFilter();

        [Tooltip("Hits can pull it toward the attacker. Set Pull Filter too (empty = every hit pulls).")]
        [SerializeField] private bool canBePulled;
        [Tooltip("Which hits pull it. Usually Only Attacks = Lash.")]
        [SerializeField] private HitFilter pullFilter = new HitFilter();

        private enum Motion { Push, Slide, Pull }

        private Hurtbox hurtbox;
        private Rigidbody2D body;
        private BoxCollider2D box;
        private readonly List<Collider2D> overlaps = new List<Collider2D>();

        private Vector2Int cell, direction;
        private int stepsLeft, tilesMoved;
        private Motion motion;
        private bool moving;
        private Vector2 stepFrom;  // where this cell step started
        private float stepElapsed; // game s into this step
        private float lastPushAt = float.NegativeInfinity;
        private Team pushedByTeam;
        private string lastResult = "not pushed yet";

        public PushBlockConfig Config => config;
        public Vector2Int Cell => cell;
        public bool IsMoving => moving;

        /// <summary>A push that couldn't move it (view shakes).</summary>
        public event Action<PushBlock> Blocked;

        public bool CanBeAutoTargeted => false; // hit it on purpose
        public bool OncePerChain => true;
        public string DebugTitle => name;

        private void Awake()
        {
            ConfigAutoAssign.Fill(ref config, this);
            hurtbox = GetComponent<Hurtbox>();
            body = GetComponent<Rigidbody2D>();
            box = GetComponent<BoxCollider2D>();
            // Snap to the grid it was placed on.
            cell = PushRules.CellAt((Vector2)transform.position + Vector2.up * 0.5f);
            transform.position = PushRules.FeetOf(cell);
        }

        private void OnValidate() => ConfigAutoAssign.Fill(ref config, this);

        private void OnEnable()
        {
            hurtbox.Hit += OnHit;
            WorldDebugList.Join(this);
        }

        private void OnDisable()
        {
            hurtbox.Hit -= OnHit;
            WorldDebugList.Leave(this);
        }

        private void OnHit(HitInfo hit)
        {
            if (config == null) return;
            string attacker = hit.Tag != null ? hit.Tag.name : hit.Source != null ? hit.Source.name : hit.AttackerTeam.ToString();
            bool pulls = canBePulled && hit.Source != null && pullFilter.Accepts(hit, out _) && (!hit.Heavy || config.HeavyHitsPull);
            if (!pulls && !pushFilter.Accepts(hit, out string why))
            {
                GameLog.Write(LogCategory.World, $"{name} ignored a hit from {attacker}: {why}", this);
                return;
            }
            if (moving || Time.time - lastPushAt < config.RehitCooldown) return;

            if (pulls)
            {
                // Toward the puller, until next to them.
                Vector2Int pullerCell = PushRules.CellAt(hit.Source.transform.position);
                direction = PushRules.Snap(PushRules.CenterOf(pullerCell) - PushRules.CenterOf(cell));
                Begin(Motion.Pull, PushRules.PullSteps(cell, pullerCell, direction), hit);
                return;
            }

            // Away from the hit: its knockback direction, else from the attacker.
            Vector2 push = hit.KnockbackDirection;
            if (push.sqrMagnitude < 0.0001f && hit.Source != null) push = PushRules.CenterOf(cell) - (Vector2)hit.Source.transform.position;
            direction = PushRules.Snap(push);
            Begin(hit.Heavy ? Motion.Slide : Motion.Push, PushRules.Steps(hit.Heavy, config.MaxSlideTiles), hit);
        }

        private void Begin(Motion kind, int steps, HitInfo hit)
        {
            if (direction == Vector2Int.zero || steps <= 0) return; // pulled while already next to you
            lastPushAt = Time.time;
            motion = kind;
            pushedByTeam = hit.AttackerTeam;
            stepsLeft = steps;
            tilesMoved = 0;
            if (TryStartStep(out Collider2D blocker)) return;
            lastResult = $"{Verb} {DirectionName} blocked by {Describe(blocker)}";
            GameLog.Write(LogCategory.World, $"{name} can't move {DirectionName}: {Describe(blocker)} in the way", this);
            SafeEvent.Raise(Blocked, this, this);
        }

        private string Verb => motion == Motion.Pull ? "pull" : motion == Motion.Slide ? "slam" : "push";

        private float Speed => motion == Motion.Pull ? config.PullSpeed : config.SlideSpeed;

        private void FixedUpdate()
        {
            if (!moving) return;
            Vector2 target = PushRules.FeetOf(cell + direction);
            stepElapsed += Time.fixedDeltaTime;
            Vector2 next = motion == Motion.Push ? NudgePosition(target) : Vector2.MoveTowards(body.position, target, Speed * Time.fixedDeltaTime);
            body.MovePosition(next);
            if ((next - target).sqrMagnitude > 0.000001f) return;

            // Arrived in the next cell.
            cell += direction;
            tilesMoved++;
            stepsLeft--;
            moving = false;
            Collider2D stoppedBy = null;
            if (stepsLeft > 0)
            {
                if (TryStartStep(out stoppedBy)) return; // keep sliding
                Impact(stoppedBy);
            }
            string moved = motion == Motion.Pull ? "pulled" : motion == Motion.Slide ? "slid" : "pushed";
            lastResult = $"{moved} {tilesMoved} tile(s) {DirectionName}" +
                         (stoppedBy != null ? $", stopped by {Describe(stoppedBy)}" : "");
            GameLog.Write(LogCategory.World, $"{name} {lastResult}", this);
        }

        /// <summary>Light hit: eased over Nudge Time (fast start, soft stop), not constant speed.</summary>
        private Vector2 NudgePosition(Vector2 target)
        {
            float t = config.NudgeTime > 0f ? stepElapsed / config.NudgeTime : 1f;
            return t >= 1f ? target : Vector2.Lerp(stepFrom, target, config.NudgeProgress(t));
        }

        /// <summary>Start moving one cell if it's free.</summary>
        private bool TryStartStep(out Collider2D blocker)
        {
            blocker = FirstSolidIn(cell + direction);
            moving = blocker == null;
            stepFrom = body.position;
            stepElapsed = 0f;
            return moving;
        }

        private Collider2D FirstSolidIn(Vector2Int target)
        {
            overlaps.Clear();
            Vector2 size = Vector2.one * config.Clearance;
            Physics2D.OverlapBox(PushRules.CenterOf(target), size, 0f, SolidOnly, overlaps);
            foreach (Collider2D c in overlaps)
                if (c != null && c != box && !c.isTrigger) return c;
            return null;
        }

        /// <summary>Ran into an enemy while moving: hit it.</summary>
        private void Impact(Collider2D blocker)
        {
            if (tilesMoved == 0 || config.ImpactDamage <= 0f) return;
            Hurtbox target = blocker.GetComponentInParent<Hurtbox>();
            if (target == null || target.Team == Team.World || target.Team == pushedByTeam) return;
            target.TryReceiveHit(new HitInfo
            {
                Damage = config.ImpactDamage,
                KnockbackDirection = direction,
                KnockbackSpeed = config.ImpactKnockback,
                AttackerTeam = pushedByTeam,
                Source = gameObject,
                Origin = PushRules.CenterOf(cell),
            });
            GameLog.Write(LogCategory.World, $"{name} ran into {target.name}: {config.ImpactDamage:0.#} damage", this);
        }

        private string DirectionName =>
            direction == Vector2Int.up ? "up" : direction == Vector2Int.down ? "down" : direction == Vector2Int.left ? "left" : "right";

        private static string Describe(Collider2D c) => c == null ? "nothing" : c.attachedRigidbody != null ? c.attachedRigidbody.name : c.name;

        public void AppendDebugInfo(StringBuilder into)
        {
            into.Append("cell: ").Append(cell.x).Append(", ").Append(cell.y).AppendLine(moving ? $"   moving {DirectionName}" : "");
            into.Append("last: ").AppendLine(lastResult);
            into.Append("pushed by: ").AppendLine(pushFilter.Describe());
            into.Append("pulled by: ").AppendLine(canBePulled ? pullFilter.Describe() : "nothing");
        }
    }
}
