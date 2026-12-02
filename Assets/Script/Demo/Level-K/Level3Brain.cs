using System;
using System.Collections.Generic;
using BrainFrameWork;
using UnityEngine;

namespace Traffic.LevelK
{
    [Serializable]
    public sealed class TrafficBrainL3 : Brain<BrainContext, TrafficCommand>
    {
        [SerializeField, Min(0.1f)] private float speed = 6f;
        [SerializeField, Min(0f)] private float clearance = 0.25f;
        [SerializeField, Min(0.1f)] private float followingTime = 0.8f;
        [SerializeField, Min(0.1f)] private float overtakeRange = 18f;
        [SerializeField, Min(0.1f)] private float laneChangeDistance = 7f;

        private readonly TrafficBrainL2 lowerPolicy = new();

        public override TrafficCommand Evaluate(BrainContext context)
        {
            TrafficNavigation state = context.Read(TrafficQueries.Navigation);
            IReadOnlyList<TrafficNeighborObservation> neighbors = context.Read(TrafficQueries.Neighbors);
            float cruiseSpeed = Mathf.Min(speed, state.VehicleSpeedLimit);
            if (state.Route != null && state.Route.IsOvertake && state.Waypoint < state.Route.Count)
            {
                if (RouteIsClear(state, neighbors, state.Route, state.Waypoint, cruiseSpeed))
                    return MoveAlong(state, state.Route, state.Waypoint, cruiseSpeed);

                if (!TrafficPathPlanner.FitsLane(state.OriginalLane, state.Position.x, state.Radius))
                    return TryReturn(state, neighbors, cruiseSpeed);

                // Cancel before entering the opposing lane and fall back to following.
                state = new TrafficNavigation(state.Origin, state.Forward, state.Position, state.Heading,
                    state.OriginalLane, state.Road, state.ObservedArea, state.VehicleSpeedLimit,
                    state.Radius, state.DeltaTime, new List<TrafficBlock>(state.Blocks), null, 0, state.Velocity);
            }

            float followingSpeed = RuleSpeed(state.Position, 1f, state.Radius, state.OriginalLane,
                neighbors, cruiseSpeed, out TrafficNeighborObservation? leader, out bool yielding);
            if (!yielding && leader.HasValue &&
                TrafficPathPlanner.FitsLane(state.OriginalLane, state.Position.x, state.Radius))
            {
                TrafficRoute pass = PlanOvertake(state, neighbors, leader.Value, cruiseSpeed, laneChangeDistance);
                if (pass != null)
                    return MoveAlong(state, pass, 0, cruiseSpeed);
            }

            return TrafficBrainL0.Decide(state, followingSpeed, 2f, 0.5f);
        }

        private float RuleSpeed(Vector2 position, float direction, float radius, Rect lane,
            IReadOnlyList<TrafficNeighborObservation> neighbors, float cruiseSpeed,
            out TrafficNeighborObservation? leader, out bool yielding)
        {
            leader = null;
            yielding = false;
            float nearest = overtakeRange;
            float target = cruiseSpeed;
            foreach (TrafficNeighborObservation car in neighbors)
            {
                Vector2 offset = car.Position - position;
                float ahead = offset.y * direction;
                float envelope = radius + car.Radius + clearance;
                bool sameDirection = car.Heading.y * direction >= 0f;
                bool overlapsLane = car.Position.x + car.Radius > lane.xMin &&
                    car.Position.x - car.Radius < lane.xMax;
                if (sameDirection && ahead > 0f && overlapsLane && ahead < nearest)
                {
                    nearest = ahead;
                    leader = car;
                }

                bool beingPassed = sameDirection && !overlapsLane && Mathf.Abs(ahead) < envelope * 2f;
                bool oncomingIntrusion = !sameDirection && overlapsLane && ahead >= -envelope && ahead < overtakeRange;
                if (beingPassed || oncomingIntrusion)
                {
                    yielding = true;
                    float yieldSpeed = oncomingIntrusion
                        ? Mathf.Max(0f, (ahead - envelope) / followingTime) : cruiseSpeed * 0.5f;
                    target = Mathf.Min(target, yieldSpeed);
                }
            }

            if (leader.HasValue)
            {
                TrafficNeighborObservation car = leader.Value;
                float gap = Mathf.Max(0f, nearest - radius - car.Radius - clearance);
                target = Mathf.Min(target, gap / followingTime);
            }
            return target;
        }

