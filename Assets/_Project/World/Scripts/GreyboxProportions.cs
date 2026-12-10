using UnityEngine;
using UnityEngine.Serialization;

namespace GarlicGame.Data
{
    /// <summary>Greybox sizes for non-combatants: rooms, boss body, NPCs. Combatant sizes: Size on each Stats asset.</summary>
    [CreateAssetMenu(fileName = "GreyboxProportions", menuName = "GarlicGame/Greybox Proportions")]
    public class GreyboxProportions : ScriptableObject
    {
        [Header("NPCs (height in tiles)")]
        [FormerlySerializedAs("player")] // was the player's size, which NPCs copied
        [SerializeField, Min(0.1f)] private float npc = 1.2f;

        [Header("Boss (tiles)")]
        [Tooltip("Width x height of the boss's visible body.")]
        [SerializeField] private Vector2 bossBody = new Vector2(7f, 8f);
        [Tooltip("Solid base height; the rest can be walked behind.")]
        [SerializeField, Min(0.1f)] private float bossSolidBaseHeight = 2.5f;

        [Header("Rooms (walkable interior, tiles)")]
        [SerializeField] private Vector2 enemyGymRoom = new Vector2(40f, 24f);
        [SerializeField] private Vector2 bossGymRoom = new Vector2(36f, 28f);

        public float Npc => npc;
        public Vector2 BossBody => bossBody;
        public float BossSolidBaseHeight => bossSolidBaseHeight;
        public Vector2 EnemyGymRoom => enemyGymRoom;
        public Vector2 BossGymRoom => bossGymRoom;
    }
}
