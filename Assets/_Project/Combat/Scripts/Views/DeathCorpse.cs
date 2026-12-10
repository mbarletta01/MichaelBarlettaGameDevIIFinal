using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>Left-behind death frames: play once, hold, fade, gone. Game time. Made by DeathAnimationView.</summary>
    public class DeathCorpse : MonoBehaviour
    {
        private SpriteRenderer sr;
        private Sprite[] frames;
        private float fps;
        private float linger;
        private float fade;
        private float time;
        private Color baseColor;

        public void Play(SpriteRenderer renderer, Sprite[] deathFrames, float framesPerSecond, float lingerSeconds, float fadeSeconds)
        {
            sr = renderer;
            frames = deathFrames;
            fps = Mathf.Max(0.1f, framesPerSecond);
            linger = lingerSeconds;
            fade = fadeSeconds;
            baseColor = sr.color;
            sr.sprite = frames[0];
        }

        private void Update()
        {
            if (sr == null) return;
            time += Time.deltaTime;

            float playTime = frames.Length / fps;
            sr.sprite = frames[Mathf.Min(Mathf.FloorToInt(time * fps), frames.Length - 1)];

            float fadeStart = playTime + linger;
            if (time < fadeStart) return;
            float t = fade > 0f ? (time - fadeStart) / fade : 1f;
            if (t >= 1f) { Destroy(gameObject); return; }
            sr.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * (1f - t));
        }
    }
}
