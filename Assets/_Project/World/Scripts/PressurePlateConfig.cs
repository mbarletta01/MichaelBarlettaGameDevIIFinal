using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>Shared pressure plate feel. What presses it is per plate.</summary>
    [CreateAssetMenu(fileName = "PressurePlate", menuName = "GarlicGame/World/Pressure Plate Config")]
    public class PressurePlateConfig : ScriptableObject
    {
        [Tooltip("Stays on this long after the weight leaves (s). Stops flicker as things step over it.")]
        [SerializeField, Min(0f)] private float releaseDelay = 0.2f;
        [Tooltip("Weight check size (fraction of the plate). Lower = must be more centred.")]
        [SerializeField, Range(0.2f, 1f)] private float pressArea = 0.8f;

        [Header("Look (the view reads these)")]
        [SerializeField] private Color upColor = new Color(0.55f, 0.55f, 0.6f);
        [SerializeField] private Color downColor = new Color(0.4f, 1f, 0.5f);
        [Tooltip("Sinks this far when pressed (tiles).")]
        [SerializeField, Min(0f)] private float pressDepth = 0.04f;

        public float ReleaseDelay => releaseDelay;
        public float PressArea => pressArea;
        public Color UpColor => upColor;
        public Color DownColor => downColor;
        public float PressDepth => pressDepth;
    }
}
