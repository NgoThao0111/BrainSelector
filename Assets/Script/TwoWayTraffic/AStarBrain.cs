using System;
using System.Collections.Generic;
using BrainFrameWork;
using UnityEngine;

namespace TwoWayTraffic
{
    [Serializable]
    public sealed class AStarBrain : Brain<BrainContext, Vector3>
    {
        private const int GridRadius = 8;
        private const int Width = GridRadius * 2 + 1;

        public override Vector3 Evaluate(BrainContext context)
        {
            Vector3 start = context.Read(TrafficSnapshot.Position);
            Vector3 goal = context.Read(TrafficSnapshot.Destination);
            float radius = context.Read(TrafficSnapshot.Radius);
            float speed = context.Read(TrafficSnapshot.Speed);
            var contacts = context.Read(TrafficSnapshot.Contacts);

            float cellSize = radius * 0.5f;
            // Đích cục bộ giữ chi phí tìm đường có giới hạn khi đích thật ở xa.
            Vector3 localGoal = start + Vector3.ClampMagnitude(goal - start, GridRadius * cellSize);
            if (IsClear(start, localGoal, radius, contacts))
                return (localGoal - start).normalized * speed;

            int center = GridRadius * Width + GridRadius;
            var open = new List<int> { center };
            var closed = new bool[Width * Width];
            var cost = new float[Width * Width];
            var firstStep = new int[Width * Width];
            for (int i = 0; i < cost.Length; i++)
                cost[i] = float.PositiveInfinity;
            cost[center] = 0f;
            firstStep[center] = center;

            Vector3 Point(int index) => start + cellSize *
                new Vector3(index % Width - GridRadius, 0f, index / Width - GridRadius);

            int best = center;
            float bestDistance = Vector3.Distance(start, localGoal);
            while (open.Count > 0)
            {
                // A* ưu tiên tổng chi phí đã đi và khoảng cách còn lại đến đích.
                int slot = 0;
                float score = float.PositiveInfinity;
                for (int i = 0; i < open.Count; i++)
                {
                    float candidate = cost[open[i]] + Vector3.Distance(Point(open[i]), localGoal);
                    if (candidate >= score) continue;
                    score = candidate;
                    slot = i;
                }

                int current = open[slot];
                open.RemoveAt(slot);
                closed[current] = true;
                Vector3 point = Point(current);
                float distance = Vector3.Distance(point, localGoal);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = current;
                }

                if (current != center && IsClear(point, localGoal, radius, contacts))
                {
                    best = current;
                    break;
                }

                int x = current % Width;
                int z = current / Width;
                for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dz == 0) continue;
                    int nx = x + dx, nz = z + dz;
                    if (nx < 0 || nx >= Width || nz < 0 || nz >= Width) continue;
                    int next = nz * Width + nx;
                    if (closed[next]) continue;

                    Vector3 nextPoint = Point(next);
                    float nextCost = cost[current] + Vector3.Distance(point, nextPoint);
                    if (nextCost >= cost[next] || !IsClear(point, nextPoint, radius, contacts)) continue;

                    if (float.IsPositiveInfinity(cost[next])) open.Add(next);
                    cost[next] = nextCost;
                    firstStep[next] = current == center ? next : firstStep[current];
                }
            }

            // Nếu chưa tới được đích cục bộ, đi về ô tới được gần đích nhất.
            return (Point(firstStep[best]) - start).normalized * speed;
        }

        private static bool IsClear(Vector3 from, Vector3 to, float radius,
            IReadOnlyList<TrafficContact> contacts)
        {
            Vector3 segment = to - from;
            float lengthSquared = segment.sqrMagnitude;
            if (lengthSquared < 0.0001f) return true;

            // Kiểm tra cả cạnh, kể cả cạnh chéo, để không cắt qua vật cản.
            foreach (var contact in contacts)
            {
                Vector3 offset = contact.Position - from;
                float clearance = radius + contact.Radius;
                float projection = Vector3.Dot(offset, segment);
                // Cho phép xe thoát ra ngoài nếu đang nằm trong vòng bao.
                if (offset.sqrMagnitude < clearance * clearance && projection <= 0f) continue;
                float t = Mathf.Clamp01(projection / lengthSquared);
                if ((offset - segment * t).sqrMagnitude < clearance * clearance) return false;
            }
            return true;
        }
    }
}
