using System.Collections.Generic;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>
    /// Training dummy slams around itself on a loop, for guard practice.
    /// A hit or perfect guard (stun) restarts the loop. Not real enemy AI.
    /// </summary>
    [RequireComponent(typeof(KnockbackReceiver))]
    public class DummyAttacker : MonoBehaviour, IGuiDrawer
    {
        [SerializeField] private DummyAttackConfig config;
        [Tooltip("Who to attack. Assigned in the scene (no Find calls).")]
        [SerializeField] private Transform target;

        [Header("Placeholder Visual")]
        [Tooltip("Optional sprite sized to the slam. Faint in windup, solid when active.")]
        [SerializeField] private SpriteRenderer areaVisual;
        [SerializeField] private Color windupColor = new Color(1f, 0.2f, 0.2f, 0.15f);
        [SerializeField] private Color activeColor = new Color(1f, 0.2f, 0.2f, 0.6f);
        [SerializeField] private float bodyCenterHeight = 0.5f;

        private enum Phase { Cooldown, Windup, Active, Recovery, Stunned }

        private KnockbackReceiver knockback;
        private Phase phase = Phase.Cooldown;
        private float phaseTime;
        private bool hitThisSlam;
        private readonly List<Hurtbox> hurtboxes = new List<Hurtbox>();

        private Vector2 BodyCenter => BodyScale.PointAboveFeet(transform, bodyCenterHeight);

        private void OnValidate() => ConfigAutoAssign.Fill(ref config, this);

        private void Awake()
        {
            ConfigAutoAssign.Fill(ref config, this);
            knockback = GetComponent<KnockbackReceiver>();
            if (config == null) Debug.LogError($"{name}: {nameof(DummyAttacker)} has no {nameof(DummyAttackConfig)}.", this);
            if (areaVisual != null) areaVisual.enabled = false;
        }

        private void FixedUpdate()
        {
            if (config == null) return;
            float dt = Time.fixedDeltaTime;

            if (knockback.IsStunned)
            {
                if (phase != Phase.Stunned) EnterPhase(Phase.Stunned);
                return;
            }

            phaseTime += dt;
            switch (phase)
            {
                case Phase.Stunned:
                    EnterPhase(Phase.Cooldown);
                    break;

                case Phase.Cooldown:
                    if (phaseTime >= config.Cooldown && TargetInRange()) EnterPhase(Phase.Windup);
                    break;

                case Phase.Windup:
                    if (phaseTime >= config.Windup) EnterPhase(Phase.Active);
                    break;

                case Phase.Active:
                    if (!hitThisSlam) TryHit();
                    if (phaseTime >= config.Active) EnterPhase(Phase.Recovery);
                    break;

                case Phase.Recovery:
                    if (phaseTime >= config.Recovery) EnterPhase(Phase.Cooldown);
                    break;
            }
        }

        private void EnterPhase(Phase next)
        {
            phase = next;
            phaseTime = 0f;
            if (next == Phase.Windup) hitThisSlam = false;
            if (next == Phase.Active) TryHit(); // hit on the first active step

            if (areaVisual != null)
            {
                areaVisual.enabled = next == Phase.Windup || next == Phase.Active;
                areaVisual.color = next == Phase.Active ? activeColor : windupColor;
                float s = config.AreaSize;
                areaVisual.transform.position = new Vector3(BodyCenter.x, BodyCenter.y - s * 0.5f, 0f); // bottom-center pivot
                BodyScale.SetWorldSize(areaVisual.transform, new Vector2(s, s));
            }
        }

        private bool TargetInRange() =>
            target != null && Vector2.Distance(target.position, transform.position) <= config.TriggerRange;

        private void TryHit()
        {
            HitScan.Box(BodyCenter, Vector2.one * config.AreaSize, 0f, hurtboxes);

            foreach (Hurtbox hurtbox in hurtboxes)
            {
                if (hurtbox.Team == Team.Enemy) continue;

                Vector2 away = (Vector2)hurtbox.transform.position - (Vector2)transform.position;
                var hit = new HitInfo
                {
                    Damage = config.Damage,
                    KnockbackDirection = away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.down,
                    KnockbackSpeed = config.KnockbackSpeed,
                    AttackerTeam = Team.Enemy,
                    Source = gameObject,
                    Origin = transform.position,
                };

                HitOutcome outcome = hurtbox.TryReceiveHit(hit);
                if (outcome == HitOutcome.Ignored) continue; // e.g. player dodged: keep checking during active

                hitThisSlam = true;
                if (outcome == HitOutcome.Hit) HitStop.RequestForHit(config.Hitstop, config.Damage); // guard requests its own hitstop
                return;
            }
        }

        private void OnEnable() => ImmediateGui.Add(this);

        private void OnDisable() => ImmediateGui.Remove(this);

        public void DrawGui()
        {
            if (phase != Phase.Stunned || !DebugGUI.ShowDebugText) return; // debug text (F2)
            DebugGUI.WorldLabel(transform.position + Vector3.up * (BodyScale.Size(transform) + 1.2f), "STUNNED", 80f, 20f);
        }
    }
}
