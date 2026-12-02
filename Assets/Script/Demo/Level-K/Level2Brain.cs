using System;
using System.Collections.Generic;
using BrainFrameWork;
using UnityEngine;

namespace Traffic.LevelK
{
    [Serializable]
    public sealed class TrafficBrainL2 : Brain<BrainContext, TrafficCommand>
    {
        [SerializeField, Min(0.1f)] private float speed = 5f;
        [SerializeField, Min(0.1f)] private float acceleration = 2f;
        [SerializeField, Min(0f)] private float driveWeight = 1f;
        [SerializeField, Min(0f)] private float vehicleWeight = 3f;
        [SerializeField, Min(0f)] private float boundaryWeight = 2f;
        [SerializeField, Min(0f)] private float laneWeight = 1f;
        [SerializeField, Min(0.1f)] private float boundaryRange = 1f;
        [SerializeField, Min(0f)] private float clearance = 0.25f;

        private readonly TrafficBrainL1 lowerPolicy = new();
        private const float Horizon = 0.4f;

        public override TrafficCommand Evaluate(BrainContext context)
        {
            return Decide(context.Read(TrafficQueries.Navigation), context.Read(TrafficQueries.Neighbors), speed);
        }

        internal TrafficCommand Decide(TrafficNavigation state,
            IReadOnlyList<TrafficNeighborObservation> neighbors, float desiredSpeed)
        {
            float cruise = Mathf.Min(desiredSpeed, state.VehicleSpeedLimit);
            float stepSpeed = Mathf.Min(cruise, state.Velocity.magnitude + acceleration * state.DeltaTime);
            TrafficCommand route = TrafficBrainL0.Decide(state, stepSpeed, 2f, 0.5f);
            var hold = new TrafficCommand { Position = state.ToWorld(state.Position), Forward = state.Heading,
                Route = route.Route, Waypoint = route.Route == state.Route ? state.Waypoint : 0 };

            var forecasts = new Vector2[neighbors.Count];
            int modeled = 0;
            Vector2 interaction = Vector2.zero;
            for (int i = 0; i < neighbors.Count; i++)
            {
                TrafficNeighborObservation car = neighbors[i];
                Vector2 offset = car.Position - state.Position;
                forecasts[i] = ObservedVelocity(state, car);
                if (offset.sqrMagnitude <= 100f && modeled < 3)
                {
                    TrafficNavigation hypothesis = TrafficBrainL1.AssumeL0State(state, car, car.Heading.y >= 0f, state.DeltaTime);
                    var visible = InferredNeighbors(state, hypothesis, neighbors, i);
                    TrafficCommand predicted = lowerPolicy.Decide(hypothesis, visible,
                        car.HasVelocity ? forecasts[i].magnitude : cruise);
                    forecasts[i] = (state.Project(predicted.Position) - car.Position) / state.DeltaTime;
                    modeled++;
                }

                Vector2 futureOffset = offset + (forecasts[i] - state.Velocity) * Horizon;
                float gap = futureOffset.magnitude - state.Radius - car.Radius;
                interaction -= futureOffset.normalized * Mathf.Exp(-Mathf.Max(0f, gap));
            }

            Vector2 routeStep = state.Project(route.Position) - state.Position;
            Vector2 guide = routeStep.sqrMagnitude > 0f ? routeStep.normalized : Vector2.up;
            float left = state.Position.x - state.Road.xMin - state.Radius;
            float right = state.Road.xMax - state.Position.x - state.Radius;
            float boundary = Mathf.Clamp01(1f - left / boundaryRange) - Mathf.Clamp01(1f - right / boundaryRange);
            bool onRouteBypass = route.Route != null && route.Waypoint < route.Route.Count &&
                !TrafficPathPlanner.FitsLane(state.OriginalLane, route.Route[route.Waypoint].x, state.Radius);
            float laneTarget = onRouteBypass ? route.Route[route.Waypoint].x : state.OriginalLane.center.x;
            Vector2 forces = (guide * cruise - state.Velocity) * driveWeight + interaction * vehicleWeight +
                Vector2.right * (boundary * boundaryWeight + (laneTarget - state.Position.x) * laneWeight);
            Vector2 preferred = state.Velocity + Vector2.ClampMagnitude(forces, acceleration) * state.DeltaTime;
            preferred.y = Mathf.Max(0f, preferred.y);
            preferred.x = Mathf.Clamp(preferred.x, -preferred.y * 0.5f, preferred.y * 0.5f);
            preferred = Vector2.ClampMagnitude(preferred, cruise);

            TrafficCommand best = hold;
            float score = float.NegativeInfinity;
            Consider(route, state, neighbors, forecasts, preferred, ref best, ref score);
            Consider(TrafficBrainL0.Decide(state, stepSpeed * 0.5f, 2f, 0.5f),
                state, neighbors, forecasts, preferred, ref best, ref score);
            if (!onRouteBypass && route.Route != null)
            {
                ConsiderSteering(preferred, state, neighbors, forecasts, preferred, ref best, ref score);
                ConsiderSteering(preferred * 0.5f, state, neighbors, forecasts, preferred, ref best, ref score);
            }
            return best;
        }

