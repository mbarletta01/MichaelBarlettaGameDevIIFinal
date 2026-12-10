using GarlicGame.Data;
using GarlicGame.Systems;
using UnityEngine;

namespace GarlicGame.Player
{
    /// <summary>
    /// Player sounds: swings, dodges, guard, skills, ricochet beats and verdicts. View on the Player prefab.
    /// Slots: PlayerSoundsConfig. Combat-wide sounds: CombatSoundsView.
    /// </summary>
    [RequireComponent(typeof(PlayerStateController))]
    public class PlayerSoundsView : MonoBehaviour
    {
        [SerializeField] private PlayerSoundsConfig sounds;

        private PlayerStateController state;
        private PlayerAttack attack;
        private PlayerRicochetSkill ricochet;
        private PlayerWindUpSkill[] spinningTops;

        /// <summary>Sound slots, for views measuring cue timing. May be null.</summary>
        public PlayerSoundsConfig Sounds => sounds;

        private void OnValidate() => ConfigAutoAssign.Fill(ref sounds, this);

        private void Awake()
        {
            ConfigAutoAssign.Fill(ref sounds, this);
            state = GetComponent<PlayerStateController>();
            attack = GetComponent<PlayerAttack>();
            ricochet = GetComponent<PlayerRicochetSkill>();
            spinningTops = GetComponents<PlayerWindUpSkill>();
        }

        private void OnEnable()
        {
            state.StateChanged += OnStateChanged;
            if (attack != null)
            {
                attack.SwingStarted += OnSwing;
                attack.ChargeFull += OnHeavyFullCharge;
            }
            foreach (PlayerWindUpSkill skill in spinningTops) skill.Launched += OnSkillLaunched;
            if (ricochet != null)
            {
                ricochet.Bounced += OnRicochetBeat;
                ricochet.RhythmBeat += OnRicochetBeat; // the frozen segment's metronome (Rhythm Then Replay)
                ricochet.Judged += OnRicochetJudged;
                ricochet.ChainMissed += OnRicochetChainBroken;
                ricochet.ReadyChanged += OnRicochetReadyChanged;
            }
        }

        private void OnDisable()
        {
            state.StateChanged -= OnStateChanged;
            if (attack != null)
            {
                attack.SwingStarted -= OnSwing;
                attack.ChargeFull -= OnHeavyFullCharge;
            }
            foreach (PlayerWindUpSkill skill in spinningTops) skill.Launched -= OnSkillLaunched;
            if (ricochet != null)
            {
                ricochet.Bounced -= OnRicochetBeat;
                ricochet.RhythmBeat -= OnRicochetBeat;
                ricochet.Judged -= OnRicochetJudged;
                ricochet.ChainMissed -= OnRicochetChainBroken;
                ricochet.ReadyChanged -= OnRicochetReadyChanged;
            }
        }

        private void OnStateChanged(PlayerState previous, PlayerState next)
        {
            if (sounds == null) return;
            if (next == PlayerState.Dodging) SoundPlayer.Play(sounds.Dodge);
            else if (next == PlayerState.Guarding) SoundPlayer.Play(sounds.GuardUp);
        }

        private void OnSwing() { if (sounds != null) SoundPlayer.Play(sounds.Swing); }
        private void OnHeavyFullCharge() { if (sounds != null) SoundPlayer.Play(sounds.HeavyFullCharge); }
        private void OnSkillLaunched() { if (sounds != null) SoundPlayer.Play(sounds.SkillLaunch); }
        private void OnRicochetBeat(int beat) { if (sounds != null) SoundPlayer.Play(sounds.RicochetBeat); }
        private void OnRicochetChainBroken() { if (sounds != null) SoundPlayer.Play(sounds.RicochetChainBroken); }
        private void OnRicochetReadyChanged(bool ready) { if (ready && sounds != null) SoundPlayer.Play(sounds.RicochetReady); }

        private void OnRicochetJudged(PlayerRicochetSkill.Verdict verdict)
        {
            if (sounds == null) return;
            switch (verdict)
            {
                case PlayerRicochetSkill.Verdict.Perfect: SoundPlayer.Play(sounds.RicochetPerfect); break;
                case PlayerRicochetSkill.Verdict.Good: SoundPlayer.Play(sounds.RicochetGood); break;
                case PlayerRicochetSkill.Verdict.Early:
                case PlayerRicochetSkill.Verdict.Locked: SoundPlayer.Play(sounds.RicochetEarly); break;
                case PlayerRicochetSkill.Verdict.Miss:
                case PlayerRicochetSkill.Verdict.Late: SoundPlayer.Play(sounds.RicochetMiss); break;
            }
        }
    }
}
