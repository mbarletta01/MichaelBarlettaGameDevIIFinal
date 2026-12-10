using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>Game-wide sound: volumes, voice limit, stereo. Resources/SoundSettings; defaults if missing.</summary>
    public class SoundSettings : ScriptableObject
    {
        public const string ResourceName = "SoundSettings";

        [SerializeField, Range(0f, 1f)] private float masterVolume = 1f;
        [Tooltip("Sound effects volume.")]
        [SerializeField, Range(0f, 1f)] private float effectsVolume = 0.8f;
        [Tooltip("Max simultaneous sounds; oldest cut.")]
        [SerializeField, Range(4, 64)] private int voices = 24;
        [Tooltip("Distance from camera for full pan (tiles). 0 = all centred.")]
        [SerializeField, Min(0f)] private float stereoWidth = 14f;
        [Tooltip("Max pan (0 = centred, 1 = one ear). Subtle.")]
        [SerializeField, Range(0f, 1f)] private float maxPan = 0.5f;

        public float MasterVolume => masterVolume;
        public float EffectsVolume => effectsVolume;
        public int Voices => voices;
        public float StereoWidth => stereoWidth;
        public float MaxPan => maxPan;

        private static SoundSettings loaded;
        private static bool triedLoading;
        private static SoundSettings fallback;

        /// <summary>Settings from Resources, or defaults.</summary>
        public static SoundSettings Current
        {
            get
            {
                if (!triedLoading)
                {
                    loaded = Resources.Load<SoundSettings>(ResourceName);
                    triedLoading = true;
                }
                if (loaded != null) return loaded;
                if (fallback == null) fallback = CreateInstance<SoundSettings>();
                return fallback;
            }
        }
    }
}
