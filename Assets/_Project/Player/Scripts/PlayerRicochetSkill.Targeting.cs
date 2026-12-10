using System.Collections.Generic;
using GarlicGame.Combat;
using UnityEngine;

namespace GarlicGame.Player
{
    // PlayerRicochetSkill, TARGETING: route planning, target picks, walls, line of sight, touch geometry.
    // Pure picking rule: RicochetRules.PickBest. Also answers the trip's scene questions (IRicochetTripWorld, bottom).
    public partial class PlayerRicochetSkill : IRicochetTripWorld
    {
        // ---------- Choosing targets ----------

        // First target's team. Every later hop stays on it (enemy chains never wander onto switches). Null while picking.
        private Team? routeTeam;

        /// <summary>Preview route: aimed first target, then next-target picks.</summary>
        private void PlanRoute()
        {
            plannedRoute.Clear();
            predictedFrame = predictedPathFrame = -1; // cached preview was for the old route
            routeTeam = null;
            Hurtbox first = PickFirstTarget();
            if (first == null) return;
            plannedRoute.Add(first);
            routeTeam = first.Team;

            int length = IsPuzzleChain(first) ? config.PuzzleHitsMax : config.PreviewHits;
            Hurtbox current = first;
            Vector2 forward = TargetCenter(first) - FeetCenter;
            while (plannedRoute.Count < length)
            {
                Hurtbox next = PickNextTarget(current.Collider, TargetCenter(current), forward, current, plannedRoute);
                if (next == null) break;
                forward = TargetCenter(next) - TargetCenter(current);
                plannedRoute.Add(next);
                current = next;
            }
        }

        /// <summary>Drop targets destroyed since planning.</summary>
        private void RemoveDestroyedTargets() => plannedRoute.RemoveAll(h => h == null || h.Collider == null);

        /// <summary>Cursor: nearest the cursor. Keys / stick: in the aim cone, nearest and most in line.</summary>
        private Hurtbox PickFirstTarget()
        {
            float widest = Mathf.Max(config.FirstTargetRange, config.PuzzleFirstTargetRange);
            GatherTargets(FeetCenter, widest + ExtentOf(bodyCollider));
            scored.Clear();
            foreach (Hurtbox h in candidates)
            {
                float distance = EdgeDistance(bodyCollider, h.Collider);
                bool usable = distance <= FirstRangeFor(h) && HasLineOfSight(FeetCenter, TargetCenter(h), h.Collider, bodyCollider);
                scored.Add(new RouteCandidate
                {
                    Distance = CursorValid ? DistanceToPoint(h.Collider, CursorPoint) : distance,
                    Angle = CursorValid ? 0f : Vector2.Angle(AimDirection, TargetCenter(h) - FeetCenter),
                    Excluded = !usable,
                });
            }

            int best = CursorValid
                ? RicochetRules.PickBest(scored, float.MaxValue, 180f, 0f, allowVisited: true)
                : RicochetRules.PickBest(scored, widest, config.AimConeAngle * 0.5f, config.ForwardBias, allowVisited: true);
            return best >= 0 ? candidates[best] : null;
        }

        /// <summary>After hitting `from`: the planned next target if still reachable, else a fresh pick.</summary>
        private Hurtbox ChooseNext(Hurtbox from, out int nextPlanIndex)
        {
            nextPlanIndex = -1;
            if (from == null) return PickNextTarget(bodyCollider, FeetCenter, travelDirection, null, visited);

            if (planIndex >= 0 && planIndex + 1 < plannedRoute.Count)
            {
                Hurtbox planned = plannedRoute[planIndex + 1];
                bool spent = IsOncePerChain(planned) && visited.Contains(planned);
                if (IsTargetable(planned) && planned != from && !spent && !unreachable.Contains(planned) &&
                    EdgeDistance(from.Collider, planned.Collider) <= HopRange &&
                    HasLineOfSight(TargetCenter(from), TargetCenter(planned), planned.Collider, from.Collider))
                {
                    nextPlanIndex = planIndex + 1;
                    hopsOnPlan++;
                    return planned;
                }
            }
            if (planIndex >= 0 && planIndex + 1 < plannedRoute.Count) hopsOffPlan++; // preview promised one we can't reach
            return PickNextTarget(from.Collider, TargetCenter(from), travelDirection, from, visited);
        }

