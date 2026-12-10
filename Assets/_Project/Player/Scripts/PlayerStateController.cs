using System;
using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Player
{
    /// <summary>Current player activity. One at a time.</summary>
    public enum PlayerState
    {
        Normal,    // walking / idle — free movement
        Dodging,   // includes dodge recovery
        Attacking,
        Guarding,  // can still walk (slowly); see PlayerGuard
        Charging,  // retired charged cone (off; slam lives on as hammer heavy)
        Ricocheting,  // ricochet: wind-up, bouncing, miss stumble
        Pinballing,   // pinball: wind-up, then flying
        Spinning,     // spin: wind-up, steerable spin, topple
        Hitstun,      // got hit; can not act
        Interacting,  // NPC / shop: movement and combat locked
        Dead,         // health 0 (game over): locked until reload
        HeavyCharging, // charging the weapon heavy: slow walk, aiming
        Falling,       // dropping into a pit (PitFaller): locked until back on safe ground
        Gathering,     // gather: aiming, then the throw's short recovery
    }

    /// <summary>
    /// Referee for player actions: tracks which one is in charge.
    ///   - Start: state.Enter(PlayerState.X); done: state.Exit(PlayerState.X)
    ///   - Actions cancel themselves on StateChanged
    ///   - Ask state.CanStart(PlayerState.X) first
    /// Cancels: from Normal always yes; else the owner decides (IPlayerAction.CanBeCancelledBy).
    /// Hitstun, Interacting, Dead have no owner: nothing starts.
    /// </summary>
    public class PlayerStateController : MonoBehaviour, IInvulnerable, IDebugInfo
    {
        public string DebugTitle => "Player state";

        public void AppendDebugInfo(System.Text.StringBuilder into)
        {
            into.Append("state: ").AppendLine(Current.ToString());
            into.Append("invulnerable: ").Append(IsInvulnerable ? "YES" : "no");
            if (IsInvulnerable) into.Append(" (").Append(invulnerabilitySources.Count).Append(" source(s))");
            into.AppendLine();
            into.Append("can move: ").Append(CanMove).Append("   speed x").AppendLine(MoveSpeedMultiplier.ToString("0.##"));
            if (AttackButtonBorrowed)
                into.Append("attack button: borrowed for ").Append((attackButtonBorrowedUntil - Time.time).ToString("0.00"))
                    .AppendLine("s (a skill's timed press)");
            if (SkillButtonsBorrowed)
                into.Append("skill buttons: borrowed for ").Append((skillButtonsBorrowedUntil - Time.time).ToString("0.00"))
                    .AppendLine("s (catching a partner's relay)");
            if (stuckFreedCount > 0) into.Append("watchdog: freed a stuck state ").Append(stuckFreedCount).AppendLine(" time(s)");
        }

        [Tooltip("Stuck in an action's state with nothing running it this long = freed to Normal (game s). Safety net.")]
        [SerializeField, Min(0.05f)] private float stuckStateGrace = 0.25f;

        public PlayerState Current { get; private set; } = PlayerState.Normal;

        /// <summary>State changed (previous, next).</summary>
        public event Action<PlayerState, PlayerState> StateChanged;

        /// <summary>Any source grants invulnerability. Checked by Hurtbox.</summary>
        public bool IsInvulnerable => invulnerabilitySources.Count > 0;

        /// <summary>PlayerMovement may drive velocity.</summary>
        public bool CanMove =>
            (Current == PlayerState.Normal || Current == PlayerState.Guarding || Current == PlayerState.Charging ||
             Current == PlayerState.HeavyCharging || (Current == PlayerState.Attacking && ActionAllowsWalking)) &&
            !ActionOwnsVelocity;

        /// <summary>Action allows walking in a non-walking state (Walk Speed While Attacking). Reset on state change.</summary>
        public bool ActionAllowsWalking { get; set; }

        /// <summary>Action steers the body in a walking state (cone recoil). Reset on state change.</summary>
        public bool ActionOwnsVelocity { get; set; }

        /// <summary>Walk speed multiplier from the active action. Reset to 1 on state change.</summary>
        public float MoveSpeedMultiplier { get; set; } = 1f;

        /// <summary>Walking doesn't turn the player (guard strafe). Reset on state change.</summary>
        public bool FacingLocked { get; set; }

        // Set of invulnerability sources: invulnerable while non-empty (a bool breaks with overlaps).
        private readonly HashSet<object> invulnerabilitySources = new HashSet<object>();

        // All player actions, found once.
        private IPlayerAction[] actions;

        /// <summary>States "skills can cancel this" refers to. Add new skills here.</summary>
        public static bool IsSkill(PlayerState state) =>
            state == PlayerState.Charging || state == PlayerState.Ricocheting ||
            state == PlayerState.Pinballing || state == PlayerState.Spinning || state == PlayerState.Gathering;

        /// <summary>Can an action entering `wanted` start? From Normal yes; else the owner decides. Re-entering the same state: no (actions handle it).</summary>
        public bool CanStart(PlayerState wanted)
        {
            if (Current == PlayerState.Normal) return true;
            if (Current == wanted) return false;

            if (actions == null) actions = GetComponents<IPlayerAction>();
            foreach (IPlayerAction action in actions)
                if (action.State == Current) return action.CanBeCancelledBy(wanted);
            return false; // Hitstun, Interacting, Dead: no owner, uninterruptible
        }

        public void Enter(PlayerState next)
        {
            if (next == Current) return;
            PlayerState previous = Current;
            Current = next;
            GameLog.Write(LogCategory.State, $"{previous} -> {next}", this);
            MoveSpeedMultiplier = 1f;
            FacingLocked = false;
            ActionOwnsVelocity = false;
            ActionAllowsWalking = false;
            SafeEvent.Raise(StateChanged, previous, next, this); // a broken listener (e.g. a view) can't stop the others
        }

        /// <summary>Back to Normal only if still in this state (stale Exits can't cancel newer actions).</summary>
        public void Exit(PlayerState state)
        {
            if (Current == state) Enter(PlayerState.Normal);
        }

        // ---------- Watchdog: never leave the player locked ----------

        private float stuckFor;      // game s in an action state nothing is running
        private int stuckFreedCount; // F1

        /// <summary>States with no IPlayerAction: their own scripts end them (dodge, hit, menus, death).</summary>
        private static bool EndedElsewhere(PlayerState s) =>
            s == PlayerState.Normal || s == PlayerState.Dodging || s == PlayerState.Hitstun ||
            s == PlayerState.Interacting || s == PlayerState.Dead || s == PlayerState.Falling;

        private void Update()
        {
            if (EndedElsewhere(Current) || HeldByRunningAction())
            {
                stuckFor = 0f;
                return;
            }
            stuckFor += Time.deltaTime; // 0 while paused
            if (stuckFor < stuckStateGrace) return;

            // A bug path left the state behind; this frees the player. The log says which state, to find the path.
            PlayerState stuck = Current;
            stuckFreedCount++;
            stuckFor = 0f;
            Debug.LogWarning($"[State] WATCHDOG: stuck in {stuck} with nothing running it: freed to Normal. " +
                             "Note what just happened (skill, hit, menu) and report it.", this);
            Enter(PlayerState.Normal);
        }

        private bool HeldByRunningAction()
        {
            if (actions == null) actions = GetComponents<IPlayerAction>();
            foreach (IPlayerAction action in actions)
                if (action.IsRunning && action.State == Current) return true;
            return false;
        }

        public void SetInvulnerable(object source, bool invulnerable)
        {
            if (invulnerable) invulnerabilitySources.Add(source);
            else invulnerabilitySources.Remove(source);
        }

        // ---------- The attack button, when a skill uses it ----------

        private float attackButtonBorrowedUntil = -1f; // game time

        /// <summary>A skill is using the attack button as its timed press; PlayerAttack ignores it (no queued swing).</summary>
        public bool AttackButtonBorrowed => Time.time < attackButtonBorrowedUntil;

        /// <summary>Borrow the attack button for `seconds`. Call every frame to keep it.</summary>
        public void BorrowAttackButton(float seconds) =>
            attackButtonBorrowedUntil = Mathf.Max(attackButtonBorrowedUntil, Time.time + Mathf.Max(0f, seconds));

        // ---------- The skill buttons, when someone else's skill uses them ----------

        private float skillButtonsBorrowedUntil = -1f; // game time

        /// <summary>Someone else is using this player's skill buttons (co-op ricochet relay); own skills don't start from them.</summary>
        public bool SkillButtonsBorrowed => Time.time < skillButtonsBorrowedUntil;

        /// <summary>Borrow the skill buttons for `seconds`. Call every frame to keep it.</summary>
        public void BorrowSkillButtons(float seconds) =>
            skillButtonsBorrowedUntil = Mathf.Max(skillButtonsBorrowedUntil, Time.time + Mathf.Max(0f, seconds));
    }
}
