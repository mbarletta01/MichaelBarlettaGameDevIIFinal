using System.Collections.Generic;
using System.Text;
using GarlicGame.Combat;
using Unity.Profiling;
using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>
    /// Debug tool: records frame cost for a few seconds (Play mode or a dev build) and prints a report.
    /// Main-thread ms, GC bytes per frame, and named markers (Unity's and ours, "Garlic.*"). Start with
    /// GarlicGame > Measure Frame Cost, or FrameCostProbe.Run(seconds). Keeps the lead player alive while it runs.
    /// </summary>
    public class FrameCostProbe : MonoBehaviour
    {
        // (marker, is it time in ns? else a count / bytes)
        private static readonly (string name, bool time)[] Markers =
        {
            ("CPU Main Thread Frame Time", true),
            ("GC Allocated In Frame", false),
            ("GC Allocation In Frame Count", false),
            ("BehaviourUpdate", true),
            ("LateBehaviourUpdate", true),
            ("FixedBehaviourUpdate", true),
            ("OnGUI", true),
            ("Physics2D.OverlapBox", true),
            ("Instantiate", true),
            ("Destroy", true),
            ("Garlic.RoomNavigation.Sweep", true),
            ("Garlic.SparkBurst.Spawn", true),
            ("Garlic.EnemyBase.OnGUI", true),
            ("Garlic.Energy.OnGUI", true),
            ("Garlic.GameLog.Write", true),
        };

        private ProfilerRecorder[] recorders;
        private double[] sums;
        private double[] maxes;
        private int frames;
        private float endAt;
        private float warmupUntil;
        private string label;

        /// <summary>Last finished report (also in the Console as "[FrameCost]").</summary>
        public static string LastReport { get; private set; } = "";
        public static bool Running { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            LastReport = "";
            Running = false;
        }

        /// <summary>Wait `warmup` s, then record `seconds` s.</summary>
        public static void Run(float seconds, float warmup = 2f, string label = "")
        {
            if (!Application.isPlaying || Running) return;
            var go = new GameObject("[FrameCostProbe]");
            DontDestroyOnLoad(go);
            var probe = go.AddComponent<FrameCostProbe>();
            probe.label = label;
            probe.warmupUntil = Time.unscaledTime + warmup;
            probe.endAt = probe.warmupUntil + seconds;
            Running = true;
        }

        private void Start()
        {
            recorders = new ProfilerRecorder[Markers.Length];
            sums = new double[Markers.Length];
            maxes = new double[Markers.Length];
            for (int i = 0; i < Markers.Length; i++) recorders[i] = ProfilerRecorder.StartNew(MarkerCategory(Markers[i].name), Markers[i].name);
        }

        private static ProfilerCategory MarkerCategory(string name) => name switch
        {
            "CPU Main Thread Frame Time" => ProfilerCategory.Render,
            "GC Allocated In Frame" or "GC Allocation In Frame Count" => ProfilerCategory.Memory,
            "BehaviourUpdate" or "LateBehaviourUpdate" or "FixedBehaviourUpdate" => new ProfilerCategory("PlayerLoop"),
            "Physics2D.OverlapBox" => new ProfilerCategory("Physics2D"),
            "Instantiate" => ProfilerCategory.Loading,
            "Destroy" => new ProfilerCategory("Other"),
            _ => ProfilerCategory.Scripts, // OnGUI and our Garlic.* markers
        };

        private void LateUpdate()
        {
            // Measuring a fight, not a death screen.
            if (CombatTarget.Lead != null && CombatTarget.Lead.TryGetComponent(out Health health) && !health.IsDead)
                health.RestoreFull();

            if (Time.unscaledTime < warmupUntil) return;
            frames++;
            for (int i = 0; i < recorders.Length; i++)
            {
                double value = recorders[i].Valid ? recorders[i].LastValue : 0;
                sums[i] += value;
                if (value > maxes[i]) maxes[i] = value;
            }
            if (Time.unscaledTime >= endAt) Finish();
        }

        private void Finish()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"[FrameCost] {label} {frames} frames, scene {gameObject.scene.name}, enemies {Enemies.EnemyBase.Active.Count}");
            for (int i = 0; i < Markers.Length; i++)
            {
                if (!recorders[i].Valid) { sb.AppendLine($"  {Markers[i].name}: not available"); continue; }
                double avg = frames > 0 ? sums[i] / frames : 0;
                sb.AppendLine(Markers[i].time
                    ? $"  {Markers[i].name}: avg {avg / 1e6:0.000} ms, max {maxes[i] / 1e6:0.000} ms"
                    : $"  {Markers[i].name}: avg {avg:0.#}, max {maxes[i]:0}");
            }
            LastReport = sb.ToString();
            Debug.Log(LastReport);
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            Running = false;
            if (recorders == null) return;
            foreach (ProfilerRecorder r in recorders) r.Dispose();
        }
    }
}
