using UnityEngine;

namespace GarlicGame.Player
{
    public enum AimSnap
    {
        Free,
        EightWay,
        FourWay,
    }

    /// <summary>How a hold turns into a heavy attack.</summary>
    public enum HeavyStart
    {
        /// <summary>Light attack on press; holding then starts the charge. No light delay.</summary>
        AfterLightAttack,
        /// <summary>Tap = light on release, hold = charge. Cleaner, but lights wait for release.</summary>
        HoldInsteadOfLight,
    }

    /// <summary>How the attack button is read for every weapon (PlayerAttack): buffer, aim, light combo, hold for heavy.</summary>
    [CreateAssetMenu(fileName = "AttackInput", menuName = "GarlicGame/Weapons/Attack Input")]
    public class AttackInputConfig : ScriptableObject
    {
        [Tooltip("Input buffer (s).")]
        [SerializeField, Min(0f)] private float inputBuffer = 0.15f;

        [Header("Aim")]
        [Tooltip("Mouse attacks aim at the cursor.")]
        [SerializeField] private bool aimAtMouseOnClick = true;
        [Tooltip("Light mouse aim: Free = exact; Eight / Four Way = snapped.")]
        [SerializeField] private AimSnap mouseAimSnap = AimSnap.Free;

        [Header("Aim assist (bends an attack toward the enemy you most likely meant)")]
        // On/off is the player's option (PlayerOptions). These are the design numbers.
        [Tooltip("Assist angle either side (deg). Bigger = more forgiving.")]
        [SerializeField, Range(0f, 90f)] private float assistAngle = 30f;
        [Tooltip("Assist range (tiles). A bit beyond reach.")]
        [SerializeField, Min(0f)] private float assistRange = 3.5f;
        [Tooltip("Bend: 1 = straight at the enemy, 0 = off.")]
        [SerializeField, Range(0f, 1f)] private float assistStrength = 1f;
        [Tooltip("Also bend heavies on release. Off: aimed via preview.")]
        [SerializeField] private bool assistHeavies = false;

        [Header("Light combo")]
        [Tooltip("After a light ends, a tap within this (s) plays the next step; later = step 1.")]
        [SerializeField, Min(0f)] private float comboResetTime = 0.3f;

        [Header("Heavy attacks (hold)")]
        [SerializeField] private HeavyStart heavyStart = HeavyStart.AfterLightAttack;
        [Tooltip("Hold time to count as a hold (s).")]
        [SerializeField, Min(0.05f)] private float holdForHeavy = 0.25f;
        [Tooltip("A dodge can cut a charge short (nothing fires).")]
        [SerializeField] private bool dodgeCancelsCharge = true;
        [Tooltip("A skill can cut a charge short (nothing fires).")]
        [SerializeField] private bool skillCancelsCharge = true;

        public float InputBuffer => inputBuffer;
        public float ComboResetTime => comboResetTime;
        public bool AimAtMouseOnClick => aimAtMouseOnClick;
        public AimSnap MouseAimSnap => mouseAimSnap;
        public float AssistAngle => assistAngle;
        public float AssistRange => assistRange;
        public float AssistStrength => assistStrength;
        public bool AssistHeavies => assistHeavies;
        public HeavyStart HeavyStart => heavyStart;
        public float HoldForHeavy => holdForHeavy;
        public bool DodgeCancelsCharge => dodgeCancelsCharge;
        public bool SkillCancelsCharge => skillCancelsCharge;
    }
}
