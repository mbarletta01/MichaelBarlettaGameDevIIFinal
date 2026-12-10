using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Player
{
    /// <summary>
    /// Gather: hold to aim (gentle slow-mo), release to throw a vortex (GatherVortex) that drags enemies together
    /// and staggers them. Set-up for a ricochet. A tap throws at full range along the aim.
    /// Not a spinning top, but shares their hold / aim / release, energy, cooldown and unlock: PlayerWindUpSkill.
    /// Numbers: GatherSkillConfig. Drawn by GatherSkillView.
    /// </summary>
    public class PlayerGatherSkill : PlayerWindUpSkill
    {
        [SerializeField] private GatherSkillConfig config;

        private float recoveryLeft;

        protected override WindUpSkillConfig Settings => config;
        public override PlayerState State => PlayerState.Gathering;
        public override string SkillName => "Gather";
        protected override string FallbackActionName => "Player/Skill3"; // only without a loadout
        public override int ReadoutLine => 5;
        public override float SpinRingAmount => 0f;         // not a spinning top
        protected override bool PassThroughEnemies => false; // just throwing: stay solid
        protected override string ActiveStatus => "throwing";

        // ---------- For views (read-only) ----------

        public GatherSkillConfig Config => config;

        /// <summary>Where a release would throw. Updated while winding up.</summary>
        public Vector2 AimPoint { get; private set; }

        /// <summary>Last vortex thrown; null once it closes.</summary>
        public GatherVortex Vortex { get; private set; }

        /// <summary>A vortex was thrown. For views.</summary>
        public event System.Action<GatherVortex> Thrown;

        private void OnValidate() => ConfigAutoAssign.Fill(ref config, this);

        protected override void Awake()
        {
            ConfigAutoAssign.Fill(ref config, this); // before base.Awake, which checks the config
            base.Awake();
        }

        protected override void UpdateWindUp() =>
            AimPoint = GatherRules.ThrowTarget(FeetCenter, AimDirection, CursorValid, CursorPoint, config.ThrowRange);

        protected override void Launch()
        {
            AimPoint = GatherRules.ThrowTarget(FeetCenter, AimDirection, CursorValid, CursorPoint, config.ThrowRange);
            Vortex = GatherVortex.Throw(config, OwnTeam, FeetCenter, AimPoint);
            recoveryLeft = config.ThrowRecovery;
            GameLog.Write(LogCategory.Skills, $"Gather thrown {Vector2.Distance(FeetCenter, AimPoint):0.0} tiles " +
                $"at {config.ThrowSpeed:0.#} tiles/s", this);
            SafeEvent.Raise(Thrown, Vortex, this);
        }

        protected override void FixedUpdateActive(float dt)
        {
            body.linearVelocity = Vector2.zero; // planted for the throw
            recoveryLeft -= dt;
            if (recoveryLeft <= 0f) EndSkill();
        }

        /// <summary>Recovery is short; a dodge may cut it.</summary>
        protected override bool CanActiveBeCancelledBy(PlayerState next) => next == PlayerState.Dodging;

        protected override void AppendSkillDebug(System.Text.StringBuilder into)
        {
            into.Append("aim point: ").Append(AimPoint.ToString("0.0")).Append("   range ")
                .AppendLine(config.ThrowRange.ToString("0.#"));
            if (Vortex != null)
                into.Append("vortex: ").Append(Vortex.Current).Append("   caught ").AppendLine(Vortex.CaughtCount.ToString());
        }
    }
}
