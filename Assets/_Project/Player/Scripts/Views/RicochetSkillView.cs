using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Systems;
using UnityEngine;

namespace GarlicGame.Player
{
    /// <summary>
    /// Ricochet visuals. Watches PlayerRicochetSkill, never changes gameplay. Placeholder lines.
    ///   wind-up: still route: bold first ring + arrow, next few fainter with order numbers (.RouteNumbers);
    ///            puzzles: every target + straight numbered lines (faint = extra hits from holding). Red line = no target.
    ///            Optional, off by default: hit-number pops (.HitNumbers), rhythm rings (.Rhythm), path dots + ghost (.Path).
    ///   chain:   gold target ring + closing approach ring (lands on the beat), beat flash, press burst, combo trail, counter.
    ///   puzzle:  frozen segment (.Segment). Tuning: timing meter (.Meter), cue vs hit log (.CueTiming).
    /// Spinning ring + GOOD / EARLY text: SpinningTopView. Look: SpinningTopViewConfig. Timings: the skill's config.
    /// </summary>
    [RequireComponent(typeof(PlayerRicochetSkill))]
    public partial class RicochetSkillView : MonoBehaviour, IGuiDrawer
    {
        [SerializeField] private SpinningTopViewConfig look;

        private const int TargetRingOrder = 12, LineOrder = 13, BurstOrder = 14, TrailOrder = 12; // draw order

        private PlayerRicochetSkill skill;
        private LineRenderer routeLine, potentialLine, approachRing, targetRing, burstRing;
        private readonly List<LineRenderer> markers = new List<LineRenderer>();
        private readonly List<Hurtbox> route = new List<Hurtbox>(); // this frame's route, destroyed ones skipped
        private TrailRenderer trail;

        private Vector2 burstCenter;
        private Color burstColor;
        private float burstStart = -10f;     // real time
        private float comboPopUntil = -1f;   // real time
        private Vector2 beatPulseCenter;
        private float beatPulseRadius;
        private float beatPulseStart = -10f; // real time: plays during the hit freeze

        private void OnValidate() => ConfigAutoAssign.Fill(ref look, this);

        private void Awake()
        {
            ConfigAutoAssign.Fill(ref look, this);
            skill = GetComponent<PlayerRicochetSkill>();
            if (look == null)
            {
                Debug.LogError($"{name}: RicochetSkillView has no SpinningTopViewConfig.", this);
                enabled = false;
                return;
            }
            routeLine = CreateLine("RicochetRoute", look.RouteWidth, LineOrder);
            potentialLine = CreateLine("RicochetRoutePotential", look.PotentialWidth, LineOrder);
            approachRing = CreateLine("RicochetApproachRing", look.ApproachWidth, LineOrder);
            targetRing = CreateLine("RicochetTargetRing", look.TargetRingWidth, TargetRingOrder);
            burstRing = CreateLine("RicochetBurst", look.BurstWidth, BurstOrder);
            CreateTrail();
            CreateRhythmVisuals();
            CreatePathVisuals();
        }

        private void OnEnable()
        {
            ImmediateGui.Add(this);
            skill.Launched += OnLaunched;
            skill.Bounced += OnBounced;
            skill.Judged += OnJudged;
            skill.TimedPressCounted += OnPressCounted;
            skill.RhythmBeat += OnRhythmBeat;
        }

        private void OnDisable()
        {
            ImmediateGui.Remove(this);
            skill.Launched -= OnLaunched;
            skill.Bounced -= OnBounced;
            skill.Judged -= OnJudged;
            skill.TimedPressCounted -= OnPressCounted;
            skill.RhythmBeat -= OnRhythmBeat;
            HideAll();
        }

        // ---------- Events ----------

        private void OnLaunched()
        {
            trail.Clear();
            HeatTrail(0);
            ClearMeter();
        }

