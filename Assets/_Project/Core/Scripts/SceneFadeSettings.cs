using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>Scene-change fade (SceneFade). Resources/SceneFadeSettings.</summary>
    [CreateAssetMenu(fileName = "SceneFadeSettings", menuName = "GarlicGame/Video/Scene Fade Settings")]
    public class SceneFadeSettings : ScriptableObject
    {
        [Tooltip("Fade-out (real s). 0 = cut.")]
        [SerializeField, Min(0f)] private float fadeOutSeconds = 0.25f;
        [Tooltip("Hold fully covered after load (s); hides camera settle and first-frame hitch.")]
        [SerializeField, Min(0f)] private float holdSeconds = 0.08f;
        [Tooltip("Fade-in (real s).")]
        [SerializeField, Min(0f)] private float fadeInSeconds = 0.35f;
        [Tooltip("The colour the screen fades through.")]
        [SerializeField] private Color color = Color.black;
        [Tooltip("Freeze during fade-out: no hits through doors.")]
        [SerializeField] private bool freezeWhileFadingOut = true;
        [Tooltip("Max fade step per frame (s); stops the long load frame skipping the fade-in.")]
        [SerializeField, Min(0.001f)] private float maxStepPerFrame = 1f / 30f;

        public float FadeOutSeconds => fadeOutSeconds;
        public float HoldSeconds => holdSeconds;
        public float FadeInSeconds => fadeInSeconds;
        public Color Color => color;
        public bool FreezeWhileFadingOut => freezeWhileFadingOut;
        public float MaxStepPerFrame => maxStepPerFrame;

        private static SceneFadeSettings current;
        /// <summary>Fade settings from Resources, or defaults.</summary>
        public static SceneFadeSettings Current
        {
            get
            {
                if (current == null) current = Resources.Load<SceneFadeSettings>("SceneFadeSettings");
                if (current == null) current = CreateInstance<SceneFadeSettings>();
                return current;
            }
        }
    }
}
