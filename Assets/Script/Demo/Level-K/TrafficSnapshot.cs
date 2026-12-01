using System;
using BrainFrameWork;
using UnityEngine;

namespace LevelK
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
    }

    public class TrafficSnapshot : IWorldSnapshot
    {
        private readonly float levelSample;
        private readonly TrafficMotion motion;

        public string Id { get; }

        public TrafficSnapshot(string id, float levelSample, TrafficMotion motion)
        {
            Id = id;
            this.levelSample = levelSample;
            this.motion = motion;
        }

        public T Read<T>(WorldQuery<T> query)
        {
            if (ReferenceEquals(query, TrafficQueries.LevelSample))
                return (T)(object)levelSample;

            if (ReferenceEquals(query, TrafficQueries.Motion))
                return (T)(object)motion;

            throw new ArgumentException($"Unknown traffic query '{query.Id}'.", nameof(query));
        }
    }
}
