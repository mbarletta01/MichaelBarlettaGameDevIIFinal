using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Weapons
{
    /// <summary>
    /// One attack playing: windup -> active -> recovery, with per-kind hooks.
    /// PlayerAttack decides which and when; the move decides what happens. One of each per player, reused.
    /// </summary>
    public abstract class AttackMove
    {
        protected enum Phase { Windup, Active, Recovery, Done }

        protected readonly AttackContext Context;
        protected readonly MoveHits Hits;
        private readonly AttackMoveSettings settings;

        protected Phase CurrentPhase { get; private set; } = Phase.Done;
        protected float PhaseTime { get; private set; }
        protected Vector2 Direction { get; private set; }
        /// <summary>Charge 0..1 (0 for lights).</summary>
        protected float Power { get; private set; }

        protected AttackMove(AttackMoveSettings settings, AttackContext context)
        {
            this.settings = settings;
            Context = context;
            Hits = new MoveHits(context, settings);
        }

        public AttackMoveSettings Settings => settings;
        public bool IsDone => CurrentPhase == Phase.Done;
        public bool InRecovery => CurrentPhase == Phase.Recovery;
        public float TimeInRecovery => InRecovery ? PhaseTime : 0f;
        public string PhaseName => CurrentPhase.ToString();
        public int TargetsHit => Hits.Count;

        /// <summary>Player steers walking during the move (Walk Speed While Attacking > 0); move leaves velocity alone.</summary>
        public bool LetsPlayerWalk => settings.WalkSpeedWhileAttacking > 0f && CurrentPhase != Phase.Done;

        /// <summary>Passing through enemies now (lunge).</summary>
        public virtual bool PassesThroughEnemies => false;

        /// <summary>Active length (some stretch with charge).</summary>
        protected virtual float ActiveDuration => settings.Active;

        protected float Damage => settings.DamageFor(Power);
        protected float Knockback => settings.KnockbackFor(Power);

        public void Begin(Vector2 direction, float power)
        {
            Direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.down;
            Power = Mathf.Clamp01(power);
            Hits.Reset();
            Hits.Power = Power;
            CurrentPhase = Phase.Windup;
            PhaseTime = 0f;
            OnBegin();
            if (settings.Windup <= 0f) EnterActive();
        }

        /// <summary>One physics step.</summary>
        public void Step(float dt)
        {
            if (CurrentPhase == Phase.Done) return;
            PhaseTime += dt;
            switch (CurrentPhase)
            {
                case Phase.Windup:
                    OnWindup(dt);
                    if (PhaseTime >= settings.Windup) EnterActive();
                    break;
                case Phase.Active:
                    OnActive(dt);
                    if (PhaseTime >= ActiveDuration) Enter(Phase.Recovery);
                    break;
                case Phase.Recovery:
                    OnRecovery(dt);
                    if (PhaseTime >= settings.Recovery) Enter(Phase.Done);
                    break;
            }
        }

        /// <summary>Stop now (dodge, hit). No more hits.</summary>
        public void Stop()
        {
            if (CurrentPhase == Phase.Done) return;
            Enter(Phase.Done);
            OnStopped();
        }

        /// <summary>Hit area if started now, for the preview. None = no preview.</summary>
        public virtual AttackShape Preview(Vector2 direction, float power) => default;

        // ---------- What each kind of move does ----------

        protected virtual void OnBegin() { }
        protected virtual void OnWindup(float dt)
        {
            if (!LetsPlayerWalk) Context.Body.linearVelocity = Vector2.zero;
        }
        protected virtual void OnActiveStart() { }
        protected virtual void OnActive(float dt) { }
        protected virtual void OnRecovery(float dt)
        {
            if (LetsPlayerWalk) return;
            Context.Body.linearVelocity = Vector2.MoveTowards(Context.Body.linearVelocity, Vector2.zero,
                settings.RecoveryDeceleration * dt);
        }
        protected virtual void OnStopped() { }

        private void EnterActive()
        {
            Enter(Phase.Active);
            OnActiveStart();
            OnActive(0f); // hit on the very first active step, not one step late
        }

        private void Enter(Phase next)
        {
            CurrentPhase = next;
            PhaseTime = 0f;
        }
    }
}
