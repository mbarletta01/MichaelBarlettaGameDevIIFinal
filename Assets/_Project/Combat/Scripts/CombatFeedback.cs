using System.Collections.Generic;
using GarlicGame.Data;
using GarlicGame.Systems;
using GarlicGame.World;
using Unity.Cinemachine;
using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>
    /// Juice: shake, sparks and body shudder on hit / block / death / blast; kill freeze + punch;
    /// room-cleared freeze, slow motion and punch (RoomEncounter's last enemy). Freezes via HitStop, punches via CameraEffects.
    /// On the Main Camera (GameSystems). Listens to combat-wide events only; never touches gameplay.
    /// Numbers: CombatFeedbackConfig. Shake and sparks scale with hit size (ImpactSettings).
    /// </summary>
    public class CombatFeedback : MonoBehaviour
    {
        [SerializeField] private CombatFeedbackConfig config;

        private CinemachineImpulseSource impulse;
        private Health beatKeptKill; // died to an attacker keeping its own beat (ricochet): no kill freeze / punch

        // Bodies shuddering now: sprite, rest position, jolt direction, start (real time).
        private class Shudder
        {
            public Transform Body;
            public Vector3 Rest;
            public Vector2 Direction;
            public float Started;
            public float Amount;
        }
        private readonly List<Shudder> shudders = new List<Shudder>();

        private void OnValidate() => ConfigAutoAssign.Fill(ref config, this);

        private void Awake()
        {
            ConfigAutoAssign.Fill(ref config, this);
            if (config == null) Debug.LogError($"{nameof(CombatFeedback)}: no {nameof(CombatFeedbackConfig)} found.", this);

            impulse = CameraShake.CreateSource(gameObject);
        }

        private void OnEnable()
        {
            Hurtbox.AnyHit += OnHit;
            Hurtbox.AnyBlocked += OnBlocked;
            Health.AnyDied += OnDied;
            Health.AnyDamaged += OnDamaged;
            Blast.AnyDetonated += OnBlast;
            RoomEncounter.AnyLastEnemyDown += OnLastEnemyDown;
            GuardMeter.AnyBroke += OnGuardBroke;
        }

        private void OnDisable()
        {
            Hurtbox.AnyHit -= OnHit;
            Hurtbox.AnyBlocked -= OnBlocked;
            Health.AnyDied -= OnDied;
            Health.AnyDamaged -= OnDamaged;
            Blast.AnyDetonated -= OnBlast;
            RoomEncounter.AnyLastEnemyDown -= OnLastEnemyDown;
            GuardMeter.AnyBroke -= OnGuardBroke;
        }

        private void OnHit(Hurtbox hurtbox, HitInfo hit)
        {
            if (config == null || hit.NoHitstun) return; // damage-over-time ticks: the red flash is enough
            bool player = hurtbox.Team == Team.Player;
            // Hit-size multiplier, same as the freeze-frame.
            float size = ImpactSettings.Current.FeedbackMultiplier(hit.Damage);
            int sparks = Mathf.RoundToInt((player ? config.SparksOnPlayerHit : config.SparksOnEnemyHit) * size);
            Sparks(CenterOf(hurtbox), hit.KnockbackDirection, sparks,
                player ? config.PlayerHitColor : config.EnemyHitColor, config.SparkSpread, size);
            Shake((player ? config.ShakeOnPlayerHit : config.ShakeOnEnemyHit) * size, hit.KnockbackDirection,
                player ? "player hit" : "enemy hit");
            StartShudder(hurtbox, hit.KnockbackDirection, config.ShudderAmount * size);
        }

        // ---------- Hit shudder ----------

        /// <summary>Jolt the body sprite along the hit, fading over Shudder Time. Real time; sprite only.</summary>
        private void StartShudder(Hurtbox hurtbox, Vector2 direction, float amount)
        {
            if (amount <= 0f) return;
            Transform body = hurtbox.transform.Find("Visual/Body");
            if (body == null) return; // no character art to shake (switches, props)

            Shudder s = shudders.Find(x => x.Body == body);
            if (s == null)
            {
                s = new Shudder { Body = body, Rest = body.localPosition };
                shudders.Add(s);
            }
            s.Direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
            s.Started = Time.unscaledTime;
            s.Amount = amount;
        }

        private void LateUpdate()
        {
            for (int i = shudders.Count - 1; i >= 0; i--)
            {
                Shudder s = shudders[i];
                if (s.Body == null) { shudders.RemoveAt(i); continue; }
                float age = Time.unscaledTime - s.Started;
                if (config == null || age >= config.ShudderTime)
                {
                    s.Body.localPosition = s.Rest;
                    shudders.RemoveAt(i);
                    continue;
                }
                // Square-wave jolts, shrinking to nothing.
                float side = Mathf.Repeat(age, config.ShudderPeriod) < config.ShudderPeriod * 0.5f ? 1f : -1f;
                float fade = 1f - age / config.ShudderTime;
                Vector3 offset = (Vector3)(s.Direction * (side * s.Amount * fade));
                s.Body.localPosition = s.Rest + s.Body.parent.InverseTransformVector(offset);
            }
        }

        private void OnBlocked(Hurtbox hurtbox, HitInfo hit, bool perfect)
        {
            if (config == null) return;
            Vector2 at = CenterOf(hurtbox);
            Vector2 back = hit.Origin - at; // sparks fly back toward the attacker: the hit bounced off
            Sparks(at, back, perfect ? config.SparksOnPerfectGuard : config.SparksOnBlock,
                perfect ? config.PerfectGuardColor : config.BlockColor, config.SparkSpread, 1f);
            Shake(perfect ? config.ShakeOnPerfectGuard : config.ShakeOnBlock, -back, perfect ? "perfect guard" : "block");
        }

        // Runs just before Died for the killing blow: note who landed it.
        private void OnDamaged(Health health, float amount, HitInfo hit)
        {
            if (!health.IsDead) return;
            IKeepsOwnBeat attacker = hit.Source != null ? hit.Source.GetComponentInParent<IKeepsOwnBeat>() : null;
            beatKeptKill = attacker != null && attacker.KeepsOwnBeat ? health : null;
        }

        private void OnDied(Health health)
        {
            if (config == null) return;
            Vector2 at = BodyScale.PointAboveFeet(health.transform, 0.5f);
            Sparks(at, Vector2.zero, config.SparksOnKill, config.KillColor, 360f, config.BurstSizeMultiplier);
            Shake(config.ShakeOnKill, Vector2.zero, "kill");
            if (health.GetComponent<CombatTarget>() != null) return; // a player died: Game Over has its own beat
            if (health == beatKeptKill)
            {
                beatKeptKill = null;
                GameLog.Write(LogCategory.Feel, $"Kill ({health.name}): no kill freeze or punch, the attacker keeps its own beat", this);
                return;
            }

            HitStop.RequestExtra(config.KillFreeze);
            CameraEffects.Punch(config.KillPunch, config.KillPunchTime); // Camera Motion option applied by GameCamera
            GameLog.Write(LogCategory.Feel, $"Kill ({health.name}): extra freeze {config.KillFreeze:0.###}s, " +
                $"punch {config.KillPunch:0.###} over {config.KillPunchTime:0.##}s", this);
        }

        // The room's fight is over: a longer beat. Same frame as the kill; the bigger freeze and punch win.
        private void OnLastEnemyDown(RoomEncounter encounter, Vector2 at)
        {
            if (config == null) return;
            float freezeLeft = HitStop.FreezeTimeLeft; // slow motion starts after every freeze
            HitStop.RequestExtra(config.ClearedFreeze);
            bool slow = config.ClearedSlowSeconds > 0f && config.ClearedSlowScale < 1f;
            if (slow)
                HitStop.RequestSlowMotion(config.ClearedSlowScale, freezeLeft + config.ClearedFreeze + config.ClearedSlowSeconds);
            CameraEffects.Punch(config.ClearedPunch, config.ClearedPunchTime);
            GameLog.Write(LogCategory.Feel, $"Room cleared ({encounter.name}): freeze {config.ClearedFreeze:0.###}s" +
                (slow ? $", slow motion x{config.ClearedSlowScale:0.##} for {config.ClearedSlowSeconds:0.##}s" : "") +
                $", punch {config.ClearedPunch:0.###}", this);
        }

        // A guard broke: its own beat. Freeze, burst of sparks back at the attacker, shake. Options scale sparks and shake.
        private void OnGuardBroke(GuardMeter guard, GuardBreak cause, HitInfo hit)
        {
            if (config == null) return;
            Vector2 at = BodyScale.PointAboveFeet(guard.transform, 0.5f);
            Vector2 back = hit.Origin - at;
            float keep = PlayerOptions.ReduceFlashing ? config.GuardBreakSparksReduced : 1f;
            Sparks(at, back, Mathf.RoundToInt(config.SparksOnGuardBreak * keep), config.GuardBreakColor, 360f,
                config.BurstSizeMultiplier);
            Shake(config.ShakeOnGuardBreak, -back, "guard break"); // Screen Shake option applied by CameraShake
            HitStop.Request(config.GuardBreakFreeze);
            GameLog.Write(LogCategory.Feel, $"Guard break ({guard.name}, {cause}): freeze {config.GuardBreakFreeze:0.###}s, " +
                $"shake {config.ShakeOnGuardBreak:0.###}, {Mathf.RoundToInt(config.SparksOnGuardBreak * keep)} sparks", this);
        }

        private void OnBlast(Vector2 center, BlastConfig blast)
        {
            if (config == null) return;
            Sparks(center, Vector2.zero, config.SparksOnBlast, config.BlastColor, 360f, config.BurstSizeMultiplier);
            Shake(config.ShakeOnBlast, Vector2.zero, "blast");
        }

        private void Sparks(Vector2 at, Vector2 direction, int count, Color color, float spread, float sizeMultiplier)
        {
            if (count <= 0) return;
            SparkBurst.Spawn(at, direction, spread, count, config.SparkSpeed * sizeMultiplier, config.SparkDrag,
                config.SparkLifetime, config.SparkSize * sizeMultiplier, color);
        }

        /// <param name="direction">Preferred kick direction. Zero = random.</param>
        private void Shake(float amount, Vector2 direction, string reason) =>
            CameraShake.Kick(impulse, amount, direction, config.ShakeDirectionality, config.ShakeDuration,
                config.ShakeDuringHitstop, reason);

        private static Vector2 CenterOf(Hurtbox hurtbox) =>
            hurtbox.Collider != null ? (Vector2)hurtbox.Collider.bounds.center : (Vector2)hurtbox.transform.position;
    }
}
