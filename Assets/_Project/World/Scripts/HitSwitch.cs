using System;
using System.Text;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Enemies;
using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>
    /// Switch you hit (crystal, lever, bell). Hit via its Hurtbox (team World); Hit Filter decides what counts.
    /// Modes: Toggle, Stay On, Timed. Timed switches behind an All gate = "hit them all in time".
    /// Mid-fight the ricochet won't auto-pick it unless Auto Target In Combat. Direct hits always work.
    /// Ricochet chains hit each switch once and skip lit ones, so a chain ends after the last one.
    /// Needs a solid Collider2D.
    /// </summary>
    [RequireComponent(typeof(Hurtbox))]
    public class HitSwitch : WorldSignal, IAutoTargetRules
    {
        [SerializeField] private HitSwitchConfig config;

        [Tooltip("Toggle = each hit flips. Stay On = latches. Timed = on for Timed Duration.")]
        [SerializeField] private SwitchMode mode = SwitchMode.StayOn;

        [Tooltip("Which hits count.")]
        [SerializeField] private HitFilter filter = new HitFilter();

        [Header("Skills picking it as a target")]
        [Tooltip("Ricochet may auto-hop here (outside fights unless below is on).")]
        [SerializeField] private bool autoTargetable = true;
        [Tooltip("...even mid-fight. Off = ricochet stays on enemies. On for fight puzzles.")]
        [SerializeField] private bool autoTargetInCombat;
        [Tooltip("Chain hits this at most once. Off = may revisit.")]
        [SerializeField] private bool oncePerChain = true;
        [Tooltip("Ricochet skips it while on. Off = may (restart timers, flip toggles back).")]
        [SerializeField] private bool skipWhileOn = true;

        private Hurtbox hurtbox;
        private readonly SwitchState state = new SwitchState();

        public HitSwitchConfig Config => config;
        public SwitchMode Mode => mode;

        /// <summary>Timed seconds left (0 otherwise).</summary>
        public float TimeLeft => state.TimeLeft(Time.time);

        /// <summary>A counted hit, changed or not (view pops).</summary>
        public event Action<HitSwitch> Struck;

        public bool CanBeAutoTargeted =>
            autoTargetable && !(skipWhileOn && IsOn) && (autoTargetInCombat || !EnemyBase.AnyHasNoticedTarget);

        public bool OncePerChain => oncePerChain;

        // A timed switch remembered as on would come back on forever.
        protected override bool CanBeRemembered => mode != SwitchMode.Timed;

        protected override void Awake()
        {
            ConfigAutoAssign.Fill(ref config, this);
            hurtbox = GetComponent<Hurtbox>();
            if (hurtbox.Team != Team.World)
                Debug.LogWarning($"{name}: its Hurtbox team is {hurtbox.Team}; set it to World so both sides can hit it " +
                                 "and the player's skills treat it as a target.", this);
            base.Awake();
        }

        private void OnValidate() => ConfigAutoAssign.Fill(ref config, this);

        protected override void OnRestored(bool on) => state.Set(on);

        protected override void OnEnable()
        {
            base.OnEnable();
            hurtbox.Hit += OnHit;
        }

        protected override void OnDisable()
        {
            hurtbox.Hit -= OnHit;
            base.OnDisable();
        }

        private void FixedUpdate()
        {
            if (state.Tick(Time.time)) SetOn(false, "timer ran out");
        }

        private void OnHit(HitInfo hit)
        {
            if (config == null) return;
            string attacker = hit.Tag != null ? hit.Tag.name : hit.Source != null ? hit.Source.name : hit.AttackerTeam.ToString();
            if (!filter.Accepts(hit, out string why))
            {
                RejectHit(hit, attacker, why);
                return;
            }

            bool changed = state.Hit(Time.time, mode, config.RehitCooldown, config.TimedDuration);
            SafeEvent.Raise(Struck, this, this);
            if (changed) SetOn(state.IsOn, mode == SwitchMode.Timed ? $"hit by {attacker}, {config.TimedDuration:0.#}s" : $"hit by {attacker}");
            else if (mode == SwitchMode.Timed && state.IsOn)
                GameLog.Write(LogCategory.World, $"{name} timer restarted by {attacker} ({config.TimedDuration:0.#}s)", this);
        }

        public override void AppendDebugInfo(StringBuilder into)
        {
            base.AppendDebugInfo(into);
            into.Append("mode: ").Append(mode);
            if (mode == SwitchMode.Timed && IsOn) into.Append($"  ({TimeLeft:0.0}s left)");
            into.AppendLine();
            into.Append("counts: ").AppendLine(filter.Describe());
            into.Append("ricochet may pick it: ")
                .AppendLine(CanBeAutoTargeted ? (oncePerChain ? "yes, once per chain" : "yes")
                    : !autoTargetable ? "no (turned off)"
                    : skipWhileOn && IsOn ? "no (already on)"
                    : "no (in a fight)");
        }
    }
}
