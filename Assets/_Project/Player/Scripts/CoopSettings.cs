using UnityEngine;
using UnityEngine.InputSystem;

namespace GarlicGame.Data
{
    /// <summary>Local co-op joining (CoopJoin). Resources/CoopSettings. Online: see COOP_NOTES.md.</summary>
    [CreateAssetMenu(fileName = "CoopSettings", menuName = "GarlicGame/Co-op Settings")]
    public class CoopSettings : ScriptableObject
    {
        [Tooltip("Join button on an unused gamepad. Not in the input asset: must hear every pad.")]
        [SerializeField] private InputAction joinButton = new InputAction("Join", InputActionType.Button, "<Gamepad>/start");

        [Tooltip("Prefab for a joining player.")]
        [SerializeField] private GameObject playerPrefab;

        [Tooltip("Most players at once, player 1 included.")]
        [SerializeField, Range(1, 4)] private int maxPlayers = 2;

        [Tooltip("Join spawn offset from player 1 (tiles); also after doors.")]
        [SerializeField] private Vector2 spawnOffset = new Vector2(1.5f, 0f);

        public InputAction JoinButton => joinButton;
        public GameObject PlayerPrefab => playerPrefab;
        public int MaxPlayers => maxPlayers;
        public Vector2 SpawnOffset => spawnOffset;

        private static CoopSettings current;
        /// <summary>Co-op settings from Resources, or defaults.</summary>
        public static CoopSettings Current
        {
            get
            {
                if (current == null) current = Resources.Load<CoopSettings>("CoopSettings");
                if (current == null) current = CreateInstance<CoopSettings>();
                return current;
            }
        }
    }
}
