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
        [SerializeField] private bool debug = false;

        public override TrafficCommand Evaluate(BrainContext context)
        {
            return Decide(context.Read(TrafficQueries.Navigation), speed,
                rowSpacing, columnSpacing, debug);
        }

        public static TrafficCommand Decide(TrafficNavigation state, float speed,
            float rowSpacing, float columnSpacing, bool debug = false)
        {
            TrafficRoute route = state.Route;
            int waypoint = state.Waypoint;
            if (!RemainingRouteIsClear(state, route, waypoint))
            {
                if(debug)
                    Debug.Log($"TrafficBrainL0: Route is blocked, replanning from {state.Position}");
                route = TrafficPathPlanner.Plan(state, rowSpacing, columnSpacing);
                if(debug) {
                    Debug.Log($"Planned for {state.Position} with {rowSpacing} row spacing and {columnSpacing} column spacing");
                    if (route == null)
                    {
                        bool fitsRoad = TrafficPathPlanner.FitsLane(state.Road, state.Position.x, state.Radius);
                        bool startIsClear = TrafficPathPlanner.IsClear(state, state.Road,
                            state.Position, state.Position, 0f, false);
                        string reason = !fitsRoad ? "start is outside the usable road width"
                            : !startIsClear ? "start is inside an expanded block"
                            : "no clear grid path to the exit";
                        Debug.Log($"TrafficBrainL0: Waiting at {state.Position}: {reason}. " +
                            $"Exit Y: {state.OriginalLane.yMax:F2}, radius: {state.Radius:F2}");
                    }
                    else
                    {
                        Debug.Log($"TrafficBrainL0: New route has {route.Count} waypoints");
                    }
                }
                waypoint = 0;
            }

            var command = new TrafficCommand
            {
                Position = state.ToWorld(state.Position), Forward = state.Heading,
                Route = route, Waypoint = waypoint
            };
            if (route == null || waypoint >= route.Count || speed <= 0f) {
                if(debug) {
                    if(route == null)
                        Debug.Log($"TrafficBrainL0: No route");
                    else if(waypoint >= route.Count)
                        Debug.Log($"TrafficBrainL0: Reached end of route at {state.Position}");
                    else if(speed <= 0f)
                        Debug.Log($"TrafficBrainL0: Speed is zero");
                }
                return command;
            }

            float step = speed * state.DeltaTime;
            if (!BorrowingIsClear(state, route, waypoint, step)) {
                if(debug)
                    Debug.Log($"TrafficBrainL0: Borrowing is blocked, staying at {state.Position}");
                return command;
            }

            Vector2 target = route[waypoint];
            Vector2 next = Vector2.MoveTowards(state.Position, target, step);
            if (!TrafficPathPlanner.IsClear(state, state.Road, state.Position, next,
                    state.DeltaTime, true)) {
                if(debug)
                    Debug.Log($"TrafficBrainL0: Path to {next} is blocked, staying at {state.Position}");
                return command;
            }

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
                    elapsed += Mathf.Ceil(Vector2.Distance(from, to) / step) * state.DeltaTime;
                    if (!TrafficPathPlanner.IsClear(state, state.Road, from, to, elapsed, true))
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
