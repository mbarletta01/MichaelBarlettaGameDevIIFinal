using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// One game sound. Swap the Clips; no code changes.
    /// Several clips = random pick, no immediate repeat. Slight volume / pitch variation.
    /// </summary>
    [CreateAssetMenu(fileName = "Sound_", menuName = "GarlicGame/Sound Effect")]
    public class SoundEffect : ScriptableObject
    {
        [Tooltip("One is picked at random each time it plays.")]
        [SerializeField] private AudioClip[] clips = new AudioClip[0];
        [SerializeField, Range(0f, 1f)] private float volume = 0.8f;
        [Tooltip("Random volume change each play, up to this much quieter.")]
        [SerializeField, Range(0f, 0.5f)] private float volumeVariation = 0.1f;
        [Tooltip("Random pitch range (1 = as recorded).")]
        [SerializeField] private Vector2 pitchRange = new Vector2(0.95f, 1.05f);
        [Tooltip("Replay cooldown (real s); stops stacked copies. 0 = none.")]
        [SerializeField, Min(0f)] private float minInterval = 0.04f;

        private int lastIndex = -1;

        public float Volume => volume;
        public float VolumeVariation => volumeVariation;
        public Vector2 PitchRange => pitchRange;
        public float MinInterval => minInterval;
        public bool HasClips => clips != null && clips.Length > 0;
        /// <summary>All clips, read-only (measuring). Playing goes through PickClip.</summary>
        public System.Collections.Generic.IReadOnlyList<AudioClip> Clips => clips ?? new AudioClip[0];

        /// <summary>Random clip, avoiding a repeat. Null if none.</summary>
        public AudioClip PickClip()
        {
            if (!HasClips) return null;
            if (clips.Length == 1) return clips[0];
            int index = Random.Range(0, clips.Length - 1);
            if (index >= lastIndex) index++; // skip the one played last time
            lastIndex = index;
            return clips[index];
        }
    }
}
