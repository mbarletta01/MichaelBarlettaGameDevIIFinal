using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Player
{
    /// <summary>
    /// Player hit reaction: Hitstun (cancels actions), knockback (KnockbackReceiver), then brief invulnerability.
    /// Hitstun from CombatantStats.
    /// On Death:
    ///   - Game Over (rooms): Dead state; GameOverScreen takes it from there.
    ///   - Refill Health (gyms): instant refill.
    /// </summary>
    // Pulls in everything to be hittable and found by enemies.
    [RequireComponent(typeof(PlayerStateController), typeof(Health), typeof(Hurtbox))]
    [RequireComponent(typeof(KnockbackReceiver), typeof(HitFlash), typeof(CombatTarget))]
    public class PlayerHitReaction : MonoBehaviour, IGuiDrawer
    {
        [Tooltip("Found on this object or children if left empty.")]
        [SerializeField] private Hurtbox hurtbox;

        [Tooltip("Post-hitstun invulnerability (s). Prevents chain-stuns.")]
        [SerializeField, Min(0f)] private float invulnerableAfterHit = 0.5f;

        public enum DeathBehavior { GameOver, RefillHealth }

        // Replaces refillOnDeath; renamed so scenes default to Game Over. Dev scenes override.
        [Tooltip("Game Over: die, Retry prompt (rooms). Refill Health: back to full (gyms).")]
        [SerializeField] private DeathBehavior onDeath = DeathBehavior.GameOver;

        [Header("Debug")]
        [SerializeField] private bool showHealthReadout = true;

        private PlayerStateController state;
        private Health health;
        private World.PitFaller pit; // optional
        private float stunRemaining;
        private float invulnRemaining;

        private void Awake()
        {
            state = GetComponent<PlayerStateController>();
            health = GetComponent<Health>();
            if (hurtbox == null) hurtbox = GetComponentInChildren<Hurtbox>();
            pit = GetComponent<World.PitFaller>();
        }

        // Subscribe / unsubscribe in pairs.
        private void OnEnable()
        {
            ImmediateGui.Add(this);
            if (hurtbox != null) hurtbox.Hit += OnHit;
            health.Died += OnDied;
            if (pit != null) { pit.FallStarted += OnFallStarted; pit.FallEnded += OnFallEnded; }
        }

        private void OnDisable()
        {
            ImmediateGui.Remove(this);
            if (hurtbox != null) hurtbox.Hit -= OnHit;
            health.Died -= OnDied;
            if (pit != null) { pit.FallStarted -= OnFallStarted; pit.FallEnded -= OnFallEnded; }
            state.SetInvulnerable(this, false);
        }

        // Pit: locked and untouchable on the way down, then a moment of invulnerability back on the ground.
        private void OnFallStarted()
        {
            stunRemaining = 0f;
            state.SetInvulnerable(this, true);
            state.Enter(PlayerState.Falling);
        }

        private void OnFallEnded(bool cameBack)
        {
            state.Exit(PlayerState.Falling);
            invulnRemaining = Mathf.Max(pit.RespawnInvulnerability, Time.fixedDeltaTime);
        }

        private void OnHit(HitInfo hit)
        {
            if (hit.NoHitstun) return; // damage-over-time ticks: just the damage (and flash)
            // Damage applies first: a lethal hit arrives dead; Hitstun would undo Dead.
            if (health.IsDead) return;

            // Bigger hits stun longer, like enemies.
            float hitstun = (health.Stats != null ? health.Stats.HitstunDuration : 0.25f)
                            * ImpactSettings.Current.HitstunMultiplier(hit.Damage);
            state.SetInvulnerable(this, true); // invulnerable during hitstun too

            if (hitstun > 0f)
            {
                stunRemaining = hitstun;
                invulnRemaining = 0f;
                state.Enter(PlayerState.Hitstun);
            }
            else
            {
                // No hitstun: straight to post-hit invulnerability (0 would never count down).
                stunRemaining = 0f;
                invulnRemaining = Mathf.Max(invulnerableAfterHit, Time.fixedDeltaTime);
            }
        }

        // Before Health.AnyDied: after a refill GameOverScreen sees a living player.
        private void OnDied()
        {
            if (onDeath == DeathBehavior.RefillHealth)
            {
                health.RestoreFull();
                return;
            }

            // Dead cancels all actions and blocks new ones.
            state.Enter(PlayerState.Dead);
            if (TryGetComponent(out Rigidbody2D body)) body.linearVelocity = Vector2.zero;
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;

            if (stunRemaining > 0f)
            {
                stunRemaining -= dt;
                if (stunRemaining <= 0f)
                {
                    state.Exit(PlayerState.Hitstun);
                    invulnRemaining = invulnerableAfterHit;
                    if (invulnRemaining <= 0f) state.SetInvulnerable(this, false);
                }
            }
            else if (invulnRemaining > 0f)
            {
                invulnRemaining -= dt;
                if (invulnRemaining <= 0f) state.SetInvulnerable(this, false);
            }
        }

        public void DrawGui()
        {
            // Debug text (F2): adds the state name; HP is on the HUD.
            if (!showHealthReadout || !DebugGUI.ShowDebugText) return;
            Rect screen = DebugGUI.ScreenArea;
            GUI.Label(new Rect(screen.x + 10f, screen.y + 10f, 240f, 24f),
                $"Player HP {health.Current:0}/{health.Max:0}  [{state.Current}]");
        }
    }
}
