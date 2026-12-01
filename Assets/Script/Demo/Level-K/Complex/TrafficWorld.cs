using UnityEngine;

namespace LevelKTraffic
{
    internal readonly struct TrafficLane
    {
        internal readonly Rect Area;
        internal readonly int Direction;

        internal TrafficLane(Rect area, int direction)
        {
            Area = area;
            Direction = direction;
        }

        internal float Center => Area.center.x;
        internal float End => Direction > 0 ? Area.yMax : Area.yMin;
    }

    internal struct TrafficState
    {
        internal Vector2 Position;
        internal float Speed;
        internal float SideSpeed;
        internal float Cruise;
        internal Vector2 HalfSize;
        internal int Home;
        internal int Id;
        internal int PassTarget;
        internal float ClearAfter;
        internal TrafficManeuver Maneuver;
        internal bool Active;
    }

    internal sealed class TrafficWorld
    {
        internal const float SideSpeed = 3f;
        internal const float Margin = 0.25f;
        internal readonly TrafficLane[] Lanes;
        internal readonly Rect[] Obstacles;
        internal readonly TrafficState[] Vehicles;

        internal TrafficWorld(TrafficLane[] lanes, Rect[] obstacles, TrafficState[] vehicles)
        {
            Lanes = lanes;
            Obstacles = obstacles;
            Vehicles = vehicles;
        }

        internal TrafficWorld Copy() => new TrafficWorld(Lanes, Obstacles, (TrafficState[])Vehicles.Clone());

        internal Vector2 Advance(TrafficState vehicle, TrafficAction action, float dt)
        {
            return new Vector2(Mathf.MoveTowards(vehicle.Position.x, action.TargetSide, SideSpeed * dt),
                vehicle.Position.y + Lanes[vehicle.Home].Direction * action.Speed * dt);
        }

        internal bool IsBorrowing(TrafficState vehicle)
        {
            return vehicle.Maneuver == TrafficManeuver.Pass || vehicle.Maneuver == TrafficManeuver.AvoidObstacle ||
                (vehicle.Maneuver == TrafficManeuver.Return &&
                 Mathf.Abs(vehicle.Position.x - Lanes[vehicle.Home].Center) > 0.05f);
        }

        internal void RecordAction(ref TrafficState state, TrafficAction action)
        {
            state.Maneuver = action.Maneuver;
            state.PassTarget = action.PassTarget;
            state.ClearAfter = action.ClearAfter;
        }

        internal bool ClearOfObstacles(Vector2 from, Vector2 to, Vector2 halfSize)
        {
            foreach (Rect obstacle in Obstacles)
                if (Sweeps(from, to, obstacle, halfSize))
                    return false;
            return true;
        }

        internal static bool Sweeps(Vector2 from, Vector2 to, Rect area, Vector2 padding)
        {
            float enter = 0f;
            float exit = 1f;
            return Clip(from.x, to.x - from.x, area.xMin - padding.x, area.xMax + padding.x, ref enter, ref exit) &&
                Clip(from.y, to.y - from.y, area.yMin - padding.y, area.yMax + padding.y, ref enter, ref exit);
        }

        private static bool Clip(float start, float delta, float min, float max, ref float enter, ref float exit)
        {
            if (Mathf.Abs(delta) < 0.0001f)
                return start >= min && start <= max;

            float a = (min - start) / delta;
            float b = (max - start) / delta;
            enter = Mathf.Max(enter, Mathf.Min(a, b));
            exit = Mathf.Min(exit, Mathf.Max(a, b));
            return enter <= exit;
        }
    }
}
