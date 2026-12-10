using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>Fight-wide rules. Only Max Attackers attack at once; the rest circle until a turn frees up.</summary>
    [CreateAssetMenu(fileName = "EncounterPacing", menuName = "GarlicGame/Enemies/Encounter Pacing")]
    public class EncounterPacingConfig : ScriptableObject
    {
        [Header("Attack Turns")]
        [Tooltip("Simultaneous attackers. Lower = more readable.")]
        [SerializeField, Min(1)] private int maxAttackers = 2;
        [Tooltip("Turn timeout (s), so a stuck enemy can't hog it.")]
        [SerializeField, Min(0.5f)] private float turnTimeout = 5f;
        [Tooltip("Cooldown before taking another turn (s).")]
        [SerializeField, Min(0f)] private float turnRest = 0.6f;
        [Tooltip("Thrower keeps its turn until the shot lands / expires. Off = turn freed on release.")]
        [SerializeField] private bool shotsHoldTheTurn = true;

        [Header("Hold Fire")]
        [Tooltip("No new attacks on a player mid-ricochet. Attacks under way finish. Boss excluded: no turns.")]
        [SerializeField] private bool holdFireDuringChain = true;
        [Tooltip("Keep holding this long after the chain (game s). 0 = attack the moment it ends.")]
        [SerializeField, Min(0f)] private float holdFireGrace = 0.5f;

        [Header("Awareness")]
        [Tooltip("Forget the player after this long out of range (s); reaction beat replays.")]
        [SerializeField, Min(0f)] private float forgetTargetAfter = 3f;

        public int MaxAttackers => maxAttackers;
        public float TurnTimeout => turnTimeout;
        public float TurnRest => turnRest;
        public bool ShotsHoldTheTurn => shotsHoldTheTurn;
        public bool HoldFireDuringChain => holdFireDuringChain;
        public float HoldFireGrace => holdFireGrace;
        public float ForgetTargetAfter => forgetTargetAfter;
    }
}
