using UnityEngine;

namespace TwoWayTraffic
{
    // Một vật thể được phát hiện, biểu diễn bằng hình tròn bao trên mặt phẳng XZ.
    public readonly struct TrafficContact
    {
        public readonly Vector3 Position;
        public readonly Vector3 Velocity;
        public readonly float Radius;
        public readonly bool IsVehicle;
        internal readonly TrafficVehicle Vehicle;

        public TrafficContact(Vector3 position, Vector3 velocity, float radius, bool isVehicle)
            : this(position, velocity, radius, isVehicle, null)
        {
        }

        internal TrafficContact(Vector3 position, Vector3 velocity, float radius, bool isVehicle, TrafficVehicle vehicle)
        {
            Position = position;
            Velocity = velocity;
            Radius = radius;
            IsVehicle = isVehicle;
            Vehicle = vehicle;
        }
    }
}
