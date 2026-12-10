using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>Player sound slots (PlayerSoundsView). Swap clips in the SoundEffect asset. Empty = silent.</summary>
    [CreateAssetMenu(fileName = "PlayerSounds", menuName = "GarlicGame/Player Sounds")]
    public class PlayerSoundsConfig : ScriptableObject
    {
        [Header("Actions")]
        [Tooltip("Every attack swing (each swing of a combo).")]
        [SerializeField] private SoundEffect swing;
        [SerializeField] private SoundEffect dodge;
        [Tooltip("Guard raise. Often best empty (pressed a lot).")]
        [SerializeField] private SoundEffect guardUp;
        [Tooltip("Heavy attack reaches full charge. Empty = silent.")]
        [SerializeField] private SoundEffect heavyFullCharge;

        [Header("Skills")]
        [Tooltip("A spinning-top skill launches (ricochet, pinball, spin).")]
        [SerializeField] private SoundEffect skillLaunch;

        [Header("Ricochet rhythm")]
        [Tooltip("Every landing on a target: the beat. Most important.")]
        [SerializeField] private SoundEffect ricochetBeat;
        [SerializeField] private SoundEffect ricochetPerfect;
        [SerializeField] private SoundEffect ricochetGood;
        [Tooltip("Missed: no press in time, or too late.")]
        [SerializeField] private SoundEffect ricochetMiss;
        [Tooltip("Too early (or during the early-press lockout).")]
        [SerializeField] private SoundEffect ricochetEarly;
        [Tooltip("Fight chain broken by a miss: the closing beat after the miss sound. Empty = silent.")]
        [SerializeField] private SoundEffect ricochetChainBroken;
        [Tooltip("Ricochet just became ready (cooldown over or energy back). Empty = silent.")]
        [SerializeField] private SoundEffect ricochetReady;

        public SoundEffect Swing => swing;
        public SoundEffect Dodge => dodge;
        public SoundEffect GuardUp => guardUp;
        public SoundEffect HeavyFullCharge => heavyFullCharge;
        public SoundEffect SkillLaunch => skillLaunch;
        public SoundEffect RicochetBeat => ricochetBeat;
        public SoundEffect RicochetPerfect => ricochetPerfect;
        public SoundEffect RicochetGood => ricochetGood;
        public SoundEffect RicochetMiss => ricochetMiss;
        public SoundEffect RicochetEarly => ricochetEarly;
        public SoundEffect RicochetChainBroken => ricochetChainBroken;
        public SoundEffect RicochetReady => ricochetReady;
    }
}
