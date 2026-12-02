using System.Collections.Generic;
using UnityEngine;

namespace Traffic
{
    public static class TrafficPathPlanner
    {
        private sealed class Node
        {
            public int Row;
            public Vector2 Point;
            public float Cost;
            public float Score;
            public Node Parent;
        }

        public static bool FitsLane(Rect lane, float x, float radius)
        {
            return x >= lane.xMin + radius && x <= lane.xMax - radius;
        }

        public static TrafficRoute Plan(TrafficNavigation state, float rowSpacing,
            float columnSpacing)
        {
            if (FitsLane(state.OriginalLane, state.Position.x, state.Radius))
            {
                TrafficRoute local = Search(state, state.OriginalLane, rowSpacing, columnSpacing);
                if (local != null)
                    return local;
            }

            TrafficRoute bypass = Search(state, state.Road, rowSpacing, columnSpacing);
            return bypass ?? ApproachVisibleObstacle(state);
        }

        private static TrafficRoute ApproachVisibleObstacle(TrafficNavigation state)
        {
            Vector2 from = state.Position;
            if (!FitsLane(state.OriginalLane, from.x, state.Radius))
                return null;

            float near = from.y;
            float far = Mathf.Min(state.OriginalLane.yMax, state.ObservedArea.yMax - state.Radius);
            if (far <= near)
                return null;

            // Leave room for a future lane change if the obstacle has no visible exit yet.
            for (int i = 0; i < 12; i++)
            {
                float middle = (near + far) * 0.5f;
                if (IsClear(state, state.OriginalLane, from, new Vector2(from.x, middle), 0f, false))
                    near = middle;
                else
                    far = middle;
            }

            float stopY = near - (state.Road.width + state.Radius);
            return stopY > from.y + 0.01f
                ? new TrafficRoute(new List<Vector2> { new Vector2(from.x, stopY) }) : null;
        }

        private static TrafficRoute Search(TrafficNavigation state, Rect area,
            float rowSpacing, float columnSpacing)
        {
            float minX = area.xMin + state.Radius;
            float maxX = area.xMax - state.Radius;
            float goalY = Mathf.Min(state.OriginalLane.yMax, state.ObservedArea.yMax - state.Radius);
            float distance = goalY - state.Position.y;
            if (minX > 0f || maxX < 0f || distance <= 0f)
                return null;

            var columns = new List<float> { 0f };
            for (float x = columnSpacing; x <= maxX; x += columnSpacing)
                columns.Add(x);
            for (float x = -columnSpacing; x >= minX; x -= columnSpacing)
                columns.Add(x);

            int rows = Mathf.Max(1, Mathf.FloorToInt(distance / rowSpacing));
            float rowLength = distance / rows;
            var goal = new Vector2(0f, goalY);
            var best = new Node[rows + 1, columns.Count];
            var open = new List<Node>
            {
                new Node { Point = state.Position, Score = Vector2.Distance(state.Position, goal) }
            };

            while (open.Count > 0)
            {
                int selected = 0;
                for (int i = 1; i < open.Count; i++)
                {
                    if (open[i].Score < open[selected].Score)
                        selected = i;
                }

                Node current = open[selected];
                open.RemoveAt(selected);
                if (current.Row == rows)
                {
                    var points = new List<Vector2>();
                    for (Node node = current; node.Parent != null; node = node.Parent)
                        points.Add(node.Point);
                    points.Reverse();
                    return new TrafficRoute(points);
                }

                int row = current.Row + 1;
                int columnCount = row == rows ? 1 : columns.Count;
                for (int column = 0; column < columnCount; column++)
                {
                    var next = new Vector2(columns[column],
                        row == rows ? goal.y : state.Position.y + row * rowLength);
                    if (Mathf.Abs(next.x - current.Point.x) > rowLength * 0.5f ||
                        !IsClear(state, area, current.Point, next, 0f, false))
                        continue;

                    float length = Vector2.Distance(current.Point, next);
                    float cost = current.Cost + length;
                    if (!FitsLane(state.OriginalLane, current.Point.x, state.Radius) ||
                        !FitsLane(state.OriginalLane, next.x, state.Radius))
                        cost += length;

                    Node previous = best[row, column];
                    if (previous != null && previous.Cost <= cost)
                        continue;
                    if (previous != null)
                        open.Remove(previous);

                    var candidate = new Node
                    {
                        Row = row, Point = next, Parent = current, Cost = cost,
                        Score = cost + Vector2.Distance(next, goal)
                    };
                    best[row, column] = candidate;
                    open.Add(candidate);
                }
            }

            return null;
        }

        public static bool IsClear(TrafficNavigation state, Rect area, Vector2 from,
            Vector2 to, float elapsed, bool checkVehicles)
        {
            if (!FitsLane(area, from.x, state.Radius) || !FitsLane(area, to.x, state.Radius))
                return false;

            if (!IsObserved(state, from, to, state.Radius))
                return false;

            Vector2 change = to - from;
            foreach (TrafficBlock block in state.Blocks)
            {
                if (block.MaxSpeed > 0f && !checkVehicles)
                    continue;

                float padding = state.Radius + block.MaxSpeed * elapsed;
                float low = 0f;
                float high = 1f;
                if (Clip(from.x, change.x, block.Area.xMin - padding,
                        block.Area.xMax + padding, ref low, ref high) &&
                    Clip(from.y, change.y, block.Area.yMin - padding,
                        block.Area.yMax + padding, ref low, ref high))
                    return false;
            }

            return true;
        }

        public static bool IsObserved(TrafficNavigation state, Vector2 from, Vector2 to, float padding)
        {
            Rect observed = state.ObservedArea;
            return Mathf.Min(from.x, to.x) >= observed.xMin + state.Radius &&
                Mathf.Max(from.x, to.x) <= observed.xMax - state.Radius &&
                Mathf.Min(from.y, to.y) >= observed.yMin + padding &&
                Mathf.Max(from.y, to.y) <= observed.yMax - padding;
        }

        private static bool Clip(float start, float delta, float min, float max,
            ref float low, ref float high)
        {
            if (Mathf.Abs(delta) < 0.00001f)
                return start >= min && start <= max;

            float a = (min - start) / delta;
            float b = (max - start) / delta;
            low = Mathf.Max(low, Mathf.Min(a, b));
            high = Mathf.Min(high, Mathf.Max(a, b));
            return low <= high;
        }
    }
}
