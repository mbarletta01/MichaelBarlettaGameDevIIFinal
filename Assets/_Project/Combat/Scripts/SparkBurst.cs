using GarlicGame.Systems;
using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>
    /// Placeholder hit sparks: streaks that fly, slow, shrink, vanish. Code-built, no assets.
    /// Scaled time: hitstop freezes them mid-air.
    /// </summary>
    public class SparkBurst : MonoBehaviour
    {
        private static Sprite squareSprite;

        private Transform[] sparks;
        private Vector2[] velocities;
        private float lifetime;
        private float drag;
        private float size;
        private float age;

        /// <param name="direction">Spray direction. Zero = all around.</param>
        /// <param name="spreadDegrees">Cone angle. 360 = all around.</param>
        private static readonly Unity.Profiling.ProfilerMarker SpawnMarker = new Unity.Profiling.ProfilerMarker("Garlic.SparkBurst.Spawn");

        public static void Spawn(Vector2 center, Vector2 direction, float spreadDegrees, int count, Vector2 speedRange,
            float drag, float lifetime, float size, Color color)
        {
            using var _ = SpawnMarker.Auto(); // cost shows in the Profiler and FrameCostProbe
            if (count <= 0) return;

            var go = new GameObject("Sparks");
            go.transform.position = center;
            var burst = go.AddComponent<SparkBurst>();
            burst.lifetime = Mathf.Max(0.02f, lifetime);
            burst.drag = drag;
            burst.size = size;
            burst.sparks = new Transform[count];
            burst.velocities = new Vector2[count];

            bool radial = direction.sqrMagnitude < 0.0001f || spreadDegrees >= 360f;
            float baseAngle = radial ? 0f : Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

            for (int i = 0; i < count; i++)
            {
                // Radial: evenly spaced with jitter. Cone: random in the spread.
                float angle = radial
                    ? 360f * i / count + Random.Range(-180f / count, 180f / count)
                    : baseAngle + Random.Range(-spreadDegrees * 0.5f, spreadDegrees * 0.5f);
                float rad = angle * Mathf.Deg2Rad;
                burst.velocities[i] = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * Random.Range(speedRange.x, speedRange.y);

                var spark = new GameObject("Spark");
                spark.transform.SetParent(go.transform, false);
                spark.transform.localRotation = Quaternion.Euler(0f, 0f, angle); // streak points along its motion
                var sr = spark.AddComponent<SpriteRenderer>();
                sr.sprite = SquareSprite;
                sr.color = color;
                sr.sharedMaterial = DebugShapes.DefaultMaterial;
                sr.sortingLayerID = SortingLayers.Effects;
                sr.sortingOrder = 15; // over characters and telegraph rings
                burst.sparks[i] = spark.transform;
            }
            burst.ApplyScale(1f);
        }

        private void Update()
        {
            age += Time.deltaTime;
            float t = age / lifetime;
            if (t >= 1f) { Destroy(gameObject); return; }

            for (int i = 0; i < sparks.Length; i++)
            {
                velocities[i] = Vector2.MoveTowards(velocities[i], Vector2.zero, drag * Time.deltaTime);
                sparks[i].position += (Vector3)(velocities[i] * Time.deltaTime);
            }
            ApplyScale(1f - t); // shrink to nothing
        }

        // A streak: long along its motion, thin across it.
        private void ApplyScale(float fraction)
        {
            var scale = new Vector3(size * fraction, size * 0.35f * fraction, 1f);
            foreach (Transform s in sparks) s.localScale = scale;
        }

        /// <summary>1x1-tile white square from the built-in white texture.</summary>
        private static Sprite SquareSprite
        {
            get
            {
                if (squareSprite == null)
                {
                    Texture2D tex = Texture2D.whiteTexture;
                    squareSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width);
                }
                return squareSprite;
            }
        }
    }
}
