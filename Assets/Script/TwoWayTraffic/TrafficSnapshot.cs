using System;
using System.Collections.Generic;
using BrainFrameWork;
using UnityEngine;

namespace TwoWayTraffic
{
    // Chỉ giữ giá trị đã chụp, để brain không cần đọc Transform hoặc Physics.
    public sealed class TrafficSnapshot : IWorldSnapshot
    {
        public static readonly WorldQuery<Vector3> Position = new("traffic.position");
        public static readonly WorldQuery<Vector3> Forward = new("traffic.forward");
        public static readonly WorldQuery<Vector3> Velocity = new("traffic.velocity");
        public static readonly WorldQuery<Vector3> Destination = new("traffic.destination");
        public static readonly WorldQuery<float> Radius = new("traffic.radius");
        public static readonly WorldQuery<float> Speed = new("traffic.speed");
        public static readonly WorldQuery<IReadOnlyList<TrafficContact>> Contacts = new("traffic.contacts");

        private readonly Vector3 position, forward, velocity, destination;
        private readonly float radius, speed;
        private readonly IReadOnlyList<TrafficContact> contacts;

        public string Id { get; }

        public TrafficSnapshot(string id, Vector3 position, Vector3 forward, Vector3 velocity,
            Vector3 destination, float radius, float speed, List<TrafficContact> contacts)
        {
            Id = id;
            this.position = position;
            this.forward = forward;
            this.velocity = velocity;
            this.destination = destination;
            this.radius = radius;
            this.speed = speed;
            this.contacts = Array.AsReadOnly(contacts.ToArray());
        }

        public T Read<T>(WorldQuery<T> query)
        {
            if (ReferenceEquals(query, Position)) return (T)(object)position;
            if (ReferenceEquals(query, Forward)) return (T)(object)forward;
            if (ReferenceEquals(query, Velocity)) return (T)(object)velocity;
            if (ReferenceEquals(query, Destination)) return (T)(object)destination;
            if (ReferenceEquals(query, Radius)) return (T)(object)radius;
            if (ReferenceEquals(query, Speed)) return (T)(object)speed;
            if (ReferenceEquals(query, Contacts)) return (T)(object)contacts;
            throw new ArgumentException($"Unknown traffic query '{query.Id}'.", nameof(query));
        }

        public static Vector3 Flat(Vector3 value) => new(value.x, 0f, value.z);
    }
}
