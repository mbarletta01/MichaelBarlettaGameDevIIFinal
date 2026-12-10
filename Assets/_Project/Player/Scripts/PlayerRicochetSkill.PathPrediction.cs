using System.Collections.Generic;
using GarlicGame.Combat;
using UnityEngine;

namespace GarlicGame.Player
{
    // PlayerRicochetSkill, PATH PREDICTION: the path letting go now would fly, for the preview (RicochetSkillView.Path).
    // Fights: traced by a spare RicochetTripMotion, fed like the real chain. Puzzles: straight dashes. Read-only.
    public partial class PlayerRicochetSkill
    {
        private const int PathSamplesPerLeg = 20; // preview smoothness

        private RicochetTripMotion previewTrip;
        private readonly List<RicochetPathLeg> predictedPath = new List<RicochetPathLeg>();
        private readonly List<List<Vector2>> pathPoints = new List<List<Vector2>>(); // reused, no garbage
        private int predictedPathFrame = -1;

        public IReadOnlyList<RicochetPathLeg> PredictPath()
        {
            if (predictedPathFrame == Time.frameCount) return predictedPath;
            predictedPathFrame = Time.frameCount;
            predictedPath.Clear();
            if (config == null || !IsWindingUp) return predictedPath;

            IReadOnlyList<RicochetBeat> beats = PredictBeats();
            if (beats.Count == 0 || plannedRoute.Count == 0 || plannedRoute[0] == null) return predictedPath;
            if (previewTrip == null) previewTrip = new RicochetTripMotion(config, this);

            bool straight = IsPuzzleChain(plannedRoute[0]); // quick replay dashes
            Vector2 from = FeetCenter;
            Vector2 setOff = AimDirection;
            Hurtbox last = null;
            float approach = 0f; // each launch comes from the last leg
            for (int i = 0; i < beats.Count && i < plannedRoute.Count; i++)
            {
                Hurtbox target = plannedRoute[i];
                if (target == null || target.Collider == null) break;
                List<Vector2> points = PointsForLeg(i);

                if (straight)
                {
                    points.Add(from);
                    points.Add(ContactPointOn(target, from));
                }
                else
                {
                    TraceLeg(points, from, setOff, target, last, beats[i].Gap, firstHit: i == 0, approach);
                    approach = previewTrip.ApproachDistance;
                }

                predictedPath.Add(new RicochetPathLeg
                {
                    Number = beats[i].Number,
                    Points = points,
                    Start = beats[i].Time - beats[i].Gap,
                    Duration = beats[i].Gap,
                    Faint = beats[i].Faint,
                });

                // Next leg sets off from the hit point, caroming as the chain will.
                Vector2 end = points[points.Count - 1];
                Vector2 before = points.Count > 1 ? points[points.Count - 2] : from;
                Vector2 heading = end - before;
                if (heading.sqrMagnitude < 0.0001f) heading = TargetCenter(target) - from;
                setOff = RicochetRules.CaromDirection(heading.normalized, end, TargetCenter(target));
                from = end;
                last = target;
            }
            return predictedPath;
        }

        private void TraceLeg(List<Vector2> points, Vector2 from, Vector2 setOff, Hurtbox target, Hurtbox last, float beat,
            bool firstHit, float approach)
        {
            beat = Mathf.Max(beat, Time.fixedDeltaTime);
            previewTrip.Start(new TripRequest
            {
                Kind = firstHit ? TripKind.Launch : TripKind.AfterHit,
                From = from,
                SetOffDirection = setOff,
                Target = target,
                LastHit = last,
                FirstHit = firstHit,
                Beat = beat,
                FallbackSide = -setOff,
                ApproachDistance = approach,
            });
            float step = beat / PathSamplesPerLeg;
            points.Add(from);
            for (int k = 1; k <= PathSamplesPerLeg; k++)
                points.Add(previewTrip.Step(step * k, step).Position);
        }

        private List<Vector2> PointsForLeg(int index)
        {
            while (pathPoints.Count <= index) pathPoints.Add(new List<Vector2>(PathSamplesPerLeg + 1));
            pathPoints[index].Clear();
            return pathPoints[index];
        }
    }
}