        /// <summary>Best target within Hop Range, never `justHit` — unless it's the lone one left (Bounce Back Off Lone Target).</summary>
        private Hurtbox PickNextTarget(Collider2D fromCollider, Vector2 fromCenter, Vector2 forward, Hurtbox justHit,
            ICollection<Hurtbox> alreadyHit)
        {
            GatherTargets(fromCenter, HopRange + ExtentOf(fromCollider));
            scored.Clear();
            foreach (Hurtbox h in candidates)
            {
                bool isJustHit = h == justHit; // still gets an entry so `scored` lines up with `candidates`
                bool visitedBefore = alreadyHit.Contains(h);
                bool spent = visitedBefore && IsOncePerChain(h); // switches count once
                float distance = isJustHit ? 0f : EdgeDistance(fromCollider, h.Collider);
                bool usable = !isJustHit && !spent && !unreachable.Contains(h) && distance <= HopRange &&
                              HasLineOfSight(fromCenter, TargetCenter(h), h.Collider, fromCollider);
                scored.Add(new RouteCandidate
                {
                    Distance = distance,
                    Angle = forward.sqrMagnitude > 0.0001f ? Vector2.Angle(forward, TargetCenter(h) - fromCenter) : 0f,
                    Visited = visitedBefore,
                    Excluded = !usable,
                });
            }

            int best = RicochetRules.PickBest(scored, HopRange, 180f, config.ForwardBias, config.AllowRevisits);
            if (best >= 0) return candidates[best];

            bool canGoBack = config.BounceBackOffLoneTarget && justHit != null && IsTargetable(justHit) &&
                             !IsOncePerChain(justHit) && !unreachable.Contains(justHit);
            return canGoBack ? justHit : null;
        }

        private void GatherTargets(Vector2 center, float radius)
        {
            HitScan.Circle(center, radius, scanned);
            candidates.Clear();
            foreach (Hurtbox h in scanned)
                if (IsTargetable(h) && CanBeAutoTargeted(h) && OnRouteTeam(h)) candidates.Add(h);
        }

        private bool OnRouteTeam(Hurtbox h) => routeTeam == null || h.Team == routeTeam.Value;

        // Switches get their own reach: puzzles are laid out wider.
        private float FirstRangeFor(Hurtbox h) => h.Team == Team.World ? config.PuzzleFirstTargetRange : config.FirstTargetRange;
        private float HopRange => routeTeam == Team.World ? config.PuzzleHopRange : config.HopRange;

        // ---------- Walls ----------

        /// <summary>Nothing solid between two points. Both ends' colliders ignored.</summary>
        private bool HasLineOfSight(Vector2 from, Vector2 to, Collider2D toCollider, Collider2D fromCollider)
        {
            if (!config.RequireLineOfSight) return true;
            int count = Physics2D.Linecast(from, to, SolidOnly, wallHits);
            for (int i = 0; i < count; i++)
                if (IsWall(wallHits[i].collider, toCollider, fromCollider)) return false;
            return true;
        }

        /// <summary>Walls and immovable things (boss base too). Not: characters, RicochetPassThrough switches, us, the excepted two.</summary>
        private bool IsWall(Collider2D c, Collider2D exceptA, Collider2D exceptB)
        {
            if (c == null || RicochetPassThrough.Marks(c)) return false;
            Rigidbody2D rb = c.attachedRigidbody;
            if (rb == body) return false;
            if (rb != null && rb.bodyType == RigidbodyType2D.Dynamic) return false;
            return !SameBody(c, exceptA) && !SameBody(c, exceptB);
        }

        private enum WallResult { Clear, SlippedPastCorner, Stopped }

        // A bit under the body: brushing a wall isn't a hit.
        private float WallCastRadius => BodyRadius * 0.9f;

