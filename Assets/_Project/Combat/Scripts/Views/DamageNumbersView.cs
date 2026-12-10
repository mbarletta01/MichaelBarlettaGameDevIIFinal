using System.Collections.Generic;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>
    /// Fountain damage numbers: final amount pops out, arcs, fades. Bigger hits = bigger numbers.
    ///   white = dealt   red = taken   pale blue = chip   green = DoT
    /// View only; on Main Camera (GameSystems). Game time. Numbers: DamageNumbersConfig.
    /// </summary>
    public class DamageNumbersView : MonoBehaviour, IGuiDrawer
    {
        [SerializeField] private DamageNumbersConfig config;

        private struct Number
        {
            public Vector2 Position;   // world, tiles
            public Vector2 Velocity;   // tiles/sec
            public float Age;          // game seconds
            public string Text;
            public Color Color;
            public float Size;         // hit-size multiplier
            public Health Owner;
            public int Frame;          // the frame it appeared on (to recolour a blocked hit)
        }

        private readonly List<Number> numbers = new List<Number>();
        private GUIStyle style;

        private void OnValidate() => ConfigAutoAssign.Fill(ref config, this);

        private void Awake()
        {
            ConfigAutoAssign.Fill(ref config, this);
        }

        private void OnEnable()
        {
            ImmediateGui.Add(this);
            Health.AnyDamaged += OnDamaged;
            Hurtbox.AnyBlocked += OnBlocked;
        }

        private void OnDisable()
        {
            ImmediateGui.Remove(this);
            Health.AnyDamaged -= OnDamaged;
            Hurtbox.AnyBlocked -= OnBlocked;
            numbers.Clear();
        }

        private void OnDamaged(Health health, float amount, HitInfo hit)
        {
            if (config == null || health == null || amount < 0.5f) return; // whole numbers only; 0 isn't news

            var hurtbox = health.GetComponentInChildren<Hurtbox>();
            bool player = hurtbox != null && hurtbox.Team == Team.Player;
            Color color = hit.IsDamageOverTime ? config.DamageOverTimeColor
                : player ? config.PlayerDamageColor
                : config.EnemyDamageColor;

            // Up + random sideways + along the blow: hits spray out.
            float side = Random.Range(-config.SidewaysSpread, config.SidewaysSpread) + hit.KnockbackDirection.x * config.FollowHit;
            float size = config.SizeByHitSize ? ImpactSettings.Current.FeedbackMultiplier(hit.Damage) : 1f;

            if (numbers.Count >= config.MaxNumbers) numbers.RemoveAt(0);
            numbers.Add(new Number
            {
                Position = BodyScale.PointAboveFeet(health.transform, config.SpawnHeight),
                Velocity = new Vector2(side, config.LaunchSpeed),
                Text = Mathf.RoundToInt(amount).ToString(),
                Color = color,
                Size = hit.IsDamageOverTime ? Mathf.Min(size, 1f) : size,
                Owner = health,
                Frame = Time.frameCount,
            });
        }

        // Chip damage comes before the block report: recolour the last number.
        private void OnBlocked(Hurtbox hurtbox, HitInfo hit, bool perfect)
        {
            if (config == null || hurtbox == null || numbers.Count == 0) return;
            int last = numbers.Count - 1;
            Number n = numbers[last];
            if (n.Frame != Time.frameCount || n.Owner != hurtbox.Health) return;
            n.Color = config.BlockedColor;
            numbers[last] = n;
        }

        private void Update()
        {
            if (config == null) return;
            float dt = Time.deltaTime;
            for (int i = numbers.Count - 1; i >= 0; i--)
            {
                Number n = numbers[i];
                n.Age += dt;
                if (n.Age >= config.Lifetime) { numbers.RemoveAt(i); continue; }
                n.Velocity.y -= config.Gravity * dt;
                n.Position += n.Velocity * dt;
                numbers[i] = n;
            }
        }

        public void DrawGui()
        {
            if (config == null || numbers.Count == 0) return;
            Camera cam = Camera.main;
            if (cam == null) return;
            if (style == null) style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };

            float screenScale = Screen.height / 360f; // the game's reference height: same look at any window size
            foreach (Number n in numbers)
            {
                Vector3 screen = cam.WorldToScreenPoint(n.Position);
                if (screen.z < 0f) continue;

                float pop = Mathf.Lerp(config.PopScale, 1f, Mathf.Clamp01(n.Age / config.PopTime));
                style.fontSize = Mathf.Max(6, Mathf.RoundToInt(config.FontSize * screenScale * n.Size * pop));

                float life = n.Age / config.Lifetime;
                float alpha = life <= config.FadeFrom ? 1f : 1f - Mathf.InverseLerp(config.FadeFrom, 1f, life);

                var rect = new Rect(Mathf.Round(screen.x - 60f), Mathf.Round(Screen.height - screen.y - 20f), 120f, 40f);
                float shadow = Mathf.Max(1f, Mathf.Round(screenScale));
                Draw(new Rect(rect.x + shadow, rect.y + shadow, rect.width, rect.height), n.Text, config.ShadowColor, alpha);
                Draw(rect, n.Text, n.Color, alpha);
            }
        }

        private void Draw(Rect rect, string text, Color color, float alpha)
        {
            style.normal.textColor = new Color(color.r, color.g, color.b, color.a * alpha);
            GUI.Label(rect, text, style);
        }
    }
}