        /// <summary>Hit landed: beat flash (pressed or not), trail heats up.</summary>
        private void OnBounced(int hitsSoFar)
        {
            CueHitLanded(hitsSoFar); // .CueTiming.cs
            HeatTrail(hitsSoFar);
            Hurtbox at = skill.LastHit;
            if (!skill.IsTargetable(at)) return;
            beatPulseCenter = Center(at);
            beatPulseRadius = PlayerWindUpSkill.ExtentOf(at.Collider) + look.MarkerPadding;
            beatPulseStart = Time.unscaledTime;
        }

        /// <summary>Counted press: burst + counter pop. Gold = PERFECT, green = GOOD.</summary>
        private void OnPressCounted(PlayerWindUpSkill.ResultKind kind, Vector2 at)
        {
            burstCenter = at;
            burstColor = kind == PlayerWindUpSkill.ResultKind.Perfect ? look.PerfectColor : look.GoodColor;
            burstStart = Time.unscaledTime;
            comboPopUntil = Time.unscaledTime + look.BurstDuration;
        }

        // ---------- Every frame ----------

        // After the skill's Update: this frame's plan and aim.
        private void LateUpdate()
        {
            RicochetSkillConfig config = skill.Config;
            if (config == null) return;
            trail.emitting = skill.IsTripping;
            DrawRoutePreview(skill.IsWindingUp && skill.isActiveAndEnabled, config);
            DrawApproachRing(skill.IsTripping && config.RequireTimedPress);
            DrawRhythmPreview(config); // before the burst: may start a beat flash
            DrawPathPreview(config);   // after the rhythm clock ticked
            DrawSegment(config);       // after the previews hid theirs
            DrawBurstOrBeatPulse(config.RequireTimedPress);
            MeasureCues();             // .CueTiming.cs: Timing log only
        }

        private void DrawRoutePreview(bool show, RicochetSkillConfig config)
        {
            route.Clear();
            if (show)
                foreach (Hurtbox h in skill.PlannedRoute)
                    if (h != null && h.Collider != null) route.Add(h);

            routeShown = 0;
            if (!show)
            {
                routeLine.enabled = false;
                potentialLine.enabled = false;
                HideMarkersFrom(0);
                return;
            }

            Vector2 feet = skill.FeetCenter;
            if (route.Count == 0)
            {
                SetLine(routeLine, look.NoTargetColor, feet, feet + skill.AimDirection * config.FirstTargetRange); // no target
                potentialLine.enabled = false;
                HideMarkersFrom(0);
                return;
            }

            Color color = look.ChargeColor(skill.MinWindUpReached, skill.Charge);
            bool puzzle = skill.PreviewIsPuzzle;
            int now = Mathf.Min(route.Count, skill.SolidPreviewHits); // rest faint
            DrawRouteLines(feet, now, color, puzzle);

            // Fights: only the next few, still. Order is all you can read mid-aim; later hops get re-picked anyway.
            routeShown = puzzle ? route.Count : Mathf.Min(route.Count, look.FightPreviewTargets);
            routeSolid = now;
            Color later = new Color(color.r, color.g, color.b, color.a * look.LaterMarkerOpacity);
            for (int i = 0; i < routeShown; i++)
            {
                LineRenderer marker = GetMarker(i);
                marker.enabled = true;
                marker.widthMultiplier = i == 0 ? look.FirstMarkerWidth : look.MarkerWidth;
                Color ring = i >= now ? look.PotentialColor : i == 0 ? color : later;
                DebugShapes.DrawCircle(marker, Center(route[i]), RingRadius(route[i]), ring, 24);
            }
            HideMarkersFrom(routeShown);
        }

