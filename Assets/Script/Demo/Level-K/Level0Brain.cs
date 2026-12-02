using System;
using BrainFrameWork;
using UnityEngine;

namespace Traffic.LevelK
{
    [Serializable]
    public sealed class TrafficBrainL0 : Brain<BrainContext, TrafficCommand>
    {
        [SerializeField, Min(0.1f)] private float speed = 5f;
        [SerializeField, Min(0.5f)] private float rowSpacing = 2f;
        [SerializeField, Min(0.1f)] private float columnSpacing = 0.5f;

        public override TrafficCommand Evaluate(BrainContext context)
        {
            return Decide(context.Read(TrafficQueries.Navigation), speed,
                rowSpacing, columnSpacing);
        }

        public static TrafficCommand Decide(TrafficNavigation state, float speed,
            float rowSpacing, float columnSpacing)
        {
            TrafficRoute route = state.Route;
            int waypoint = state.Waypoint;
            if (!RemainingRouteIsClear(state, route, waypoint))
            {
                Debug.Log("Obstruction detected, replanning route.");
                route = TrafficPathPlanner.Plan(state, rowSpacing, columnSpacing);
                waypoint = 0;
            }

            var command = new TrafficCommand
            {
                Position = state.ToWorld(state.Position), Forward = state.Heading,
                Route = route, Waypoint = waypoint
            };
            if (route == null || waypoint >= route.Count || speed <= 0f)
                return command;

            float step = speed * state.DeltaTime;
            if (!BorrowingIsClear(state, route, waypoint, step))
                return command;

            Vector2 target = route[waypoint];
            Vector2 next = Vector2.MoveTowards(state.Position, target, step);
            if (!TrafficPathPlanner.IsClear(state, state.Road, state.Position, next,
                    state.DeltaTime, true))
                return command;

            command.Position = state.ToWorld(next);
            Vector3 movement = command.Position - state.ToWorld(state.Position);
            if (movement.sqrMagnitude > 0.000001f)
                command.Forward = movement.normalized;
            if (next == target)
                command.Waypoint++;
            return command;
        }

        private static bool RemainingRouteIsClear(TrafficNavigation state,
            TrafficRoute route, int waypoint)
        {
            if (route == null || waypoint >= route.Count)
                return false;

            Vector2 from = state.Position;
            for (int i = waypoint; i < route.Count; i++)
            {
                if (!TrafficPathPlanner.IsClear(state, state.Road, from, route[i], 0f, false))
                    return false;
                from = route[i];
            }
            return true;
        }

        private static bool BorrowingIsClear(TrafficNavigation state, TrafficRoute route,
            int waypoint, float step)
        {
            Vector2 from = state.Position;
            float elapsed = 0f;
            for (int i = waypoint; i < route.Count; i++)
            {
                Vector2 to = route[i];
                bool borrows = !TrafficPathPlanner.FitsLane(state.OriginalLane, from.x, state.Radius) ||
                    !TrafficPathPlanner.FitsLane(state.OriginalLane, to.x, state.Radius);
                if (borrows)
                {
                    if (state.ObservedArea.xMin > state.Road.xMin ||
                        state.ObservedArea.xMax < state.Road.xMax)
                        return false;

                    elapsed += Mathf.Ceil(Vector2.Distance(from, to) / step) * state.DeltaTime;
                    float reach = state.Radius + state.VehicleSpeedLimit * elapsed;
                    if (!TrafficPathPlanner.IsObserved(state, from, to, reach) ||
                        !TrafficPathPlanner.IsClear(state, state.Road, from, to, elapsed, true))
                        return false;
                }
                else if (i == waypoint)
                {
                    return true;
                }
                else
                {
                    break;
                }
                from = to;
            }
            return true;
        }
    }
}
