using System;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>
    /// End of a fight: the flow, not the drawing. On the Main Camera (GameSystems).
    /// Defeat: health stays 0 -> slow-mo + darken -> freeze, Retry / Main menu. Retry reloads the room.
    /// Victory: ArenaDirector won -> slow-mo -> Fight again / Keep going / Main menu.
    /// Timing: GameOverConfig. While showing, pause and arena restart stand down.
    /// The canvas GameOverView draws the fade and the prompt from what this announces.
    /// </summary>
    public class GameOverScreen : MonoBehaviour
    {
        /// <summary>This scene's, or null.</summary>
        public static GameOverScreen Current { get; private set; }

        /// <summary>Phase changed (prompt appeared, closed...).</summary>
        public static event Action Changed;

        [SerializeField] private GameOverConfig config;
        [SerializeField] private SceneCatalog catalog;

        private enum Phase { None, Dying, DefeatPrompt, Winning, VictoryPrompt }

        private Phase phase = Phase.None;
        private float phaseStartRealtime;
        private bool pausedByUs;

        /// <summary>From death (or victory) until the prompt is dealt with.</summary>
        public static bool IsShowing { get; private set; }

        public bool ShowsPrompt => phase == Phase.DefeatPrompt || phase == Phase.VictoryPrompt;
        public bool IsVictory => phase == Phase.VictoryPrompt || phase == Phase.Winning;
        public string PromptTitle => IsVictory ? victoryTitle : "You were defeated";

        /// <summary>Darkening over the screen while dying / defeated (colour with its alpha).</summary>
        public Color Fade
        {
            get
            {
                if (phase != Phase.Dying && phase != Phase.DefeatPrompt) return Color.clear;
                float t = Mathf.Clamp01((Time.unscaledTime - phaseStartRealtime) / config.DefeatFadeDuration);
                Color tint = config.DefeatFadeColor;
                tint.a *= t;
                return tint;
            }
        }

        private void OnValidate()
        {
            ConfigAutoAssign.Fill(ref config, this);
            ConfigAutoAssign.Fill(ref catalog, this);
        }

        private void Awake()
        {
            ConfigAutoAssign.Fill(ref config, this);
            ConfigAutoAssign.Fill(ref catalog, this);
            if (config == null)
            {
                // Missing config: run on defaults and say how to fix it.
                Debug.LogWarning($"{name}: {nameof(GameOverScreen)} has no {nameof(GameOverConfig)}; using defaults. " +
                                 "Assign one (ScriptableObjects/Combat/GameOverConfig).", this);
                config = ScriptableObject.CreateInstance<GameOverConfig>();
            }
        }

        private void OnEnable()
        {
            Current = this;
            Health.AnyDied += OnAnyDied;
            ArenaDirector.AnyVictory += OnVictory;
        }

        private void OnDisable()
        {
            if (Current == this) Current = null;
            Health.AnyDied -= OnAnyDied;
            ArenaDirector.AnyVictory -= OnVictory;
            IsShowing = false;
            if (pausedByUs) HitStop.SetPaused(false); // never leave the game frozen because this went away
            pausedByUs = false;
        }

        private void OnAnyDied(Health health)
        {
            // Players only, and only if they stayed dead (gyms refill). Co-op: all players down.
            if (phase == Phase.Dying || phase == Phase.DefeatPrompt) return;
            if (!health.IsDead || !CombatTarget.IsPlayer(health.gameObject) || CombatTarget.AnyStanding) return;

            // Death beats an in-progress victory.
            if (pausedByUs) { HitStop.SetPaused(false); pausedByUs = false; }
            Begin(Phase.Dying);
            HitStop.RequestSlowMotion(config.DeathSlowMotionScale, config.DeathSlowMotionDuration);
        }

        private string victoryTitle = "Victory!";

        private void OnVictory(ArenaDirector arena)
        {
            if (phase != Phase.None) return; // already dead (or already celebrating)
            victoryTitle = arena != null && !string.IsNullOrEmpty(arena.VictoryTitle) ? arena.VictoryTitle : "Victory!";
            Begin(Phase.Winning);
            HitStop.RequestSlowMotion(config.VictorySlowMotionScale, config.VictorySlowMotionDuration);
        }

        private void Begin(Phase next)
        {
            phase = next;
            phaseStartRealtime = Time.unscaledTime;
            IsShowing = true;
            SafeEvent.Raise(Changed, this);
        }

        private void Update()
        {
            float elapsed = Time.unscaledTime - phaseStartRealtime;
            if (phase == Phase.Dying && elapsed >= config.DefeatPromptDelay)
            {
                phase = Phase.DefeatPrompt;
                Freeze();
                SafeEvent.Raise(Changed, this);
            }
            else if (phase == Phase.Winning && elapsed >= config.VictoryPromptDelay)
            {
                phase = Phase.VictoryPrompt;
                if (config.PauseBehindVictoryPrompt) Freeze();
                SafeEvent.Raise(Changed, this);
            }
        }

        private void Freeze()
        {
            HitStop.SetPaused(true);
            pausedByUs = true;
        }

        /// <summary>Victory's "Keep going": back to the room.</summary>
        public void KeepGoing()
        {
            phase = Phase.None;
            IsShowing = false;
            if (pausedByUs) HitStop.SetPaused(false);
            pausedByUs = false;
            SafeEvent.Raise(Changed, this);
        }

        public void Retry()
        {
            KeepGoing();
            GameFlow.ReloadCurrentScene(fullHealth: config.RetryWithFullHealth);
        }

        public void ToMenu()
        {
            KeepGoing();
            GameFlow.LoadScene(catalog != null ? catalog.MenuSceneName : "MainMenu");
        }
    }
}