        private void DrawRouteLines(Vector2 feet, int now, Color color, bool puzzle)
        {
            if (!look.ShowRouteLines && !(puzzle && look.PuzzleRouteLines))
            {
                routeLine.enabled = false;
                potentialLine.enabled = false;
                return;
            }
            routeLine.enabled = true;
            routeLine.positionCount = now + 1;
            routeLine.startColor = color;
            routeLine.endColor = color;
            routeLine.SetPosition(0, feet);
            for (int i = 0; i < now; i++) routeLine.SetPosition(i + 1, Center(route[i]));

            int extra = route.Count - now;
            potentialLine.enabled = extra > 0 && now > 0;
            if (potentialLine.enabled)
            {
                potentialLine.positionCount = extra + 1;
                potentialLine.startColor = look.PotentialColor;
                potentialLine.endColor = look.PotentialColor;
                potentialLine.SetPosition(0, Center(route[now - 1]));
                for (int i = 0; i < extra; i++) potentialLine.SetPosition(i + 1, Center(route[now + i]));
            }
        }

        /// <summary>
        /// Metronome. Approach ring closes on the target, landing on the beat.
        /// Green = press counts · gold = PERFECT · grey = locked out · red = bounce lost.
        /// After a hit with no press: ring on the hit target, gold then green while a late press still counts.
        /// </summary>
        private void DrawApproachRing(bool show)
        {
            if (show && skill.AwaitingLatePress)
            {
                targetRing.enabled = false;
                Hurtbox last = skill.LastHit;
                if (skill.IsTargetable(last))
                {
                    bool perfect = Time.time - skill.LastImpactTime <= skill.PerfectWindowNow;
                    approachRing.enabled = true;
                    DebugShapes.DrawCircle(approachRing, Center(last), RingRadius(last),
                        perfect ? look.PerfectColor : look.PressNowColor);
                    return;
                }
                show = false;
            }
            Hurtbox target = skill.NextTarget;
            if (!show || !skill.IsTargetable(target))
            {
                approachRing.enabled = false;
                targetRing.enabled = false;
                return;
            }

            float now = Time.time;
            float untilBeat = skill.NextHitTime - now;
            float beat = Mathf.Max(skill.NextHitTime - skill.BeatStartTime, 0.0001f);
            float left = Mathf.Clamp01(untilBeat / beat);
            float landing = RingRadius(target);
            Color color = skill.PressRuined ? look.NoTargetColor
                : now < skill.PressesLockedUntil ? look.LockedColor
                : skill.PressCounted ? look.PressNowColor
                : Mathf.Abs(untilBeat) <= skill.PerfectWindowNow ? look.PerfectColor
                : untilBeat <= skill.WindowBeforeNow ? look.PressNowColor
                : look.ApproachColor;
            approachRing.enabled = true;
            DebugShapes.DrawCircle(approachRing, Center(target), landing + look.RingStartSize * left, color);

            Color gold = look.PerfectColor; // landing line
            targetRing.enabled = true;
            DebugShapes.DrawCircle(targetRing, Center(target), landing,
                new Color(gold.r, gold.g, gold.b, gold.a * look.TargetRingOpacity));
        }

        /// <summary>Press burst, else beat flash. One ring, burst wins.</summary>
        private void DrawBurstOrBeatPulse(bool showBeatPulse)
        {
            float burst = (Time.unscaledTime - burstStart) / look.BurstDuration;
            float pulse = (Time.unscaledTime - beatPulseStart) / look.BeatPulseTime;
            if (burst >= 0f && burst <= 1f)
            {
                burstRing.enabled = true;
                DebugShapes.DrawCircle(burstRing, burstCenter, 0.2f + look.BurstSize * burst,
                    new Color(burstColor.r, burstColor.g, burstColor.b, burstColor.a * (1f - burst)));
            }
            else if (showBeatPulse && pulse >= 0f && pulse <= 1f)
            {
                Color gold = look.PerfectColor;
                burstRing.enabled = true;
                DebugShapes.DrawCircle(burstRing, beatPulseCenter, beatPulseRadius + look.BeatPulseGrow * pulse,
                    new Color(gold.r, gold.g, gold.b, 1f - pulse));
            }
            else
            {
                burstRing.enabled = false;
            }
        }

