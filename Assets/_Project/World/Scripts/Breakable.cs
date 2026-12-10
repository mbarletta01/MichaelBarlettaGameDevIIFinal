using System;
using System.Text;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>
    /// Something you break: cracked wall, pot, bush. Hit via its Hurtbox (team World); Hit Filter decides what counts
    /// (Only Attacks = Smash for the hammer, Cut for the sword). Hits To Break counted hits, then its colliders turn off.
    /// A signal (ON = broken): gates and lights can listen. Remembered: stays broken. Skills never auto-target it.
    /// </summary>
    [RequireComponent(typeof(Hurtbox))]
    public class Breakable : WorldSignal, IAutoTargetRules
    {
        [SerializeField] private BreakableConfig config;

        [Tooltip("Counted hits to break. 1 = first hit.")]
        [SerializeField, Min(1)] private int hitsToBreak = 1;

        [Tooltip("Which hits count. Empty Only Attacks = anything.")]
        [SerializeField] private HitFilter filter = new HitFilter();

        [Tooltip("Colliders off once broken. Empty = all on this object.")]
        [SerializeField] private Collider2D[] blockers = Array.Empty<Collider2D>();

        private Hurtbox hurtbox;
        private BreakCounter counter;

        public BreakableConfig Config => config;
        public int HitsTaken => counter != null ? counter.HitsTaken : 0;
        public int HitsToBreak => hitsToBreak;

        /// <summary>Counted hit that didn't break it yet (view shakes).</summary>
        public event Action<Breakable> Cracked;

        public bool CanBeAutoTargeted => false; // hit it on purpose
        public bool OncePerChain => true;

        protected override string OnWord => "broke";
        protected override string OffWord => "whole again";

        protected override void Awake()
        {
            ConfigAutoAssign.Fill(ref config, this);
            hurtbox = GetComponent<Hurtbox>();
            counter = new BreakCounter(hitsToBreak);
            if (blockers.Length == 0) blockers = GetComponents<Collider2D>();
            if (hurtbox.Team != Team.World)
                Debug.LogWarning($"{name}: its Hurtbox team is {hurtbox.Team}; set it to World so attacks reach it.", this);
            base.Awake();
        }

        private void OnValidate() => ConfigAutoAssign.Fill(ref config, this);

        protected override void OnRestored(bool on)
        {
            if (!on) return;
            counter.SetBroken();
            SetBlocking(false);
        }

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

        private void OnHit(HitInfo hit)
        {
            if (config == null || IsOn) return;
            string attacker = hit.Tag != null ? hit.Tag.name : hit.Source != null ? hit.Source.name : hit.AttackerTeam.ToString();
            if (!filter.Accepts(hit, out string why))
            {
                RejectHit(hit, attacker, why);
                return;
            }

            switch (counter.Hit(Time.time, config.RehitCooldown))
            {
                case BreakCounter.Result.Cracked:
                    GameLog.Write(LogCategory.World, $"{name} cracked by {attacker} ({counter.HitsTaken}/{hitsToBreak})", this);
                    SafeEvent.Raise(Cracked, this, this);
                    break;
                case BreakCounter.Result.Broke:
                    SetBlocking(false);
                    SetOn(true, $"hit by {attacker}, {counter.HitsTaken}/{hitsToBreak}");
                    break;
            }
        }

        private void SetBlocking(bool blocking)
        {
            foreach (Collider2D blocker in blockers) if (blocker != null) blocker.enabled = blocking;
        }

        public override void AppendDebugInfo(StringBuilder into)
        {
            base.AppendDebugInfo(into);
            into.Append("hits: ").Append(HitsTaken).Append('/').AppendLine(hitsToBreak.ToString());
            into.Append("counts: ").AppendLine(filter.Describe());
        }
    }
}