        private TrafficRoute PlanOvertake(TrafficNavigation state,
            IReadOnlyList<TrafficNeighborObservation> neighbors, TrafficNeighborObservation leader,
            float cruiseSpeed, float changeDistance)
        {
            if (!leader.HasVelocity)
                return null;

            float leaderSpeed = Mathf.Max(0f, leader.Velocity.y);
            if (cruiseSpeed <= leaderSpeed + 0.5f)
                return null;

            Rect opposite = OppositeLane(state);
            float passX = opposite.center.x;
            if (!TrafficPathPlanner.FitsLane(opposite, passX, state.Radius))
                return null;

            Vector2 start = state.Position;
            float gap = state.Radius + leader.Radius + clearance;
            changeDistance = Mathf.Max(changeDistance, Mathf.Abs(passX - start.x) * 1.5f);
            float outwardDistance = new Vector2(passX - start.x, changeDistance).magnitude;
            float returnDistance = new Vector2(passX - state.OriginalLane.center.x, changeDistance).magnitude;
            float turnPenalty = outwardDistance + returnDistance - changeDistance;
            float passY = (leader.Position.y + gap + leaderSpeed *
                ((turnPenalty - start.y) / cruiseSpeed + 3f * state.DeltaTime)) /
                (1f - leaderSpeed / cruiseSpeed);
            passY = Mathf.Max(passY, start.y + changeDistance);
            var route = new TrafficRoute(new List<Vector2>
            {
                new Vector2(passX, start.y + changeDistance),
                new Vector2(passX, passY),
                new Vector2(state.OriginalLane.center.x, passY + changeDistance)
            }, true);

            return RouteIsClear(state, neighbors, route, 0, cruiseSpeed) ? route : null;
        }

        private bool RouteIsClear(TrafficNavigation state, IReadOnlyList<TrafficNeighborObservation> neighbors,
            TrafficRoute route, int waypoint, float cruiseSpeed)
        {
            if (cruiseSpeed <= 0f || state.ObservedArea.xMin > state.Road.xMin ||
                state.ObservedArea.xMax < state.Road.xMax)
                return false;

            float elapsed = 0f;
            Vector2 from = state.Position;
            var forecasts = new Vector2[neighbors.Count];
            var observed = new Vector2[neighbors.Count];
            var nearest = new List<int>(neighbors.Count);
            for (int i = 0; i < neighbors.Count; i++)
            {
                observed[i] = TrafficBrainL2.ObservedVelocity(state, neighbors[i]);
                forecasts[i] = observed[i];
                nearest.Add(i);
            }
            nearest.Sort((a, b) => (neighbors[a].Position - state.Position).sqrMagnitude.CompareTo(
                (neighbors[b].Position - state.Position).sqrMagnitude));
            for (int i = 0; i < Mathf.Min(3, nearest.Count); i++)
            {
                int index = nearest[i];
                TrafficNeighborObservation car = neighbors[index];
                TrafficNavigation hypothesis = TrafficBrainL1.AssumeL0State(state, car, car.Heading.y >= 0f, state.DeltaTime);
                var visible = TrafficBrainL2.InferredNeighbors(state, hypothesis, neighbors, index);
                TrafficCommand prediction = lowerPolicy.Decide(hypothesis, visible, state.VehicleSpeedLimit);
                forecasts[index] = (state.Project(prediction.Position) - car.Position) / state.DeltaTime;
            }
            for (int i = waypoint; i < route.Count; i++)
            {
                Vector2 to = route[i];
                float duration = Mathf.Ceil(Vector2.Distance(from, to) / (cruiseSpeed * state.DeltaTime)) * state.DeltaTime;
                float end = elapsed + duration;
                if (to.y > state.OriginalLane.yMax ||
                    !TrafficPathPlanner.IsObserved(state, from, to, state.Radius + state.VehicleSpeedLimit * end) ||
                    !TrafficPathPlanner.IsClear(state, state.Road, from, to, 0f, false))
                    return false;

                for (int neighbor = 0; neighbor < neighbors.Count; neighbor++)
                {
                    TrafficNeighborObservation car = neighbors[neighbor];
                    float gap = state.Radius + car.Radius + clearance;
                    // Keep the observed-velocity check even if the modeled driver is likely to yield.
                    if (!Separated(from, to, car.Position, observed[neighbor], elapsed, end, gap) ||
                        !Separated(from, to, car.Position, forecasts[neighbor], elapsed, end, gap))
                        return false;

                    if (car.Heading.y < 0f && car.Position.y > from.y &&
                        !Separated(from, to, car.Position, Vector2.down * state.VehicleSpeedLimit,
                            elapsed, end, gap))
                        return false;
                }

                from = to;
                elapsed = end;
            }
            return true;
        }