        /// <summary>
        /// Safety net (collision is off): move toward `to`, stopping at walls.
        /// A corner graze (overlap up to Corner Slip) slides past instead. Same distance moved: timing untouched.
        /// </summary>
        private Vector2 MoveAroundWalls(Vector2 from, Vector2 to, Collider2D exceptA, Collider2D exceptB, out WallResult result)
        {
            Vector2 stop = CastToWall(from, to, exceptA, exceptB, out RaycastHit2D wall);
            result = wall.collider == null ? WallResult.Clear : WallResult.Stopped;
            if (wall.collider == null || config.CornerSlip <= 0f) return stop;

            Vector2 direction = (to - from).normalized;
            if (RicochetRules.CornerOverlap(from, direction, wall.point, WallCastRadius) > config.CornerSlip) return stop; // head-on

            Vector2 slide = RicochetRules.SlideAlong(to - stop, wall.normal);
            if (slide == Vector2.zero) return stop;
            Vector2 slid = CastToWall(stop, stop + slide, exceptA, exceptB, out RaycastHit2D second);
            result = second.collider == null ? WallResult.SlippedPastCorner : WallResult.Stopped;
            return slid;
        }

        /// <summary>
        /// Furthest point toward `to` before a wall; `wall` = the wall hit (none = clear).
        /// Walls we're already inside are ignored, so we can always get out.
        /// </summary>
        private Vector2 CastToWall(Vector2 from, Vector2 to, Collider2D exceptA, Collider2D exceptB, out RaycastHit2D wall)
        {
            wall = default;
            Vector2 move = to - from;
            float length = move.magnitude;
            if (length < 0.0001f) return to;
            Vector2 dir = move / length;
            float allowed = length;
            int count = Physics2D.CircleCast(from, WallCastRadius, dir, SolidOnly, wallHits, length);
            for (int i = 0; i < count; i++)
            {
                RaycastHit2D hit = wallHits[i];
                if (hit.distance <= 0f || !IsWall(hit.collider, exceptA, exceptB)) continue; // 0 = already inside
                if (hit.distance - Skin >= allowed) continue;
                allowed = Mathf.Max(0f, hit.distance - Skin);
                wall = hit;
            }
            return from + dir * allowed;
        }

        private static bool SameBody(Collider2D c, Collider2D other) =>
            other != null && (c == other || (c.attachedRigidbody != null && c.attachedRigidbody == other.attachedRigidbody));

        /// <summary>Halve the curve's bow until it clears walls. Straight line = fallback (checked at pick time).</summary>
        private Vector2 KeepCurveOffWalls(Vector2 from, Vector2 control, Vector2 to, Collider2D ends, Collider2D start)
        {
            for (int attempt = 0; attempt < 4 && control != from; attempt++)
            {
                if (CurveIsClear(from, control, to, ends, start)) return control;
                control = Vector2.Lerp(from, control, 0.5f);
            }
            return CurveIsClear(from, control, to, ends, start) ? control : from;
        }

        private bool CurveIsClear(Vector2 from, Vector2 control, Vector2 to, Collider2D exceptA, Collider2D exceptB)
        {
            const int Samples = 8; // check resolution
            float radius = WallCastRadius;
            Vector2 previous = from;
            for (int i = 1; i <= Samples; i++)
            {
                Vector2 p = RicochetRules.Bezier(from, control, to, (float)i / Samples);
                Vector2 step = p - previous;
                float length = step.magnitude;
                if (length > 0.0001f)
                {
                    int count = Physics2D.CircleCast(previous, radius, step / length, SolidOnly, wallHits, length);
                    for (int h = 0; h < count; h++)
                        if (IsWall(wallHits[h].collider, exceptA, exceptB)) return false;
                }
                previous = p;
            }
            return true;
        }

        // ---------- Enemy bodies ----------
        // Collision is off mid-chain, so crossing a body is safe; it just reads as sliding. Bend around when we can.

        private readonly List<Vector2> bends = new List<Vector2>();
        private readonly List<Hurtbox> bodyHits = new List<Hurtbox>();

