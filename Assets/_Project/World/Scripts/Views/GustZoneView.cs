using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>
    /// Draws a GustZone as streak particles: a few drifting when calm, more in the warning, fast during a gust.
    /// Fits the particles to the zone's area. Never changes gameplay.
    /// </summary>
    [RequireComponent(typeof(GustZone))]
    public class GustZoneView : MonoBehaviour
    {
        [SerializeField] private ParticleSystem streaks;

        [Header("Streaks per tile² per second")]
        [Tooltip("Still air: just shows where the wind is.")]
        [SerializeField, Min(0f)] private float calmDensity = 0.15f;
        [Tooltip("Telegraph before a gust.")]
        [SerializeField, Min(0f)] private float warningDensity = 0.8f;
        [Tooltip("During a gust, at full strength.")]
        [SerializeField, Min(0f)] private float blowingDensity = 2.5f;

        [Header("Streak speed (tiles/s)")]
        [SerializeField, Min(0f)] private float calmSpeed = 0.4f;
        [SerializeField, Min(0f)] private float warningSpeed = 1.5f;
        [Tooltip("× the gust's push speed.")]
        [SerializeField, Min(0f)] private float blowingSpeedScale = 2f;

        private GustZone zone;

        private void Awake()
        {
            zone = GetComponent<GustZone>();
            if (streaks == null) streaks = GetComponentInChildren<ParticleSystem>();
        }

        private void Start() => FitToArea();

        private void FitToArea()
        {
            if (streaks == null) return;
            Bounds area = zone.Area;
            var shape = streaks.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.position = streaks.transform.InverseTransformPoint(area.center);
            shape.scale = new Vector3(area.size.x, area.size.y, 0.01f);
        }

        private void Update()
        {
            if (streaks == null || zone.Config == null) return;
            Bounds area = zone.Area;
            float tiles = area.size.x * area.size.y;

            float density, speed;
            switch (zone.Phase)
            {
                case GustPhase.Warning: density = warningDensity; speed = warningSpeed; break;
                case GustPhase.Blowing:
                    density = Mathf.Lerp(warningDensity, blowingDensity, zone.Strength);
                    speed = Mathf.Max(warningSpeed, zone.Config.PushSpeed * blowingSpeedScale * zone.Strength);
                    break;
                default: density = calmDensity; speed = calmSpeed; break;
            }

            var emission = streaks.emission;
            emission.rateOverTime = density * tiles;
            var velocity = streaks.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            Vector2 v = zone.Direction * speed;
            velocity.x = v.x;
            velocity.y = v.y;
            velocity.z = 0f;
        }
    }
}
