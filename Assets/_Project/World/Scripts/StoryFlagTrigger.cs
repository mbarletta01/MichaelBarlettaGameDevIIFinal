using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Systems;
using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>
    /// Sets story flags when the room starts, or when a player walks in (needs a trigger collider).
    /// For story events with no other source: "reached the merchant", dev-room unlocks.
    /// Flags are saved and never unset, so this fires once per game in effect.
    /// </summary>
    public class StoryFlagTrigger : MonoBehaviour
    {
        public enum When { RoomStart, PlayerEnters }

        [Tooltip("Story flags to set.")]
        [SerializeField] private string[] flags = { "" };
        [Tooltip("Room Start = on load. Player Enters = walking into this object's trigger.")]
        [SerializeField] private When setWhen = When.RoomStart;

        private void Start()
        {
            if (setWhen == When.RoomStart) SetAll("room start");
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (setWhen != When.PlayerEnters) return;
            CombatTarget player = other.GetComponentInParent<CombatTarget>(); // only players carry one
            if (player == null) return;
            SetAll($"{player.name} walked in");
        }

        private void SetAll(string why)
        {
            GameSession session = GameSession.Instance;
            foreach (string flag in flags)
            {
                if (string.IsNullOrEmpty(flag) || session.HasFlag(flag)) continue;
                session.SetFlag(flag);
                GameLog.Write(LogCategory.State, $"Story flag {flag} set by {name} ({why})", this);
            }
        }
    }
}
