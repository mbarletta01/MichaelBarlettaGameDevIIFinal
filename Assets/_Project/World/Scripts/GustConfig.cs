using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>A kind of wind: push and gust timing. One asset per kind, shared by every GustZone using it.</summary>
    [CreateAssetMenu(fileName = "Gust_", menuName = "GarlicGame/World/Gust")]
    public class GustConfig : ScriptableObject
    {
        [Header("Push")]
        [Tooltip("Push at full strength (tiles/s). Player walks at 5.")]
        [SerializeField, Min(0f)] private float pushSpeed = 4f;
        [Tooltip("Scale by each character's knockback weight (light blows further).")]
        [SerializeField] private bool useWeight = true;
        [SerializeField] private bool pushesPlayers = true;
        [SerializeField] private bool pushesEnemies = true;

        [Header("Gust cycle (s)")]
        [Tooltip("On: blows nonstop (a steady draft). Cycle below ignored.")]
        [SerializeField] private bool alwaysOn;
        [Tooltip("Still air between gusts.")]
        [SerializeField, Min(0f)] private float calm = 2.5f;
        [Tooltip("Telegraph before a gust: streaks, no push.")]
        [SerializeField, Min(0f)] private float warning = 0.8f;
        [Tooltip("Gust length, ramps included.")]
        [SerializeField, Min(0.05f)] private float blow = 1.5f;
        [Tooltip("Strength rises from 0 over this.")]
        [SerializeField, Min(0f)] private float rampIn = 0.2f;
        [Tooltip("Strength falls to 0 over this.")]
        [SerializeField, Min(0f)] private float rampOut = 0.3f;

        public float PushSpeed => pushSpeed;
        public bool UseWeight => useWeight;
        public bool PushesPlayers => pushesPlayers;
        public bool PushesEnemies => pushesEnemies;
        public GustTiming Timing => new GustTiming(calm, warning, blow, rampIn, rampOut, alwaysOn);
    }
}
