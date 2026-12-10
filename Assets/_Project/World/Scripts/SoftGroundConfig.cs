using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// Diggable ground kind (SoftGround + SoftGroundView), shared by every patch.
    /// SoftGround stays dug; SoftGround_Sealing closes behind you. Duplicate for a new kind.
    /// </summary>
    [CreateAssetMenu(fileName = "SoftGround", menuName = "GarlicGame/World/Soft Ground Config")]
    public class SoftGroundConfig : ScriptableObject
    {
        [Header("Growing back")]
        [Tooltip("Refill delay after digging (s). -1 = stays dug. Dig maze ~1-2 s.")]
        [SerializeField] private float regrowAfter = -1f;
        [Tooltip("Retry delay if someone stands in a refilling cell (s).")]
        [SerializeField, Min(0.02f)] private float regrowRetry = 0.15f;

        [Header("Look (placeholders)")]
        [Tooltip("Colour of the dirt that sprays out as you dig.")]
        [SerializeField] private Color dirtColor = new Color(0.55f, 0.38f, 0.22f, 1f);
        [Tooltip("Dirt specks per cell dug.")]
        [SerializeField, Min(0f)] private float specksPerCell = 0.6f;
        [Tooltip("Speed range of the specks (tiles/sec).")]
        [SerializeField] private Vector2 speckSpeed = new Vector2(2f, 5f);
        [SerializeField, Min(0.05f)] private float speckLifetime = 0.35f;
        [SerializeField, Min(0.01f)] private float speckSize = 0.08f;
        [Tooltip("Sealing: warning ghost time before refill (s).")]
        [SerializeField, Min(0f)] private float warnBefore = 0.5f;
        [Tooltip("Ghost opacity just before refill (0-1).")]
        [SerializeField, Range(0f, 1f)] private float warnMaxAlpha = 0.6f;

        public float RegrowAfter => regrowAfter;
        public bool Regrows => regrowAfter >= 0f;
        public float RegrowRetry => regrowRetry;
        public Color DirtColor => dirtColor;
        public float SpecksPerCell => specksPerCell;
        public Vector2 SpeckSpeed => speckSpeed;
        public float SpeckLifetime => speckLifetime;
        public float SpeckSize => speckSize;
        public float WarnBefore => warnBefore;
        public float WarnMaxAlpha => warnMaxAlpha;
    }
}
