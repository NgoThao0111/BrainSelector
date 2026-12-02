using System;
using System.Collections.Generic;
using BrainFrameWork;
using UnityEngine;

namespace Traffic.LevelK
{
    [Serializable]
    public sealed class TrafficBrainL1 : Brain<BrainContext, TrafficCommand>
    {
        private const int MaxPredictedNeighbors = 3;
        [SerializeField, Min(0.1f)] private float speed = 5f;
        [SerializeField, Min(0.1f)] private float assumedL0Speed = 5f;
        [SerializeField, Min(0.5f)] private float rowSpacing = 2f;
        [SerializeField, Min(0.1f)] private float columnSpacing = 0.5f;
        [SerializeField, Min(0.1f)] private float neighborRadius = 10f;
        [SerializeField, Range(2, 12)] private int predictionSteps = 6;
        [SerializeField, Min(0f)] private float separation = 1.5f;
        [SerializeField, Min(0f)] private float alignment = 0.5f;
        [SerializeField, Min(0f)] private float cohesion = 0.2f;
        [SerializeField, Min(0f)] private float clearance = 0.25f;

        private sealed class Prediction
        {
            public float Radius;
            public bool SameDirection;
            public Vector2[] Points;
        }

        public override TrafficCommand Evaluate(BrainContext context)
        {
            TrafficCommand command = Decide(context.Read(TrafficQueries.Navigation), context.Read(TrafficQueries.Neighbors), speed);
            Debug.Log($"[TrafficBrainL1] Evaluate: Position={command.Position}, Forward={command.Forward}, Route={command.Route}, Waypoint={command.Waypoint}");
            return command;
        }

        internal TrafficCommand Decide(TrafficNavigation state,
            IReadOnlyList<TrafficNeighborObservation> neighbors, float speed)
        {
            TrafficCommand routeCommand = TrafficBrainL0.Decide(state, speed, rowSpacing, columnSpacing);
            int steps = Mathf.Clamp(predictionSteps, 2, 12);
            float interval = Mathf.Max(state.DeltaTime, 0.12f);
            List<Prediction> predictions = PredictNeighbors(state, neighbors, steps, interval);
            if (predictions.Count == 0)
            {
                Debug.Log($"[TrafficBrainL1] No neighbors detected.");
                return routeCommand;
            }

            Vector2 routeStep = state.Project(routeCommand.Position) - state.Position;
            Vector2 preferred = BoidsVelocity(state, predictions, routeStep, interval, speed);
            var best = new TrafficCommand
            {
                Position = state.ToWorld(state.Position), Forward = state.Heading,
                Route = routeCommand.Route, Waypoint = state.Route == routeCommand.Route ? state.Waypoint : 0
            };
            float bestScore = float.NegativeInfinity;

            Consider(state, routeCommand, Rollout(state, state, speed, steps, interval),
                predictions, preferred, interval, ref best, ref bestScore);

            TrafficCommand slowerRoute = TrafficBrainL0.Decide(state, speed * 0.5f, rowSpacing, columnSpacing);
            Consider(state, slowerRoute, Rollout(state, state, speed * 0.5f, steps, interval),
                predictions, preferred, interval, ref best, ref bestScore);

            // Free steering stays within the current travel lane. L0's route handles borrowing.
            ConsiderSteering(state, preferred, preferred, predictions, steps, interval, ref best, ref bestScore);
            ConsiderSteering(state, preferred * 0.5f, preferred, predictions, steps, interval, ref best, ref bestScore);
            Debug.Log($"[TrafficBrainL1] Best command: Position={best.Position}, Forward={best.Forward}, Route={best.Route}, Waypoint={best.Waypoint}, Score={bestScore}");
            return best;
        }

