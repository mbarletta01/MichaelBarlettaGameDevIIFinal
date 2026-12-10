using GarlicGame.Combat;
using UnityEngine;

namespace GarlicGame.Enemies
{
    /// <summary>
    /// Boss tells: body tint per attack being cast, the immune ring (flashes when a hit clangs), F2 debug numbers.
    /// The health bar is the HUD's (BossBarView, via BossBars). View only.
    /// </summary>
    [RequireComponent(typeof(StationaryBoss))]
    public class BossView : MonoBehaviour, IGuiDrawer
    {
        [Tooltip("Body sprite to tint. Empty = first SpriteRenderer below.")]
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private Material lineMaterial;

        [Header("Cast tells")]
        [SerializeField] private Color baseColor = new Color(0.55f, 0.35f, 0.7f);
        [SerializeField] private Color addWaveCastColor = new Color(0.4f, 0.9f, 0.4f);
        [SerializeField] private Color meteorCastColor = new Color(1f, 0.55f, 0.1f);
        [SerializeField] private Color crusherCastColor = new Color(0.9f, 0.2f, 0.9f);

        [Header("Immune ring")]
        [SerializeField] private Color immuneRingColor = new Color(0.5f, 0.8f, 1f, 0.9f);
        [SerializeField] private Color immuneFlashColor = Color.white;
        [Tooltip("Flash when a hit clangs (real s).")]
        [SerializeField, Min(0f)] private float immuneFlashDuration = 0.12f;
        [Tooltip("Ring radius around the base (tiles).")]
        [SerializeField, Min(0.1f)] private float immuneRingRadius = 2.6f;
        [Tooltip("Ring height above the feet (tiles).")]
        [SerializeField] private float immuneRingHeight = 0.8f;

        private StationaryBoss boss;
        private HitFlash hitFlash;
        private LineRenderer immuneRing;
        private float flashUntil = -1f;

        private void Awake()
        {
            boss = GetComponent<StationaryBoss>();
            hitFlash = GetComponent<HitFlash>();
            if (bodyRenderer == null) bodyRenderer = GetComponentInChildren<SpriteRenderer>();
            immuneRing = DebugShapes.CreateLine(transform, "ImmuneRing", lineMaterial, 30, 0.12f);
            immuneRing.enabled = false;
        }

        private void OnEnable()
        {
            ImmediateGui.Add(this);
            boss.ImmuneHit += OnImmuneHit;
        }
        private void OnDisable()
        {
            ImmediateGui.Remove(this);
            boss.ImmuneHit -= OnImmuneHit;
        }
        private void OnImmuneHit() => flashUntil = Time.unscaledTime + immuneFlashDuration;

        private void LateUpdate()
        {
            if (boss.IsDead) { immuneRing.enabled = false; return; }

            if (bodyRenderer != null && (hitFlash == null || !hitFlash.IsFlashing))
            {
                Color tint = boss.Casting switch
                {
                    StationaryBoss.CastKind.AddWave => addWaveCastColor,
                    StationaryBoss.CastKind.Meteors => meteorCastColor,
                    StationaryBoss.CastKind.Crusher => crusherCastColor,
                    _ => baseColor,
                };
                bodyRenderer.color = new Color(tint.r, tint.g, tint.b, bodyRenderer.color.a); // alpha: OcclusionFade's
            }

            immuneRing.enabled = boss.IsImmune;
            if (immuneRing.enabled)
            {
                Color ring = Time.unscaledTime < flashUntil ? immuneFlashColor : immuneRingColor;
                DebugShapes.DrawCircle(immuneRing, boss.transform.position + Vector3.up * immuneRingHeight, immuneRingRadius, ring, 40);
            }
        }

        // F2 only: numbers and AI state, under the HUD's boss bar.
        public void DrawGui()
        {
            Health health = boss.HealthComponent;
            if (!DebugGUI.ShowDebugText || boss.IsDead || health == null) return;
            Rect screen = DebugGUI.ScreenArea; // inside the picture, not the black bars
            float width = screen.width * 0.5f;
            var line = new Rect(screen.x + (screen.width - width) * 0.5f, screen.y + screen.height * 0.12f, width, 20f);
            GUI.Label(line, $"boss {health.Current:0}/{health.Max:0}   {boss.StateName}{(boss.IsImmune ? "   immune" : "")}",
                DebugGUI.CenteredLabel);
        }
    }
}
