using System.Collections;
using System.Collections.Generic;
using GarlicGame.Data;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GarlicGame.Combat
{
    /// <summary>
    /// Freeze-frames: HitStop.Request(seconds). Overlaps extend, don't stack. RequestExtra adds on top (kills).
    /// The only thing that sets Time.timeScale (hitstop, pause, debug speed, slow motion).
    /// Debug game speed: [ / ] change, \ resets. Corner label when not 1. Resets every Play.
    /// RequestSlowMotion(scale, seconds): timed, real seconds.
    /// HoldSlowMotion(owner, scale) until ReleaseSlowMotion(owner). Slowest wins.
    /// Freeze-frames and pause override slow motion.
    /// </summary>
    public class HitStop : MonoBehaviour, IGuiDrawer
    {
        private static HitStop instance;
        private static bool paused;
        private static float pendingExtra; // RequestExtra this frame, added next Update

        [Header("Debug")]
        [Tooltip("Game speed when not frozen. 1 = normal. Debug only.")]
        [SerializeField, Range(0.1f, 2f)] private float gameSpeed = 1f;
        [Tooltip("[ slower, ] faster, \\ reset.")]
        [SerializeField] private bool speedHotkeys = true;
        [SerializeField, Min(0.01f)] private float hotkeyStep = 0.1f;

        private float endRealtime;
        private Coroutine running;

        private float slowScale = 1f;
        private float slowUntilRealtime = -1f;

        // Held slow motion: owner -> scale.
        private readonly Dictionary<object, float> slowHolds = new Dictionary<object, float>();

        public static bool IsActive => instance != null && instance.running != null;
        public static bool IsPaused => paused;

        /// <summary>Real seconds left of the running freeze-frame (0 = none).</summary>
        public static float FreezeTimeLeft =>
            instance != null && instance.running != null ? Mathf.Max(0f, instance.endRealtime - Time.unscaledTime) : 0f;

        /// <summary>Time scale when nothing is frozen.</summary>
        public static float GameSpeed => instance != null ? instance.gameSpeed : 1f;

        /// <summary>Unfrozen time scale: debug speed x slowest slow motion. Slow-downs don't multiply.</summary>
        private float NormalScale
        {
            get
            {
                float slow = Time.unscaledTime < slowUntilRealtime ? slowScale : 1f;
                foreach (float held in slowHolds.Values) slow = Mathf.Min(slow, held);
                return gameSpeed * slow;
            }
        }

        // Domain reload may be off: Play stopped mid-fade would leave `paused` on.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            paused = false;
            pendingExtra = 0f;
        }

        // Exists from Play start so speed can change before the first hit.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateOnLoad() => EnsureInstance();

        private static void EnsureInstance()
        {
            if (instance != null) return;
            // Self-creating runner so no scene setup is needed.
            var go = new GameObject("[HitStop]");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<HitStop>();
        }

        public static void Request(float seconds)
        {
            if (seconds <= 0f || paused) return;
            EnsureInstance();
            instance.Begin(seconds);
        }

        /// <summary>
        /// Freeze scaled by hit size (ImpactRules). `normalSeconds` = freeze for a normal hit.
        /// Use Request for fixed beats (blocks, perfect guards, wall bounces).
        /// </summary>
        public static void RequestForHit(float normalSeconds, float damage)
        {
            if (normalSeconds <= 0f) return;
            ImpactSettings settings = ImpactSettings.Current;
            float multiplier = settings.FeedbackMultiplier(damage);
            float seconds = normalSeconds * multiplier;
            GameLog.Write(LogCategory.Hits,
                $"freeze {normalSeconds:0.000}s × {multiplier:0.00} = {seconds:0.000}s (hit {damage:0.#} vs reference {settings.ReferenceDamage:0.#})");
            Request(seconds);
        }

        /// <summary>
        /// Extra freeze on top of whatever this frame asked for (kills: the hit's own freeze comes after the death).
        /// Several in one frame: the longest. Added at the start of the next frame.
        /// </summary>
        public static void RequestExtra(float seconds)
        {
            if (seconds <= 0f || paused) return;
            EnsureInstance();
            pendingExtra = Mathf.Max(pendingExtra, seconds);
        }

        /// <summary>Pause / unpause. Cancels any freeze-frame.</summary>
        public static void SetPaused(bool value)
        {
            paused = value;
            if (instance != null) instance.CancelFreeze();
            Time.timeScale = paused ? 0f : instance != null ? instance.NormalScale : 1f;
        }

        /// <summary>Run at `scale` for `realSeconds`. Replaces any previous request.</summary>
        public static void RequestSlowMotion(float scale, float realSeconds)
        {
            if (realSeconds <= 0f) return;
            EnsureInstance();
            instance.slowScale = Mathf.Clamp(scale, 0.01f, 1f);
            instance.slowUntilRealtime = Time.unscaledTime + realSeconds;
            if (!paused && instance.running == null) Time.timeScale = instance.NormalScale;
        }

        /// <summary>Hold at `scale` until ReleaseSlowMotion(owner). Call again to change scale. Owner-keyed.</summary>
        public static void HoldSlowMotion(object owner, float scale)
        {
            if (owner == null) return;
            EnsureInstance();
            instance.slowHolds[owner] = Mathf.Clamp(scale, 0.01f, 1f);
            if (!paused && instance.running == null) Time.timeScale = instance.NormalScale;
        }

        /// <summary>Release a HoldSlowMotion. Safe if none.</summary>
        public static void ReleaseSlowMotion(object owner)
        {
            // No instance creation: also runs during teardown.
            if (instance == null || owner == null || !instance.slowHolds.Remove(owner)) return;
            if (!paused && instance.running == null) Time.timeScale = instance.NormalScale;
        }

        /// <summary>End all slow motion (scene changes).</summary>
        public static void ClearSlowMotion()
        {
            if (instance == null) return;
            instance.slowUntilRealtime = -1f;
            instance.slowHolds.Clear();
            if (!paused && instance.running == null) Time.timeScale = instance.NormalScale;
        }

        private void Begin(float seconds)
        {
            endRealtime = Mathf.Max(endRealtime, Time.unscaledTime + seconds);
            if (running == null) running = StartCoroutine(Run());
        }

        // Real-time wait: game time is frozen during hitstop.
        private IEnumerator Run()
        {
            Time.timeScale = 0f;
            while (Time.unscaledTime < endRealtime && !paused) yield return null;
            running = null;
            if (!paused) Time.timeScale = NormalScale;
        }

        private void Update()
        {
            ApplyExtra();
            if (speedHotkeys && DebugTools.Allowed && Keyboard.current != null) // a testing tool: never in public builds
            {
                if (Keyboard.current.leftBracketKey.wasPressedThisFrame) gameSpeed -= hotkeyStep;
                if (Keyboard.current.rightBracketKey.wasPressedThisFrame) gameSpeed += hotkeyStep;
                if (Keyboard.current.backslashKey.wasPressedThisFrame) gameSpeed = 1f;
                gameSpeed = Mathf.Clamp(Mathf.Round(gameSpeed * 100f) / 100f, 0.1f, 2f);
            }
            // Apply Inspector / hotkey edits. Not while frozen or paused.
            if (!paused && running == null) Time.timeScale = NormalScale;
        }

        private void OnEnable() => ImmediateGui.Add(this);

        public void DrawGui()
        {
            if (Mathf.Approximately(gameSpeed, 1f)) return;
            GUI.Label(new Rect(10f, 10f, 300f, 24f), $"GAME SPEED x{gameSpeed:0.00}   ([ ] to change, \\ to reset)");
        }

        private void ApplyExtra()
        {
            if (pendingExtra <= 0f) return;
            float extra = pendingExtra;
            pendingExtra = 0f;
            if (paused) return;
            endRealtime = Mathf.Max(endRealtime, Time.unscaledTime) + extra; // after the running freeze, not inside it
            if (running == null) running = StartCoroutine(Run());
        }

        private void CancelFreeze()
        {
            if (running != null) StopCoroutine(running);
            running = null;
            endRealtime = 0f;
        }

        private void OnDisable()
        {
            ImmediateGui.Remove(this);
            CancelFreeze();
            if (!paused) Time.timeScale = 1f;
        }
    }
}
