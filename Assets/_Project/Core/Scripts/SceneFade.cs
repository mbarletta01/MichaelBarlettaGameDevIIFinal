using System;
using System.Collections;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GarlicGame.Systems
{
    /// <summary>Scene fade: cover, load, lift. Settings: Resources/SceneFadeSettings. Real time. Self-creating.</summary>
    public class SceneFade : MonoBehaviour, IDebugInfo, IGuiDrawer
    {
        private static SceneFade instance;

        private enum Phase { Clear, FadingOut, Holding, FadingIn }

        private float coverage;    // 0 = clear, 1 = fully covered
        private Phase phase = Phase.Clear;
        private Coroutine running;

        /// <summary>Fade-out started, next scene not loaded yet.</summary>
        public static bool IsFadingOut => instance != null && instance.phase == Phase.FadingOut;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (instance != null) return;
            var go = new GameObject("SceneFade");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<SceneFade>();
        }

        /// <summary>Fade out, then `whenCovered` (loads the scene). Fade-in follows.</summary>
        public static void CoverThen(Action whenCovered)
        {
            if (instance == null) Create();
            instance.StartFade(instance.FadeOut(whenCovered));
        }

        private void OnEnable()
        {
            ImmediateGui.Add(this, ImmediateGui.OrderFade);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            ImmediateGui.Remove(this);
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        // Every load fades in (the first scene stays as is).
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single && coverage > 0f) StartFade(FadeIn());
        }

        private void StartFade(IEnumerator fade)
        {
            if (running != null) StopCoroutine(running);
            running = StartCoroutine(fade);
        }

        private IEnumerator FadeOut(Action whenCovered)
        {
            SceneFadeSettings settings = SceneFadeSettings.Current;
            phase = Phase.FadingOut;
            if (settings.FreezeWhileFadingOut) HitStop.SetPaused(true); // GameFlow un-freezes before the load
            yield return Animate(1f, settings.FadeOutSeconds, settings);
            GameLog.Write(LogCategory.World, $"Scene fade: covered after {settings.FadeOutSeconds:0.00}s, loading the next scene.");
            whenCovered();

            // Fallback: lift the fade if the scene never arrives (missing from Build Settings).
            for (int frame = 0; frame < 3; frame++) yield return null;
            if (phase == Phase.FadingOut)
            {
                Debug.LogWarning("SceneFade: the scene didn't load, so the fade is lifting again.");
                StartFade(FadeIn());
            }
        }

        private IEnumerator FadeIn()
        {
            SceneFadeSettings settings = SceneFadeSettings.Current;
            phase = Phase.Holding;
            coverage = 1f;
            float held = 0f;
            while (held < settings.HoldSeconds)
            {
                yield return null;
                held += Step(settings);
            }
            phase = Phase.FadingIn;
            yield return Animate(0f, settings.FadeInSeconds, settings);
            phase = Phase.Clear;
            running = null;
        }

        /// <summary>Move coverage to `target` over `seconds` (real).</summary>
        private IEnumerator Animate(float target, float seconds, SceneFadeSettings settings)
        {
            float start = coverage;
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                coverage = Mathf.Lerp(start, target, elapsed / seconds);
                yield return null;
                elapsed += Step(settings);
            }
            coverage = target;
        }

        // Capped real time: the load frame would skip the fade.
        private static float Step(SceneFadeSettings settings) => Mathf.Min(Time.unscaledDeltaTime, settings.MaxStepPerFrame);

        public void DrawGui()
        {
            if (coverage <= 0f || Event.current.type != EventType.Repaint) return;
            GUI.depth = -10000; // on top of every other menu and HUD
            Matrix4x4 oldMatrix = GUI.matrix;
            Color oldColor = GUI.color;
            GUI.matrix = Matrix4x4.identity;
            Color tint = SceneFadeSettings.Current.Color;
            GUI.color = new Color(tint.r, tint.g, tint.b, tint.a * coverage);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = oldColor;
            GUI.matrix = oldMatrix;
        }

        // ---------- F1 overlay ----------

        public string DebugTitle => "Scene fade";

        public void AppendDebugInfo(System.Text.StringBuilder into) =>
            into.Append(phase).Append("   covered ").Append((coverage * 100f).ToString("0")).AppendLine("%");
    }
}