        private List<Prediction> PredictNeighbors(TrafficNavigation state,
            IReadOnlyList<TrafficNeighborObservation> neighbors, int steps, float interval)
        {
            var predictions = new List<Prediction>();
            var nearest = new List<TrafficNeighborObservation>(neighbors);
            nearest.Sort((a, b) => (a.Position - state.Position).sqrMagnitude.CompareTo(
                (b.Position - state.Position).sqrMagnitude));
            foreach (TrafficNeighborObservation neighbor in nearest)
            {
                if (predictions.Count == MaxPredictedNeighbors ||
                    (neighbor.Position - state.Position).sqrMagnitude > neighborRadius * neighborRadius)
                    break;

                bool sameDirection = neighbor.Heading.y >= 0f;
                float observedSpeed = neighbor.HasVelocity
                    ? Mathf.Min(neighbor.Velocity.magnitude, state.VehicleSpeedLimit) : assumedL0Speed;
                TrafficNavigation hypothesis = AssumeL0State(state, neighbor, sameDirection, interval);

                predictions.Add(new Prediction
                {
                    Radius = neighbor.Radius,
                    SameDirection = sameDirection,
                    Points = Rollout(hypothesis, state, observedSpeed, steps, interval)
                });
            }
            return predictions;
        }

        internal static TrafficNavigation AssumeL0State(TrafficNavigation state,
            TrafficNeighborObservation neighbor, bool sameDirection, float interval)
        {
            Rect lane = state.OriginalLane;
            if (!sameDirection)
            {
                lane = state.Road.xMin < lane.xMin
                    ? Rect.MinMaxRect(state.Road.xMin, lane.yMin, lane.xMin, lane.yMax)
                    : Rect.MinMaxRect(lane.xMax, lane.yMin, state.Road.xMax, lane.yMax);
            }

            float sign = sameDirection ? 1f : -1f;
            var origin = new Vector2(lane.center.x, sameDirection ? lane.yMin : lane.yMax);
            Vector2 ProjectPoint(Vector2 point) => (point - origin) * sign;
            Rect ProjectArea(Rect area)
            {
                Vector2 a = ProjectPoint(area.min);
                Vector2 b = ProjectPoint(area.max);
                return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y),
                    Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
            }

            // Predict the other car from visible static obstacles and its observed motion.
            var blocks = new List<TrafficBlock>();
            foreach (TrafficBlock block in state.Blocks)
            {
                if (block.MaxSpeed == 0f)
                    blocks.Add(new TrafficBlock(ProjectArea(block.Area), 0f));
            }

            Vector3 heading = state.Right * neighbor.Heading.x + state.Forward * neighbor.Heading.y;
            return new TrafficNavigation(state.ToWorld(origin), state.Forward * sign,
                ProjectPoint(neighbor.Position), heading, ProjectArea(lane), ProjectArea(state.Road),
                ProjectArea(state.ObservedArea), state.VehicleSpeedLimit, neighbor.Radius, interval,
                blocks, null, 0, neighbor.Velocity * sign);
        }

        private Vector2[] Rollout(TrafficNavigation initial, TrafficNavigation observer,
            float desiredSpeed, int steps, float interval)
        {
            var points = new Vector2[steps + 1];
            Vector2 position = initial.Position;
            Vector3 heading = initial.Heading;
            TrafficRoute route = initial.Route;
            int waypoint = initial.Waypoint;
            // Use the observed scene as input to each L0 rollout. Other cars get their own rollout.
            var blocks = new List<TrafficBlock>(initial.Blocks);
            points[0] = observer.Project(initial.ToWorld(position));
            for (int i = 1; i <= steps; i++)
            {
                var simulated = new TrafficNavigation(initial.Origin, initial.Forward, position, heading,
                    initial.OriginalLane, initial.Road, initial.ObservedArea, initial.VehicleSpeedLimit,
                    initial.Radius, interval, blocks, route, waypoint);
                TrafficCommand command = TrafficBrainL0.Decide(simulated, desiredSpeed, rowSpacing, columnSpacing);
                position = initial.Project(command.Position);
                heading = command.Forward;
                route = command.Route;
                waypoint = command.Waypoint;
                points[i] = observer.Project(command.Position);
            }
            return points;
        }

