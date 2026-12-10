using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>
    /// Combat sounds game-wide (hit, block, perfect guard, guard break, death, blast, coin and heart pickups). View only; listens to combat events.
    /// On the Main Camera (GameSystems). Slots: CombatSoundsConfig.
    /// </summary>
    public class CombatSoundsView : MonoBehaviour
    {
        [SerializeField] private CombatSoundsConfig sounds;

        private void OnValidate() => ConfigAutoAssign.Fill(ref sounds, this);
        private void Awake() => ConfigAutoAssign.Fill(ref sounds, this);

        private void OnEnable()
        {
            Hurtbox.AnyHit += OnHit;
            Hurtbox.AnyBlocked += OnBlocked;
            GuardMeter.AnyBroke += OnGuardBroke;
            Health.AnyDied += OnDied;
            Blast.AnyDetonated += OnBlast;
            CoinPickup.AnyTaken += OnCoinTaken;
            HealthPickup.AnyTaken += OnHeartTaken;
        }

        private void OnDisable()
        {
            Hurtbox.AnyHit -= OnHit;
            Hurtbox.AnyBlocked -= OnBlocked;
            GuardMeter.AnyBroke -= OnGuardBroke;
            Health.AnyDied -= OnDied;
            Blast.AnyDetonated -= OnBlast;
            CoinPickup.AnyTaken -= OnCoinTaken;
            HealthPickup.AnyTaken -= OnHeartTaken;
        }

        private void OnHit(Hurtbox hurtbox, HitInfo hit)
        {
            if (sounds == null || hit.NoHitstun) return; // damage-over-time ticks stay quiet
            SoundPlayer.Play(hurtbox.Team == Team.Player ? sounds.PlayerHurt : sounds.EnemyHit, hurtbox.transform.position);
        }

        private void OnBlocked(Hurtbox hurtbox, HitInfo hit, bool perfect)
        {
            if (sounds == null) return;
            SoundPlayer.Play(perfect ? sounds.PerfectGuard : sounds.Block, hurtbox.transform.position);
        }

        private void OnGuardBroke(GuardMeter guard, GuardBreak cause, HitInfo hit)
        {
            if (sounds != null) SoundPlayer.Play(sounds.GuardBreak, guard.transform.position);
        }

        private void OnDied(Health health)
        {
            if (sounds != null) SoundPlayer.Play(sounds.Death, health.transform.position);
        }

        private void OnBlast(Vector2 center, BlastConfig blast)
        {
            if (sounds != null) SoundPlayer.Play(sounds.Explosion, center);
        }

        private void OnCoinTaken(CoinPickup coin, IInteractor taker)
        {
            if (sounds != null) SoundPlayer.Play(sounds.CoinPickup, coin.transform.position);
        }

        private void OnHeartTaken(HealthPickup heart, IInteractor taker, float healed)
        {
            if (sounds != null) SoundPlayer.Play(sounds.HeartPickup, heart.transform.position);
        }
    }
}