        private void ConsiderSteering(Vector2 velocity, TrafficNavigation state,
            IReadOnlyList<TrafficNeighborObservation> neighbors, Vector2[] forecasts,
            Vector2 preferred, ref TrafficCommand best, ref float score)
        {
            Vector2 next = state.Position + velocity * state.DeltaTime;
            next.y = Mathf.Min(next.y, state.OriginalLane.yMax);
            if (velocity.sqrMagnitude == 0f ||
                !TrafficPathPlanner.IsClear(state, state.OriginalLane, state.Position, next, state.DeltaTime, true))
                return;

            Vector3 target = state.ToWorld(next);
            Vector3 direction = target - state.ToWorld(state.Position);
            if (direction.sqrMagnitude > 0.00000001f)
                Consider(new TrafficCommand { Position = target, Forward = direction.normalized }, state,
                    neighbors, forecasts, preferred, ref best, ref score);
        }

        private void Consider(TrafficCommand command, TrafficNavigation state,
            IReadOnlyList<TrafficNeighborObservation> neighbors, Vector2[] forecasts,
            Vector2 preferred, ref TrafficCommand best, ref float bestScore)
        {
            Vector2 step = state.Project(command.Position) - state.Position;
            if (step.sqrMagnitude < 0.00000001f)
                return;

            Vector2 velocity = step / state.DeltaTime;
            for (int i = 0; i < neighbors.Count; i++)
            {
                TrafficNeighborObservation car = neighbors[i];
                Vector2 relativePosition = car.Position - state.Position;
                Vector2 relativeVelocity = forecasts[i] - velocity;
                float time = relativeVelocity.sqrMagnitude > 0f
                    ? Mathf.Clamp(-Vector2.Dot(relativePosition, relativeVelocity) / relativeVelocity.sqrMagnitude,
                        0f, Horizon) : 0f;
                float gap = state.Radius + car.Radius + clearance;
                if ((relativePosition + relativeVelocity * time).sqrMagnitude < gap * gap)
                    return;
            }

            float score = velocity.y * 0.25f - (velocity - preferred).sqrMagnitude;
            if (score > bestScore)
            {
                best = command;
                bestScore = score;
            }
        }

        internal static Vector2 ObservedVelocity(TrafficNavigation state, TrafficNeighborObservation car)
        {
            return car.HasVelocity ? Vector2.ClampMagnitude(car.Velocity, state.VehicleSpeedLimit)
                : car.Heading.normalized * state.VehicleSpeedLimit;
        }

        internal static List<TrafficNeighborObservation> InferredNeighbors(TrafficNavigation state,
            TrafficNavigation hypothesis, IReadOnlyList<TrafficNeighborObservation> neighbors, int excluded)
        {
            float sign = Vector3.Dot(state.Forward, hypothesis.Forward) >= 0f ? 1f : -1f;
            var result = new List<TrafficNeighborObservation>
            {
                new(hypothesis.Project(state.ToWorld(state.Position)), Vector2.up * sign,
                    state.Velocity * sign, true, state.Radius)
            };
            for (int i = 0; i < neighbors.Count; i++)
            {
                if (i == excluded)
                    continue;
                TrafficNeighborObservation car = neighbors[i];
                result.Add(new TrafficNeighborObservation(hypothesis.Project(state.ToWorld(car.Position)),
                    car.Heading * sign, car.Velocity * sign, car.HasVelocity, car.Radius));
            }
            return result;
        }
    }
}