        private Vector2 BoidsVelocity(TrafficNavigation state, List<Prediction> predictions,
            Vector2 routeStep, float interval, float speed)
        {
            Vector2 steerAway = Vector2.zero;
            Vector2 averageVelocity = Vector2.zero;
            Vector2 groupOffset = Vector2.zero;
            int groupSize = 0;
            float range = Mathf.Max(neighborRadius, 0.1f);
            Vector2 direction = routeStep.sqrMagnitude > 0f ? routeStep.normalized : Vector2.up;
            foreach (Prediction prediction in predictions)
            {
                Vector2 offset = prediction.Points[1] - (state.Position + direction * speed * interval);
                steerAway -= offset.normalized * (speed * Mathf.Clamp01(1f - offset.magnitude / range));
                if (!prediction.SameDirection)
                    continue;

                averageVelocity += (prediction.Points[1] - prediction.Points[0]) / interval;
                groupOffset += prediction.Points[0] - state.Position;
                groupSize++;
            }

            Vector2 velocity = direction * speed + steerAway * separation;
            if (groupSize > 0)
            {
                velocity += (averageVelocity / groupSize - direction * speed) * alignment;
                velocity += groupOffset / groupSize * (speed / range * cohesion);
            }
            velocity.y = Mathf.Max(0f, velocity.y);
            velocity.x = Mathf.Clamp(velocity.x, -velocity.y * 0.5f, velocity.y * 0.5f);
            return Vector2.ClampMagnitude(velocity, speed);
        }

        private void ConsiderSteering(TrafficNavigation state, Vector2 velocity, Vector2 preferred,
            List<Prediction> predictions, int steps, float interval,
            ref TrafficCommand best, ref float bestScore)
        {
            if (velocity.sqrMagnitude < 0.000001f)
                return;

            Vector2 AtTime(float time)
            {
                float duration = Mathf.Min(time, Mathf.Max(0f, state.OriginalLane.yMax - state.Position.y) / velocity.y);
                return state.Position + velocity * duration;
            }

            Vector2 next = AtTime(state.DeltaTime);
            if (!TrafficPathPlanner.IsClear(state, state.OriginalLane, state.Position, next, state.DeltaTime, true))
                return;

            var points = new Vector2[steps + 1];
            points[0] = state.Position;
            for (int i = 1; i <= steps; i++)
            {
                points[i] = AtTime(interval * i);
                if (!TrafficPathPlanner.IsClear(state, state.OriginalLane, points[i - 1], points[i], 0f, false))
                    return;
            }

            Vector3 position = state.ToWorld(next);
            var command = new TrafficCommand
            {
                Position = position,
                Forward = (position - state.ToWorld(state.Position)).normalized
            };
            if (command.Forward.sqrMagnitude > 0f)
                Consider(state, command, points, predictions, preferred, interval, ref best, ref bestScore);
        }

        private void Consider(TrafficNavigation state, TrafficCommand command, Vector2[] trajectory,
            List<Prediction> predictions, Vector2 preferred, float interval,
            ref TrafficCommand best, ref float bestScore)
        {
            if ((state.Project(command.Position) - state.Position).sqrMagnitude < 0.000001f)
                return;

            float minGap = neighborRadius;
            foreach (Prediction prediction in predictions)
            {
                float combinedRadius = state.Radius + prediction.Radius;
                for (int i = 1; i < trajectory.Length; i++)
                {
                    Vector2 relativeStart = trajectory[i - 1] - prediction.Points[i - 1];
                    Vector2 relativeEnd = trajectory[i] - prediction.Points[i];
                    Vector2 change = relativeEnd - relativeStart;
                    float t = change.sqrMagnitude > 0f
                        ? Mathf.Clamp01(-Vector2.Dot(relativeStart, change) / change.sqrMagnitude) : 0f;
                    float gap = (relativeStart + change * t).magnitude - combinedRadius;
                    if (gap < clearance)
                        return;
                    minGap = Mathf.Min(minGap, gap);
                }
            }

            Vector2 velocity = (trajectory[1] - trajectory[0]) / interval;
            var heading = new Vector2(Vector3.Dot(state.Heading, state.Right), Vector3.Dot(state.Heading, state.Forward));
            float progress = trajectory[trajectory.Length - 1].y - state.Position.y;
            float turning = 1f - Vector2.Dot(heading, velocity.normalized);
            float score = progress + minGap * 0.25f - (velocity - preferred).magnitude * 0.25f - turning * 0.5f;
            if (score > bestScore)
            {
                bestScore = score;
                best = command;
            }
        }
    }
}