        private TrafficCommand TryReturn(TrafficNavigation state,
            IReadOnlyList<TrafficNeighborObservation> neighbors, float cruiseSpeed)
        {
            var target = new Vector2(state.OriginalLane.center.x, state.Position.y + laneChangeDistance);
            var route = new TrafficRoute(new List<Vector2> { target }, true);
            return RouteIsClear(state, neighbors, route, 0, cruiseSpeed)
                ? MoveAlong(state, route, 0, cruiseSpeed)
                : Hold(state, state.Route, state.Waypoint);
        }

        private static TrafficCommand MoveAlong(TrafficNavigation state, TrafficRoute route,
            int waypoint, float cruiseSpeed)
        {
            Vector2 next = Vector2.MoveTowards(state.Position, route[waypoint], cruiseSpeed * state.DeltaTime);
            if (!TrafficPathPlanner.IsClear(state, state.Road, state.Position, next, state.DeltaTime, true))
                return Hold(state, route, waypoint);

            TrafficCommand command = Hold(state, route, next == route[waypoint] ? waypoint + 1 : waypoint);
            Vector3 position = state.ToWorld(next);
            Vector3 direction = position - command.Position;
            command.Position = position;
            if (direction.sqrMagnitude > 0.000001f)
                command.Forward = direction.normalized;
            return command;
        }

        private static TrafficCommand Hold(TrafficNavigation state, TrafficRoute route, int waypoint)
        {
            return new TrafficCommand
            {
                Position = state.ToWorld(state.Position), Forward = state.Heading,
                Route = route, Waypoint = waypoint
            };
        }

        private static Rect OppositeLane(TrafficNavigation state)
        {
            Rect lane = state.OriginalLane;
            return state.Road.xMin < lane.xMin
                ? Rect.MinMaxRect(state.Road.xMin, lane.yMin, lane.xMin, lane.yMax)
                : Rect.MinMaxRect(lane.xMax, lane.yMin, state.Road.xMax, lane.yMax);
        }

        private static bool Separated(Vector2 from, Vector2 to, Vector2 position, Vector2 velocity,
            float startTime, float endTime, float gap)
        {
            Vector2 relativeStart = from - (position + velocity * startTime);
            Vector2 relativeEnd = to - (position + velocity * endTime);
            Vector2 change = relativeEnd - relativeStart;
            float t = change.sqrMagnitude > 0f ? Mathf.Clamp01(-Vector2.Dot(relativeStart, change) / change.sqrMagnitude) : 0f;
            return (relativeStart + change * t).sqrMagnitude >= gap * gap;
        }

    }
}
