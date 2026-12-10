using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Systems;
using Unity.Cinemachine;
using UnityEngine;

namespace GarlicGame.Player
{
    /// <summary>
    /// Ricochet camera. Watches PlayerRicochetSkill, never changes gameplay.
    ///   wind-up: zoom in with charge, lean to the first target.
    ///   puzzle segment: hold close on the route. Puzzle replay: hold still on the puzzle's middle, soft hits.
    ///   chain: lighter zoom, follow the next target; each hit punches + shakes (more on PERFECT / last hit).
    ///   after: settle back.
    /// Zoom / lean via CameraEffects; shake via Cinemachine impulse. Numbers: RicochetCameraConfig.
    /// </summary>
    [RequireComponent(typeof(PlayerRicochetSkill))]
    public class RicochetCameraView : MonoBehaviour
    {
        [SerializeField] private RicochetCameraConfig config;

        private PlayerRicochetSkill skill;
        private CinemachineImpulseSource impulse;
        private bool holding;

        private void OnValidate() => ConfigAutoAssign.Fill(ref config, this);

        private void Awake()
        {
            ConfigAutoAssign.Fill(ref config, this);
            skill = GetComponent<PlayerRicochetSkill>();
            if (config == null)
            {
                Debug.LogError($"{name}: RicochetCameraView has no RicochetCameraConfig.", this);
                enabled = false;
                return;
            }
            impulse = CameraShake.CreateSource(gameObject);
        }

        private void OnEnable()
        {
            skill.Launched += OnLaunched;
            skill.Bounced += OnBounced;
            skill.Judged += OnJudged;
            skill.ChainMissed += OnChainMissed;
        }

        private void OnDisable()
        {
            skill.Launched -= OnLaunched;
            skill.Bounced -= OnBounced;
            skill.Judged -= OnJudged;
            skill.ChainMissed -= OnChainMissed;
            CameraEffects.Release(this, 0f); // don't leave it zoomed
            holding = false;
        }

        // ---------- Held framing (every frame) ----------

        private void LateUpdate()
        {
            if (skill.IsWindingUp)
                Hold(Mathf.Lerp(1f, config.WindUpZoom, skill.Charge), LeanToward(FirstTarget, config.WindUpLean),
                    config.WindUpEase);
            else if (skill.IsReplaying && config.QuickReplayHoldsCamera && RouteMiddle is Vector2 middle)
                Hold(config.QuickReplayZoom, middle - skill.BodyCenter, 0f); // exact lean, no ease: follow damping glides it
            else if (skill.IsInRhythmSegment)
                Hold(config.SegmentZoom, LeanToward(RouteMiddle, config.SegmentLean), config.WindUpEase);
            else if (skill.IsActive)
                Hold(config.ChainZoom, LeanToward(Center(skill.NextTarget), config.ChainLean), config.ChainEase);
            else if (holding)
            {
                CameraEffects.Release(this, config.SettleEase);
                holding = false;
            }
        }

        private void Hold(float zoom, Vector2 lean, float ease)
        {
            CameraEffects.SetHold(this, zoom, lean, ease);
            holding = true;
        }

        // ---------- Events ----------

        private void OnLaunched()
        {
            GameLog.Write(LogCategory.Skills, $"Ricochet camera: released at x{CameraEffects.Zoom:0.00}, " +
                $"chain holds x{config.ChainZoom:0.00}", this);
        }

        /// <summary>Hit: punch in, shake the way the hit went. Fight chains grow per hit (RicochetEscalation).</summary>
        private void OnBounced(int hitsSoFar)
        {
            bool final = skill.LastHitWasFinal;
            float punch = final ? config.FinalHitPunch : config.HitPunch;
            float scale = skill.IsReplaying ? config.QuickReplayHitScale : Escalation(hitsSoFar - 1); // puzzle replay stays calm
            CameraEffects.Punch(punch * scale, config.HitPunchTime);

            Vector2 from = skill.BodyCenter;
            Vector2 direction = Center(skill.LastHit) is Vector2 at ? at - from : Vector2.zero;
            Shake((final ? config.FinalHitShake : config.HitShake) * scale, direction);
        }

        /// <summary>PERFECT: extra punch. Fights only: puzzles have no PERFECT.</summary>
        private void OnJudged(PlayerRicochetSkill.Verdict verdict)
        {
            if (verdict != PlayerRicochetSkill.Verdict.Perfect) return;
            CameraEffects.Punch((config.HitPunch + config.PerfectExtraPunch) * Escalation(skill.HitsDone - 1), config.HitPunchTime);
        }

        /// <summary>Chain broken by a miss: a sideways jolt, across the way you were going.</summary>
        private void OnChainMissed()
        {
            Vector2 along = Center(skill.LastHit) is Vector2 at ? skill.BodyCenter - at : Vector2.zero;
            Vector2 sideways = along.sqrMagnitude > 0.0001f ? new Vector2(-along.y, along.x) : Vector2.zero;
            Shake(config.MissShake, sideways);
        }

        // Fight-chain growth for a hit with `hitsBefore` hits already landed.
        private float Escalation(int hitsBefore) =>
            skill.IsFighting ? RicochetEscalation.Multiplier(hitsBefore, config.EscalationPerHit, config.EscalationMax) : 1f;

        // ---------- Helpers ----------

        private void Shake(float amount, Vector2 direction) =>
            CameraShake.Kick(impulse, amount, direction, config.ShakeDirectionality, config.ShakeTime, ignoreTimeScale: true,
                reason: "ricochet");

        /// <summary>Lean `fraction` toward `point`, capped at Max Lean. No point: none.</summary>
        private Vector2 LeanToward(Vector2? point, float fraction)
        {
            if (point == null) return Vector2.zero;
            return Vector2.ClampMagnitude((point.Value - skill.BodyCenter) * fraction, config.MaxLean);
        }

        private Vector2? FirstTarget => skill.PlannedRoute.Count > 0 ? Center(skill.PlannedRoute[0]) : null;

        /// <summary>Middle of the segment's targets.</summary>
        private Vector2? RouteMiddle
        {
            get
            {
                if (skill.SegmentBeats.Count == 0) return null;
                Vector2 sum = Vector2.zero;
                foreach (RicochetBeat beat in skill.SegmentBeats) sum += beat.Center;
                return sum / skill.SegmentBeats.Count;
            }
        }

        private static Vector2? Center(Hurtbox h) // "== null" is true for destroyed
        {
            if (h == null) return null;
            return h.Collider != null ? (Vector2)h.Collider.bounds.center : (Vector2)h.transform.position;
        }
    }
}
