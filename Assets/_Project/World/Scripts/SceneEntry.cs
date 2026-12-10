using System;
using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>Named arrival spot for doors. A couple of tiles in front of the door. Names unique per scene.</summary>
    public class SceneEntry : MonoBehaviour
    {
        [Tooltip("The name doors use to send the player here, e.g. FromArena.")]
        [SerializeField] private string entryId = "Entry";

        [Tooltip("Which way the player faces on arrival.")]
        [SerializeField] private Vector2 facing = Vector2.down;

        public string EntryId => entryId;
        public Vector2 Facing => facing;

        /// <summary>Entry with this name, or null.</summary>
        public static SceneEntry Find(string id)
        {
            foreach (SceneEntry entry in FindObjectsByType<SceneEntry>())
                if (string.Equals(entry.entryId, id, StringComparison.OrdinalIgnoreCase)) return entry;
            return null;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.3f, 1f, 0.6f, 0.9f);
            Gizmos.DrawWireSphere(transform.position, 0.35f);
            Gizmos.DrawLine(transform.position, transform.position + (Vector3)facing.normalized * 0.8f);
        }
    }
}
