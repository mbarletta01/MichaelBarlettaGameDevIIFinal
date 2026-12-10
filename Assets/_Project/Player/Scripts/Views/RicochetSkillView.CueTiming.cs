using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Player
{
    // RicochetSkillView, CUE TIMING: one Timing log line per fight hit. When each cue peaked vs when the hit landed.
    //   Ring cues: approach ring turns green (window opens), turns gold (PERFECT opens), lands on the target ring.
    //   Body: feet collider touches the target collider (physics position; the drawn sprite is interpolated).
    //   Sound: beat sound starts on the hit frame; peak = output buffer + loudest sample in the clip (estimate).
    // Game ms: Time.time (slow motion stretches real time, freezes stop game time). Real ms: what the player sees.
    // Measures only, never changes what is drawn. Off unless the Timing log category is on.
    public partial class RicochetSkillView
    {
        private struct CueStamp
        {
            public bool Seen;
            public float Game, Real;
        }

        private float cueBeat = -1f; // NextHitTime being watched
        private CueStamp cueGreen, cueGold, cueLanded, cueTouch;
        private CueStamp hitGreen, hitGold, hitLanded, hitTouch; // copied at the hit: the next beat starts that frame
        private float hitScheduled, hitGame;
        private int hitFrame = -1, hitNumber;
        private PlayerSoundsView soundsView;
        private readonly Dictionary<AudioClip, float> clipPeaks = new Dictionary<AudioClip, float>();

        private bool MeasuringCues =>
            skill.IsFighting && skill.Config.RequireTimedPress && GameLog.IsOn(LogCategory.Timing);

        /// <summary>From OnBounced (physics step). Keeps this beat's stamps; the line is written in LateUpdate.</summary>
        private void CueHitLanded(int hitsSoFar)
        {
            if (!MeasuringCues || cueBeat < 0f) return;
            hitGreen = cueGreen;
            hitGold = cueGold;
            hitLanded = cueLanded;
            hitTouch = cueTouch;
            hitScheduled = cueBeat;
            hitGame = Time.time;
            hitFrame = Time.frameCount;
            hitNumber = hitsSoFar;
            cueBeat = -1f;
        }

        /// <summary>Every LateUpdate, after the ring was drawn.</summary>
        private void MeasureCues()
        {
            if (hitFrame == Time.frameCount) WriteCueLine(Time.unscaledTime); // the last hit too: chain already over
            if (!MeasuringCues || !skill.IsTripping)
            {
                cueBeat = -1f;
                return;
            }

            float beat = skill.NextHitTime;
            if (!Mathf.Approximately(beat, cueBeat))
            {
                cueBeat = beat;
                cueGreen = cueGold = cueLanded = cueTouch = default;
                feetApart = false;
            }
            // Same rules as DrawApproachRing's colours and size.
            float untilBeat = beat - Time.time;
            Stamp(ref cueGreen, untilBeat <= skill.WindowBeforeNow);
            Stamp(ref cueGold, Mathf.Abs(untilBeat) <= skill.PerfectWindowNow);
            Stamp(ref cueLanded, untilBeat <= 0f);
            bool touching = FeetTouch(skill.NextTarget);
            Stamp(ref cueTouch, touching && feetApart); // bouncing off the same target: wait until it left
            feetApart |= !touching;
        }

        private bool feetApart; // this beat's target was not touching at some point

        private static void Stamp(ref CueStamp stamp, bool now)
        {
            if (stamp.Seen || !now) return;
            stamp = new CueStamp { Seen = true, Game = Time.time, Real = Time.unscaledTime };
        }

        private bool FeetTouch(Hurtbox target)
        {
            Collider2D feet = skill.BodyCollider;
            if (feet == null || target == null || target.Collider == null) return false;
            return Physics2D.Distance(feet, target.Collider).distance <= 0f;
        }

        /// <summary>"lands 12ms (16 real) before". Not seen before the hit = on the hit frame.</summary>
        private string Lead(CueStamp cue, float hitReal)
        {
            if (!cue.Seen) return "with the hit";
            float game = (hitGame - cue.Game) * 1000f, real = (hitReal - cue.Real) * 1000f;
            return $"{Mathf.Abs(game):0}ms ({Mathf.Abs(real):0} real) {(game >= 0f ? "before" : "after")}";
        }

        private void WriteCueLine(float hitReal)
        {
            hitFrame = -1;
            GameLog.Write(LogCategory.Timing,
                $"Ricochet cue, hit {hitNumber}: lands {(hitGame - hitScheduled) * 1000f:0}ms after the beat · " +
                $"ring green {Lead(hitGreen, hitReal)} · ring gold {Lead(hitGold, hitReal)} · " +
                $"ring lands {Lead(hitLanded, hitReal)} · feet touch {Lead(hitTouch, hitReal)} · " +
                $"beat sound peak {BeatSoundLag()} after (real)", this);
        }

        /// <summary>"+51ms (buffer 43 + clip 8)". Real ms after the hit frame.</summary>
        private string BeatSoundLag()
        {
            if (soundsView == null) soundsView = GetComponent<PlayerSoundsView>();
            SoundEffect beat = soundsView != null && soundsView.Sounds != null ? soundsView.Sounds.RicochetBeat : null;
            if (beat == null || !beat.HasClips) return "n/a (no beat sound)";

            AudioSettings.GetDSPBufferSize(out int bufferLength, out int buffers);
            int rate = AudioSettings.outputSampleRate;
            float buffer = rate > 0 ? bufferLength * (float)buffers / rate * 1000f : 0f;
            // Several clips: the slowest peak (worst case).
            float peak = -1f;
            foreach (AudioClip clip in beat.Clips)
                if (clip != null) peak = Mathf.Max(peak, ClipPeak(clip) * 1000f);
            return peak < 0f ? $"+{buffer:0}ms + clip peak unknown (buffer {buffer:0})"
                : $"+{buffer + peak:0}ms (buffer {buffer:0} + clip {peak:0})";
        }

        /// <summary>Seconds to the loudest sample. -1 = can't read (compressed / streaming).</summary>
        private float ClipPeak(AudioClip clip)
        {
            if (clipPeaks.TryGetValue(clip, out float cached)) return cached;
            float peakTime = -1f;
            if (clip.loadType == AudioClipLoadType.DecompressOnLoad && clip.samples > 0)
            {
                var data = new float[clip.samples * clip.channels];
                if (clip.GetData(data, 0))
                {
                    int loudest = 0;
                    for (int i = 1; i < data.Length; i++)
                        if (Mathf.Abs(data[i]) > Mathf.Abs(data[loudest])) loudest = i;
                    peakTime = loudest / clip.channels / (float)clip.frequency;
                }
            }
            clipPeaks[clip] = peakTime;
            return peakTime;
        }
    }
}