        /// <summary>First sideways bend that clears bodies and walls and still meets the target squarely. None: as is.</summary>
        private Vector2 KeepCurveOffBodies(Vector2 from, Vector2 control, Vector2 to, Hurtbox target, Hurtbox lastHit, out BodyPath path)
        {
            path = BodyPath.Clear;
            if (config.BodyClearance <= 0f || CurveClearsBodies(from, control, to)) return control;

            RicochetFlowRules.BendCandidates(from, control, to, config.BodyBendStep, config.BodyBendSteps, bends);
            Vector2 intoTarget = target != null ? TargetCenter(target) - to : to - control;
            foreach (Vector2 bend in bends)
            {
                if (Vector2.Angle(to - bend, intoTarget) > config.BendMaxArrivalAngle) continue; // would touch it sideways
                if (!CurveIsClear(from, bend, to, ColliderOf(target), ColliderOf(lastHit))) continue; // walls
                if (!CurveClearsBodies(from, bend, to)) continue;
                path = BodyPath.Bent;
                return bend;
            }
            path = BodyPath.PassesThrough;
            return control;
        }

        /// <summary>
        /// No enemy body along the curve. Probe is smaller than the garlic (Body Clearance),
        /// so touching the hop's own start and end bodies doesn't count.
        /// </summary>
        private bool CurveClearsBodies(Vector2 from, Vector2 control, Vector2 to)
        {
            const int Samples = 12; // check resolution
            float probe = BodyRadius * config.BodyClearance;
            for (int i = 1; i < Samples; i++)
            {
                HitScan.Circle(RicochetRules.Bezier(from, control, to, i / (float)Samples), probe, bodyHits);
                foreach (Hurtbox h in bodyHits)
                    if (h != null && h.Team != OwnTeam && h.Team != Team.World) return false;
            }
            return true;
        }

        // ---------- Geometry ----------

        private static Vector2 TargetCenter(Hurtbox h) => h.Collider != null ? CenterOf(h.Collider) : (Vector2)h.transform.position;

        private static float DistanceToPoint(Collider2D c, Vector2 point) => Vector2.Distance(point, c.ClosestPoint(point));

        /// <summary>Our centre when our edge touches `h` from the `approachFrom` side.</summary>
        private Vector2 ContactPointOn(Hurtbox h, Vector2 approachFrom)
        {
            Vector2 center = TargetCenter(h);
            Vector2 side = approachFrom - center;
            if (side.sqrMagnitude < 0.0001f) side = -travelDirection;
            side.Normalize();
            Vector2 outline = h.Collider.ClosestPoint(center + side * (ExtentOf(h.Collider) + 1f));
            return outline + side * BodyRadius;
        }

        /// <summary>From `h` to us. Unclear: back the way we came.</summary>
        private Vector2 AwayFrom(Hurtbox h)
        {
            Vector2 away = h != null ? FeetCenter - TargetCenter(h) : Vector2.zero;
            return away.sqrMagnitude > 0.0001f ? away.normalized : -travelDirection;
        }

        // ---------- IRicochetTripWorld ----------

        Vector2 IRicochetTripWorld.TargetCenter(Hurtbox h) => TargetCenter(h);
        Vector2 IRicochetTripWorld.ContactPointOn(Hurtbox h, Vector2 approachFrom) => ContactPointOn(h, approachFrom);

        float IRicochetTripWorld.ClearDistance(Vector2 from, Vector2 dir, float distance, Hurtbox ignoreA, Hurtbox ignoreB)
        {
            int count = Physics2D.CircleCast(from, WallCastRadius, dir, SolidOnly, wallHits, distance);
            for (int i = 0; i < count; i++)
                if (IsWall(wallHits[i].collider, ColliderOf(ignoreA), ColliderOf(ignoreB)))
                    distance = Mathf.Min(distance, Mathf.Max(0f, wallHits[i].distance - Skin));
            return distance;
        }

        Vector2 IRicochetTripWorld.KeepCurveOffWalls(Vector2 from, Vector2 control, Vector2 to, Hurtbox ignoreA, Hurtbox ignoreB) =>
            KeepCurveOffWalls(from, control, to, ColliderOf(ignoreA), ColliderOf(ignoreB));

        Vector2 IRicochetTripWorld.KeepCurveOffBodies(Vector2 from, Vector2 control, Vector2 to, Hurtbox target, Hurtbox lastHit,
            out BodyPath path) => KeepCurveOffBodies(from, control, to, target, lastHit, out path);

        private static Collider2D ColliderOf(Hurtbox h) => h != null ? h.Collider : null;
    }
}
