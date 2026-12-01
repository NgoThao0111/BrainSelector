using UnityEngine;

namespace LevelKTraffic
{
    internal static class TrafficPath
    {
        // Two nodes per longitudinal station. Costs penalize borrowing and lane changes.
        internal static bool TryFindFirstWaypoint(TrafficWorld world, TrafficState vehicle, out Vector2 waypoint)
        {
            waypoint = default;
            TrafficLane home = world.Lanes[vehicle.Home];
            TrafficLane other = world.Lanes[1 - vehicle.Home];
            float remaining = (home.End - vehicle.Position.y) * home.Direction;
            float step = Mathf.Max(4f, Mathf.Abs(home.Center - other.Center) * vehicle.Cruise / TrafficWorld.SideSpeed);
            float horizon = Mathf.Min(remaining, Mathf.Max(60f, step * 4f));
            if (horizon <= 0f)
                return false;

            int stations = Mathf.CeilToInt(horizon / step);
            int count = 1 + stations * 2;
            var costs = new float[count];
            var visited = new bool[count];
            var firstLane = new int[count];
            for (int i = 1; i < count; i++)
                costs[i] = float.PositiveInfinity;

            while (true)
            {
                int best = -1;
                float bestScore = float.PositiveInfinity;
                for (int i = 0; i < count; i++)
                {
                    float score = costs[i] + horizon - DistanceAt(i);
                    if (!visited[i] && score < bestScore)
                    {
                        best = i;
                        bestScore = score;
                    }
                }

                if (best < 0)
                    return false;

                int station = (best + 1) / 2;
                int lane = best == 0 ? 0 : (best - 1) % 2;
                if (station == stations)
                {
                    if (lane == 0)
                    {
                        waypoint = PointAt(1 + firstLane[best]);
                        return true;
                    }
                    visited[best] = true;
                    continue;
                }

                visited[best] = true;
                for (int nextLane = 0; nextLane < 2; nextLane++)
                {
                    int next = 1 + station * 2 + nextLane;
                    Vector2 from = PointAt(best);
                    Vector2 to = PointAt(next);
                    float distance = Vector2.Distance(from, to);
                    float cost = costs[best] + distance + (lane == nextLane ? 0f : 1f) +
                        (nextLane == 1 ? 1f : 0f);
                    if (cost >= costs[next] || !world.ClearOfObstacles(from, to, vehicle.HalfSize))
                        continue;

                    costs[next] = cost;
                    firstLane[next] = best == 0 ? nextLane : firstLane[best];
                }
            }

            float DistanceAt(int node) => Mathf.Min(horizon, ((node + 1) / 2) * step);

            Vector2 PointAt(int node)
            {
                if (node == 0)
                    return vehicle.Position;
                float side = (node - 1) % 2 == 0 ? home.Center : other.Center;
                return new Vector2(side, vehicle.Position.y + home.Direction * DistanceAt(node));
            }
        }
    }
}
