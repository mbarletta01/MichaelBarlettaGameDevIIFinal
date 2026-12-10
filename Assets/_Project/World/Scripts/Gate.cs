using System.Collections.Generic;
using System.Text;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>
    /// Blocks the way until its signals say otherwise (door, bars, bridge). Itself a WorldSignal (on = open).
    /// Opens When true -> Open Delay -> opens. False -> closes after Close Delay, unless Stays Open.
    /// Wait While Blocked: never closes on someone. Blockers: colliders off while open (empty = all). Drawn by GateView.
    /// </summary>
    public class Gate : WorldSignal
    {
        [SerializeField] private GateConfig config;

        [Tooltip("Open while this is satisfied.")]
        [SerializeField] private SignalInput opensWhen = new SignalInput();

        [Tooltip("Stay open for good once open (remembered). Off = closes again.")]
        [SerializeField] private bool staysOpen = true;

        [Tooltip("Colliders blocking while closed. Empty = all on this object.")]
        [SerializeField] private Collider2D[] blockers = new Collider2D[0];

        // Target state and when it's reached.
        private bool pendingOpen;
        private float pendingAt = -1f;
        private readonly List<Collider2D> overlapResults = new List<Collider2D>();
        // Closed footprint per blocker, recorded while enabled.
        private Bounds[] closedAreas;

        public GateConfig Config => config;
        public bool IsOpen => IsOn;

        protected override bool CanBeRemembered => staysOpen;
        protected override string OnWord => "opened";
        protected override string OffWord => "closed";

        protected override void Awake()
        {
            ConfigAutoAssign.Fill(ref config, this);
            if (blockers == null || blockers.Length == 0) blockers = GetComponents<Collider2D>();
            base.Awake();
            SetBlocking(!IsOn); // restored open from the save, or starting closed
        }

        private void OnValidate() => ConfigAutoAssign.Fill(ref config, this);

        protected override void OnEnable()
        {
            base.OnEnable();
            opensWhen.Subscribe(OnSourceChanged);
        }

        protected override void OnDisable()
        {
            opensWhen.Unsubscribe();
            base.OnDisable();
        }

        // Sources restored in Awake: settle now, no delay or animation.
        private void Start()
        {
            bool shouldOpen = opensWhen.IsSatisfied;
            if (shouldOpen != IsOn && !(IsOn && staysOpen)) Move(shouldOpen, opensWhen.Describe(), instant: true);
        }

        private void OnSourceChanged(WorldSignal source)
        {
            bool shouldOpen = opensWhen.IsSatisfied;
            if (IsOn && staysOpen) return; // latched open

            if (shouldOpen == IsOn) { pendingAt = -1f; return; } // already there (cancels a pending move back)
            pendingOpen = shouldOpen;
            pendingAt = Time.time + (shouldOpen ? config.OpenDelay : config.CloseDelay);
        }

        private void FixedUpdate()
        {
            if (pendingAt < 0f || Time.time < pendingAt) return;
            if (!pendingOpen && config.WaitWhileBlocked && SomethingInTheWay()) return; // try again next step
            pendingAt = -1f;
            Move(pendingOpen, opensWhen.Describe(), instant: false);
        }

        private void Move(bool open, string reason, bool instant)
        {
            SetBlocking(!open);
            SetOn(open, reason, instant);
        }

        private void SetBlocking(bool blocking)
        {
            if (closedAreas == null)
            {
                closedAreas = new Bounds[blockers.Length];
                for (int i = 0; i < blockers.Length; i++) if (blockers[i] != null) closedAreas[i] = blockers[i].bounds;
            }
            foreach (Collider2D blocker in blockers) if (blocker != null) blocker.enabled = blocking;
        }

        /// <summary>Any body standing in the closed gate's space.</summary>
        private bool SomethingInTheWay()
        {
            if (closedAreas == null) return false;
            foreach (Bounds area in closedAreas)
            {
                if (area.size == Vector3.zero) continue;
                overlapResults.Clear();
                Physics2D.OverlapBox(area.center, area.size, 0f, ContactFilter2D.noFilter, overlapResults);
                foreach (Collider2D other in overlapResults)
                    if (!other.isTrigger && IsMovableBody(other) && !IsOwnCollider(other)) return true;
            }
            return false;
        }

        /// <summary>Characters and pushables. Not walls: tilemap walls carry a static body and touch the gate's edges.</summary>
        private static bool IsMovableBody(Collider2D other) =>
            other.attachedRigidbody != null && other.attachedRigidbody.bodyType != RigidbodyType2D.Static;

        private bool IsOwnCollider(Collider2D other)
        {
            foreach (Collider2D blocker in blockers) if (blocker == other) return true;
            return false;
        }

        public override void AppendDebugInfo(StringBuilder into)
        {
            base.AppendDebugInfo(into);
            into.Append("opens when: ").AppendLine(opensWhen.Describe());
            opensWhen.AppendSources(into);
            if (pendingAt >= 0f)
                into.AppendLine($"{(pendingOpen ? "opening" : "closing")} in {Mathf.Max(0f, pendingAt - Time.time):0.0}s" +
                                (!pendingOpen && config.WaitWhileBlocked && SomethingInTheWay() ? " (waiting: blocked)" : ""));
            if (staysOpen) into.AppendLine("stays open once opened");
        }

        // Selected in the editor: lines to what it listens to.
        private void OnDrawGizmosSelected() => opensWhen.DrawGizmos(transform.position);
    }
}
