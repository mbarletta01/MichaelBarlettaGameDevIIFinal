using System;
using System.Text;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Systems;
using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>
    /// A race: Start Signal turns on (e.g. a timed switch) -> countdown -> reach this trigger (the finish) in time.
    /// Signal ON = cleared at least once (remembered; point a gate or chest at it). Best time saved (WorldId).
    /// Coins on the first clear (or every clear). The HUD timer: ChallengeTimerView. Rules: ChallengeRules.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class TimedChallenge : WorldSignal
    {
        [Tooltip("Starts the clock when it turns on.")]
        [SerializeField] private WorldSignal startSignal;
        [Tooltip("Time to reach the finish (s).")]
        [SerializeField, Min(1f)] private float timeLimit = 15f;
        [Tooltip("Coins for finishing in time.")]
        [SerializeField, Min(0)] private int coinReward = 10;
        [Tooltip("Off = coins on the first clear only.")]
        [SerializeField] private bool rewardEveryClear;
        [Tooltip("Name in the HUD and notices.")]
        [SerializeField] private string displayName = "Dig race";

        private WorldId id;
        private Collider2D area; // the finish line
        private readonly System.Collections.Generic.List<Collider2D> overlaps = new System.Collections.Generic.List<Collider2D>();
        // Solid player colliders only.
        private static readonly ContactFilter2D PlayerBodies =
            PhysicsLayers.Filter(PhysicsLayers.Mask(PhysicsLayers.Player), triggers: false);
        private float elapsed;
        private float sessionBest; // no WorldId: best kept for this visit only

        /// <summary>The race being run right now, if any (HUD).</summary>
        public static TimedChallenge Running { get; private set; }

        public bool IsRunning => Running == this;
        public float TimeLeft => Mathf.Max(0f, timeLimit - elapsed);
        public float Elapsed => elapsed;
        public string DisplayName => displayName;

        /// <summary>Best time in seconds; 0 = none yet.</summary>
        public float BestTime
        {
            get
            {
                if (id == null || !id.HasId) return sessionBest;
                return GameSession.Instance.GetWorldState(BestKey, 0) / 1000f;
            }
        }

        /// <summary>Finished (true) or ran out of time (false).</summary>
        public event Action<TimedChallenge, bool> Ended;

        protected override string OnWord => "cleared";
        protected override string OffWord => "not cleared";
        private string BestKey => id.Key + "/best";

        protected override void Awake()
        {
            id = GetComponent<WorldId>();
            area = GetComponent<Collider2D>();
            area.isTrigger = true; // the finish line, not a wall
            base.Awake();
            if (startSignal == null) Debug.LogWarning($"{name}: {nameof(TimedChallenge)} has no Start Signal.", this);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            if (startSignal != null) startSignal.Changed += OnStartSignal;
        }

        protected override void OnDisable()
        {
            if (startSignal != null) startSignal.Changed -= OnStartSignal;
            if (IsRunning) Running = null;
            base.OnDisable();
        }

        private void OnStartSignal(WorldSignal s)
        {
            if (!s.IsOn || s.LastChangeWasInstant || IsRunning) return;
            elapsed = 0f;
            Running = this;
            GameLog.Write(LogCategory.World, $"{name}: {displayName} started, {timeLimit:0.#}s" +
                (BestTime > 0f ? $", best {ChallengeRules.Format(BestTime)}" : ""), this);
        }

        private void Update()
        {
            if (!IsRunning) return;
            elapsed += Time.deltaTime; // game time: pause and hitstop stop the clock
            if (PlayerOnLine(out IInteractor finisher)) { Finish(finisher); return; }
            if (elapsed < timeLimit) return;
            Running = null;
            GameLog.Write(LogCategory.World, $"{name}: {displayName} failed, time ran out", this);
            GameSession.Instance.ShowNotice($"{displayName}: time's up!");
            SafeEvent.Raise(Ended, this, false, this);
        }

        // Polled, not OnTriggerEnter: someone already standing on the line (or a resting body) still finishes.
        private bool PlayerOnLine(out IInteractor finisher)
        {
            finisher = null;
            area.Overlap(PlayerBodies, overlaps);
            foreach (Collider2D other in overlaps)
            {
                if (other.attachedRigidbody == null || !CombatTarget.IsPlayer(other.attachedRigidbody.gameObject)) continue;
                finisher = other.GetComponentInParent<IInteractor>();
                return true;
            }
            return false;
        }

        private void Finish(IInteractor finisher)
        {
            Running = null;
            float time = elapsed;
            int timeMs = ChallengeRules.ToMilliseconds(time);
            int bestMs = ChallengeRules.ToMilliseconds(BestTime);
            bool newBest = ChallengeRules.IsNewBest(bestMs, timeMs);
            if (newBest)
            {
                if (id != null && id.HasId) GameSession.Instance.SetWorldState(BestKey, timeMs);
                else sessionBest = time;
            }

            int coins = ChallengeRules.Reward(coinReward, IsOn, rewardEveryClear);
            if (coins > 0 && finisher?.Wallet != null) finisher.Wallet.Add(coins);

            GameLog.Write(LogCategory.World, $"{name}: {displayName} cleared in {ChallengeRules.Format(time)}" +
                (newBest ? " (new best)" : $", best {ChallengeRules.Format(BestTime)}") + $", +{coins} coins", this);
            GameSession.Instance.ShowNotice($"{displayName}: {ChallengeRules.Format(time)}" +
                (newBest ? " - new best!" : "") + (coins > 0 ? $"  +{coins} coins" : ""));
            SetOn(true, $"finished in {ChallengeRules.Format(time)}");
            SafeEvent.Raise(Ended, this, true, this);
        }

        public override void AppendDebugInfo(StringBuilder into)
        {
            base.AppendDebugInfo(into);
            into.Append(IsRunning ? $"running: {ChallengeRules.Format(TimeLeft)} left" : "waiting for start")
                .Append("   best: ").AppendLine(BestTime > 0f ? ChallengeRules.Format(BestTime) : "none");
        }
    }
}
