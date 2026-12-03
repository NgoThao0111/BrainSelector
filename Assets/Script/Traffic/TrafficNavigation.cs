using System.Collections.Generic;
using UnityEngine;

namespace Traffic
{
    public readonly struct TrafficBlock
    {
        public Rect Area { get; }
        public float MaxSpeed { get; }

        public TrafficBlock(Rect area, float maxSpeed)
        {
            Area = area;
            MaxSpeed = maxSpeed;
        }
    }

    public sealed class TrafficRoute
    {
        private readonly Vector2[] points;

        public TrafficRoute(List<Vector2> points) => this.points = points.ToArray();
        public int Count => points.Length;
        public Vector2 this[int index] => points[index];
    }

    public sealed class TrafficNavigation
    {
        public Vector3 Origin { get; }
        public Vector3 Forward { get; }
        public Vector3 Right => Vector3.Cross(Vector3.up, Forward);
        public Vector2 Position { get; }
        public Vector3 Heading { get; }
        public Rect OriginalLane { get; }
        public Rect Road { get; }
        public float Radius { get; }
        public float DeltaTime { get; }
        public IReadOnlyList<TrafficBlock> Blocks { get; }
        public TrafficRoute Route { get; }
        public int Waypoint { get; }

        public TrafficNavigation(Vector3 origin, Vector3 forward, Vector2 position,
            Vector3 heading, Rect originalLane, Rect road, float radius, float deltaTime,
            List<TrafficBlock> blocks, TrafficRoute route, int waypoint)
        {
            Origin = origin;
            Forward = forward;
            Position = position;
            Heading = heading;
            OriginalLane = originalLane;
            Road = road;
            Radius = radius;
            DeltaTime = deltaTime;
            Blocks = new List<TrafficBlock>(blocks).AsReadOnly();
            Route = route;
            Waypoint = waypoint;
        }

        public Vector3 ToWorld(Vector2 p) => Origin + Right * p.x + Forward * p.y;
    }
    
}