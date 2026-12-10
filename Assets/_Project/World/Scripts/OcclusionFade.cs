using System.Collections.Generic;
using GarlicGame.Combat;
using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>
    /// Tall sprite fades while the player is behind it: overlapping on screen and above its base.
    /// Alpha only, in LateUpdate (works with flashes and tells).
    /// </summary>
    public class OcclusionFade : MonoBehaviour
    {
        [Tooltip("The sprite to fade. Found in children if empty.")]
        [SerializeField] private SpriteRenderer spriteRenderer;

        [Tooltip("Alpha while behind. 0 = invisible, 1 = no fade.")]
        [SerializeField, Range(0f, 1f)] private float fadedAlpha = 0.35f;

        [Tooltip("How fast it fades in/out (alpha per second).")]
        [SerializeField, Min(0.1f)] private float fadeSpeed = 4f;

        [Tooltip("Player body center height, for the overlap test.")]
        [SerializeField] private float playerBodyHeight = 0.5f;

        private float alpha = 1f;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        private void LateUpdate()
        {
            if (spriteRenderer == null) return;

            // Fade if ANY player is behind it (co-op: nobody gets hidden).
            bool behind = false;
            if (spriteRenderer.enabled)
            {
                IReadOnlyList<CombatTarget> players = CombatTarget.Players; // index loop: no enumerator garbage
                for (int i = 0; i < players.Count && !behind; i++) behind = IsBehind(players[i].transform);
            }

            alpha = Mathf.MoveTowards(alpha, behind ? fadedAlpha : 1f, fadeSpeed * Time.unscaledDeltaTime);
            // Write only when it differs: others (flash, tells) may change the colour, so compare to what's there.
            Color c = spriteRenderer.color;
            if (c.a == alpha) return;
            c.a = alpha;
            spriteRenderer.color = c;
        }

        private bool IsBehind(Transform player)
        {
            Vector3 feet = player.position;
            Vector3 body = BodyScale.PointAboveFeet(player, playerBodyHeight);
            Bounds b = spriteRenderer.bounds;
            bool overlaps = body.x >= b.min.x && body.x <= b.max.x && body.y >= b.min.y && body.y <= b.max.y;
            return overlaps && feet.y > spriteRenderer.transform.position.y;
        }
    }
}
