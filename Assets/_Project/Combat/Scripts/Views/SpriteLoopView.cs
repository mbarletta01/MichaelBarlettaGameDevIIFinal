using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>Loops a few frames on a SpriteRenderer (projectiles, effects). Game time. View only.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteLoopView : MonoBehaviour
    {
        [SerializeField] private Sprite[] frames = new Sprite[0];
        [Tooltip("Frames per second.")]
        [SerializeField, Min(0.1f)] private float framesPerSecond = 10f;

        private SpriteRenderer sr;
        private float time;

        private void Awake() => sr = GetComponent<SpriteRenderer>();

        private void Update()
        {
            if (frames.Length == 0) return;
            time += Time.deltaTime;
            sr.sprite = frames[Mathf.FloorToInt(time * framesPerSecond) % frames.Length];
        }
    }
}
