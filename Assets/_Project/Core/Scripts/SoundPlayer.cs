using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>
    /// Plays sounds: SoundPlayer.Play(sound[, worldPosition]). Called by sound views, never gameplay.
    /// - AudioSource pool (SoundSettings.Voices), self-creating; oldest cut when full.
    /// - Real time; nothing starts while paused.
    /// - Positioned sounds pan by screen side.
    /// - Min Interval stops identical bursts.
    /// - GameLog Sound category (off by default).
    /// - Missing / broken clips: one warning, never an exception (would end the raising skill).
    /// </summary>
    public class SoundPlayer : MonoBehaviour
    {
        private static SoundPlayer instance;

        private readonly List<AudioSource> sources = new List<AudioSource>();
        private readonly Dictionary<SoundEffect, float> lastPlayed = new Dictionary<SoundEffect, float>();
        private readonly HashSet<SoundEffect> warnedBroken = new HashSet<SoundEffect>();
        private int next; // round-robin: the source used least recently

        /// <summary>Play centred (UI, player skills).</summary>
        public static void Play(SoundEffect sound) => Play(sound, null);

        /// <summary>Play at a world position (panned).</summary>
        public static void Play(SoundEffect sound, Vector2? worldPosition)
        {
            if (sound == null || !sound.HasClips || HitStop.IsPaused) return;
            EnsureInstance();
            instance.PlayNow(sound, worldPosition);
        }

        private static void EnsureInstance()
        {
            if (instance != null) return;
            var go = new GameObject("[SoundPlayer]");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<SoundPlayer>();
        }

        private void PlayNow(SoundEffect sound, Vector2? worldPosition)
        {
            float now = Time.unscaledTime;
            if (sound.MinInterval > 0f && lastPlayed.TryGetValue(sound, out float last) && now - last < sound.MinInterval) return;
            lastPlayed[sound] = now;

            AudioClip clip = sound.PickClip();
            if (!IsPlayable(clip))
            {
                WarnBrokenOnce(sound);
                return;
            }

            SoundSettings settings = SoundSettings.Current;
            AudioSource source = NextSource(settings.Voices);
            source.clip = clip;
            source.volume = sound.Volume * (1f - Random.Range(0f, sound.VolumeVariation)) *
                            settings.EffectsVolume * settings.MasterVolume *
                            PlayerOptions.EffectsVolume * PlayerOptions.MasterVolume; // the player's Options sliders on top
            source.pitch = Random.Range(Mathf.Min(sound.PitchRange.x, sound.PitchRange.y), Mathf.Max(sound.PitchRange.x, sound.PitchRange.y));
            source.panStereo = worldPosition.HasValue ? PanFor(worldPosition.Value, settings) : 0f;
            source.Play();
            GameLog.Write(LogCategory.Sound, $"{sound.name}: {source.clip.name} vol {source.volume:0.00} pitch {source.pitch:0.00}");
        }

        // Empty slot or undecodable file (e.g. LFS placeholder): nothing to play.
        private static bool IsPlayable(AudioClip clip) => clip != null && clip.loadState != AudioDataLoadState.Failed;

        // Warning, not error: Error Pause would stop play.
        private void WarnBrokenOnce(SoundEffect sound)
        {
            if (!warnedBroken.Add(sound)) return;
            string message = $"{sound.name}: a clip is missing or failed to import, so it was skipped. " +
                             "Check the SoundEffect's Clips list (and that the audio files are real, not LFS placeholders).";
            Debug.LogWarning(message, sound);
            GameLog.Write(LogCategory.Sound, message, sound);
        }

        private AudioSource NextSource(int voices)
        {
            while (sources.Count < voices)
            {
                var source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f; // 2D game: no 3D falloff, just a little stereo lean (PanFor)
                sources.Add(source);
            }
            // A free source if there is one; otherwise cut off the oldest.
            for (int i = 0; i < sources.Count; i++)
            {
                int index = (next + i) % sources.Count;
                if (!sources[index].isPlaying)
                {
                    next = (index + 1) % sources.Count;
                    return sources[index];
                }
            }
            AudioSource oldest = sources[next];
            next = (next + 1) % sources.Count;
            return oldest;
        }

        private static float PanFor(Vector2 worldPosition, SoundSettings settings)
        {
            Camera cam = Camera.main;
            if (cam == null || settings.StereoWidth <= 0f) return 0f;
            float side = (worldPosition.x - cam.transform.position.x) / settings.StereoWidth;
            return Mathf.Clamp(side, -1f, 1f) * settings.MaxPan;
        }
    }
}