        // ---------- Labels (OnGUI) ----------

        public void DrawGui()
        {
            if (look == null || skill.Config == null) return;

            // Combo counter; pops on a counted press.
            if (skill.IsTripping)
            {
                bool pop = Time.unscaledTime < comboPopUntil;
                string count = skill.IsFighting ? $"{skill.ComboCount}" : $"{skill.ComboCount}/{skill.HitsTotal}";
                DebugGUI.WorldLabel(skill.OverHead + Vector3.up * 0.6f, count,
                    pop ? burstColor : Color.white, pop ? look.ResultFontSize + look.ComboPopExtraSize : 0);
            }

            DrawRouteNumbers(); // .RouteNumbers.cs
            DrawHitNumbers();   // .HitNumbers.cs
            DrawTimingMeter(skill.Config);
        }

        // ---------- Helpers ----------

        private static Vector2 Center(Hurtbox h) =>
            h.Collider != null ? PlayerWindUpSkill.CenterOf(h.Collider) : (Vector2)h.transform.position;

        /// <summary>Just outside the target's outline.</summary>
        private float RingRadius(Hurtbox h) => PlayerWindUpSkill.ExtentOf(h.Collider) + look.MarkerPadding;

        private LineRenderer CreateLine(string lineName, float width, int order)
        {
            LineRenderer line = DebugShapes.CreateLine(transform, lineName, look.LineMaterial, order, width);
            line.loop = false;
            line.enabled = false;
            return line;
        }

        private LineRenderer GetMarker(int index)
        {
            while (markers.Count <= index) markers.Add(CreateLine("RicochetMarker", look.MarkerWidth, LineOrder));
            return markers[index];
        }

        private void HideMarkersFrom(int first)
        {
            for (int i = first; i < markers.Count; i++) markers[i].enabled = false;
        }

        private void HideAll()
        {
            foreach (LineRenderer line in new[] { routeLine, potentialLine, approachRing, targetRing, burstRing })
                if (line != null) line.enabled = false;
            HideMarkersFrom(0);
            HideRhythmVisuals();
            HidePathVisuals();
            if (trail != null) trail.emitting = false;
        }

        private static void SetLine(LineRenderer line, Color color, Vector2 from, Vector2 to)
        {
            line.enabled = true;
            line.positionCount = 2;
            line.startColor = color;
            line.endColor = color;
            line.SetPosition(0, from);
            line.SetPosition(1, to);
        }

        // Placeholder combo trail: white, then hotter and wider each hit.

        private void CreateTrail()
        {
            var go = new GameObject("RicochetTrail");
            go.transform.SetParent(transform, false);
            go.transform.position = skill.BodyCenter;
            trail = go.AddComponent<TrailRenderer>();
            trail.sharedMaterial = look.LineMaterial != null ? look.LineMaterial : DebugShapes.DefaultMaterial;
            trail.minVertexDistance = 0.05f;
            trail.numCapVertices = 2;
            trail.sortingLayerID = SortingLayers.Effects;
            trail.sortingOrder = TrailOrder;
            trail.emitting = false;
        }

        private void HeatTrail(int hits)
        {
            float heat = Mathf.Clamp01((float)hits / look.TrailHotAtHits);
            Color color = Color.Lerp(look.TrailCool, look.TrailHot, heat);
            trail.startColor = color;
            trail.endColor = new Color(color.r, color.g, color.b, 0f);
            trail.widthMultiplier = look.TrailWidth * (1f + heat);
            trail.time = look.TrailTime;
        }

        private void OnDrawGizmosSelected()
        {
            var ricochet = GetComponent<PlayerRicochetSkill>();
            if (ricochet == null || ricochet.Config == null) return;
            Gizmos.color = new Color(1f, 0.8f, 0.3f, 0.6f);
            Gizmos.DrawWireSphere(ricochet.FeetCenter, ricochet.Config.FirstTargetRange);
        }
    }
}
