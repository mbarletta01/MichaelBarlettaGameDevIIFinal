using System;
using System.Collections.Generic;
using System.Text;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>
    /// An area of wind: calm, warning, then a gust (GustConfig). Trigger collider(s) on this object = the area.
    /// Characters with a WindReceiver get pushed while inside. Drawn by GustZoneView.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class GustZone : MonoBehaviour, IDebugInfo
    {
        private static readonly List<GustZone> All = new List<GustZone>();

        [SerializeField] private GustConfig config;
        [Tooltip("Where the wind blows (world). Normalized at runtime.")]
        [SerializeField] private Vector2 direction = Vector2.down;
        [Tooltip("Shifts this zone's cycle (s), so neighbouring zones don't gust together.")]
        [SerializeField] private float cycleOffset;

        private Collider2D[] areas;
        private float phaseTimeLeft;

        public GustConfig Config => config;
        public GustPhase Phase { get; private set; }
        /// <summary>0..1 push strength right now.</summary>
        public float Strength { get; private set; }
        public Vector2 Direction => direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.down;
        /// <summary>Push right now at weight 1 (tiles/s).</summary>
        public Vector2 Push => config != null ? Direction * (config.PushSpeed * Strength) : Vector2.zero;
        /// <summary>World rectangle of the wind, for views.</summary>
        public Bounds Area
        {
            get
            {
                Bounds b = areas[0].bounds;
                foreach (Collider2D a in areas) b.Encapsulate(a.bounds);
                return b;
            }
        }

        /// <summary>Phase changed (Calm / Warning / Blowing). For views and sounds.</summary>
        public event Action<GustPhase> PhaseChanged;

        private void Awake()
        {
            areas = GetComponents<Collider2D>();
            foreach (Collider2D area in areas) area.isTrigger = true; // air, not a wall
            if (config == null) Debug.LogError($"{name}: GustZone has no GustConfig.", this);
            Evaluate();
        }

        private void OnEnable() { All.Add(this); WorldDebugList.Join(this); }
        private void OnDisable() { All.Remove(this); WorldDebugList.Leave(this); Strength = 0f; }

        // Default order: before WindReceivers (order 90) read Push.
        private void FixedUpdate() => Evaluate();

        private void Evaluate()
        {
            if (config == null) return;
            GustPhase phase = WindRules.Evaluate(config.Timing, Time.time + cycleOffset, out float strength, out phaseTimeLeft);
            Strength = strength;
            if (phase == Phase) return;
            Phase = phase;
            if (phase == GustPhase.Blowing)
                GameLog.Write(LogCategory.World, $"{name} gust: {config.PushSpeed:0.#} tiles/s toward {Direction:F1}" +
                    (config.Timing.AlwaysOn ? " (always on)" : $" for {config.Timing.Blow:0.##}s"), this);
            SafeEvent.Raise(PhaseChanged, phase, this);
        }

        public bool Contains(Vector2 point)
        {
            foreach (Collider2D area in areas)
                if (area != null && area.enabled && area.OverlapPoint(point)) return true;
            return false;
        }

        /// <summary>Sum of every zone's push at this point. Weight = the character's knockback weight. Zero = still air.</summary>
        public static Vector2 PushAt(Vector2 point, bool isPlayer, float weight)
        {
            Vector2 sum = Vector2.zero;
            foreach (GustZone zone in All)
            {
                if (zone == null || zone.config == null || zone.Strength <= 0f || !zone.Contains(point)) continue;
                if (isPlayer ? !zone.config.PushesPlayers : !zone.config.PushesEnemies) continue;
                sum += zone.Push * (zone.config.UseWeight ? weight : 1f);
            }
            return sum;
        }

        public string DebugTitle => name;

        public void AppendDebugInfo(StringBuilder into)
        {
            into.Append(Phase).Append(Phase == GustPhase.Blowing ? $" {Strength * 100f:0}%" : "");
            if (!float.IsInfinity(phaseTimeLeft)) into.Append($"   next in {phaseTimeLeft:0.0}s");
            into.AppendLine();
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.8f, 0.9f, 1f, 0.25f);
            foreach (Collider2D area in GetComponents<Collider2D>())
            {
                if (area == null) continue;
                Gizmos.DrawCube(area.bounds.center, area.bounds.size);
                Vector3 from = area.bounds.center;
                Vector3 to = from + (Vector3)Direction * 1.5f;
                Gizmos.color = Color.white;
                Gizmos.DrawLine(from, to);
                Gizmos.DrawLine(to, to - (Vector3)(Quaternion.Euler(0, 0, 30) * Direction) * 0.4f);
                Gizmos.DrawLine(to, to - (Vector3)(Quaternion.Euler(0, 0, -30) * Direction) * 0.4f);
            }
        }

        // Reset each Play (domain reload may be off).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => All.Clear();
    }
}
