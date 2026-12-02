using System;
using System.Collections.Generic;
using BrainFrameWork;
using UnityEngine;

namespace Traffic
{
    public readonly struct TrafficMotion
    {
        public Vector3 CenterlinePoint { get; }
        public Vector3 Forward { get; }
        public float ForwardStepLimit { get; }
        public float DeltaTime { get; }

        public TrafficMotion(Vector3 centerlinePoint, Vector3 forward,
            float forwardStepLimit, float deltaTime)
        {
            CenterlinePoint = centerlinePoint;
            Forward = forward;
            ForwardStepLimit = forwardStepLimit;
            DeltaTime = deltaTime;
        }
    }

    public static class TrafficQueries
    {
        public static readonly WorldQuery<float> LevelSample = new("traffic.level-sample");
        public static readonly WorldQuery<TrafficMotion> Motion = new("traffic.motion");
        public static readonly WorldQuery<TrafficNavigation> Navigation = new("traffic.navigation");
        public static readonly WorldQuery<IReadOnlyList<TrafficNeighborObservation>> Neighbors =
            new("traffic.neighbors");
    }

    public class TrafficSnapshot : IWorldSnapshot
    {
        private readonly float levelSample;
        private readonly TrafficMotion motion;
        private readonly TrafficNavigation navigation;
        private readonly IReadOnlyList<TrafficNeighborObservation> neighbors;

        public string Id { get; }

        public TrafficSnapshot(string id, float levelSample, TrafficMotion motion,
            TrafficNavigation navigation, List<TrafficNeighborObservation> neighbors = null)
        {
            Id = id;
            this.levelSample = levelSample;
            this.motion = motion;
            this.navigation = navigation;
            this.neighbors = neighbors == null ? Array.Empty<TrafficNeighborObservation>() :
                new List<TrafficNeighborObservation>(neighbors).AsReadOnly();
        }

        public T Read<T>(WorldQuery<T> query)
        {
            if (ReferenceEquals(query, TrafficQueries.LevelSample))
                return (T)(object)levelSample;

            if (ReferenceEquals(query, TrafficQueries.Motion))
                return (T)(object)motion;

            if (ReferenceEquals(query, TrafficQueries.Navigation))
                return (T)(object)navigation;

            if (ReferenceEquals(query, TrafficQueries.Neighbors))
                return (T)(object)neighbors;

            throw new ArgumentException($"Unknown traffic query '{query.Id}'.", nameof(query));
        }
    }
}
