using System;
using BrainFrameWork;
using UnityEngine;

namespace TwoWayTraffic
{
    [Serializable]
    public sealed class BoidBrain : Brain<BrainContext, Vector3>
    {
        public override Vector3 Evaluate(BrainContext context)
        {
            Vector3 position = context.Read(TrafficSnapshot.Position);
            Vector3 goal = (context.Read(TrafficSnapshot.Destination) - position).normalized;
            float speed = context.Read(TrafficSnapshot.Speed);
            float radius = context.Read(TrafficSnapshot.Radius);
            Vector3 separation = Vector3.zero, alignment = Vector3.zero, cohesion = Vector3.zero;
            int count = 0;

            foreach (var contact in context.Read(TrafficSnapshot.Contacts))
            {
                if (!contact.IsVehicle) continue;

                Vector3 offset = contact.Position - position;
                float gap = Mathf.Max(0.25f, offset.magnitude - radius - contact.Radius);
                separation -= offset.normalized / gap;
                alignment += contact.Velocity;
                cohesion += offset;
                count++;
            }

            // Hút nhẹ về nhóm, đi cùng chiều và giữ khoảng cách, vẫn ưu tiên đích.
            Vector3 direction = goal;
            if (count > 0)
                direction += (0.5f * radius) * separation + 0.35f * alignment.normalized + 0.2f * cohesion.normalized;

            return direction.normalized * speed;
        }
    }
}
