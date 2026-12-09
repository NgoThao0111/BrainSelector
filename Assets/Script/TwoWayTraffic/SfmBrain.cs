using System;
using BrainFrameWork;
using UnityEngine;

namespace TwoWayTraffic
{
    [Serializable]
    public sealed class SfmBrain : Brain<BrainContext, Vector3>
    {
        public override Vector3 Evaluate(BrainContext context)
        {
            Vector3 position = context.Read(TrafficSnapshot.Position);
            float speed = context.Read(TrafficSnapshot.Speed);
            Vector3 desired = (context.Read(TrafficSnapshot.Destination) - position).normalized * speed;
            var contacts = context.Read(TrafficSnapshot.Contacts);

            // Khi vùng quét trống, chạy ngay với vận tốc mong muốn.
            // if (contacts.Count == 0)
            //     return desired;

            // Lực tiến đưa vận tốc về vận tốc mong muốn. Lực đẩy tăng khi khoảng hở giảm.
            Vector3 velocity = context.Read(TrafficSnapshot.Velocity);
            float radius = context.Read(TrafficSnapshot.Radius);
            Vector3 acceleration = (desired - velocity) / 0.1f;
            if(contacts.Count > 0) Debug.Log("Found " + contacts.Count + " contacts");
            foreach (var contact in contacts)
            {
                Vector3 offset = position - contact.Position;
                float gap = offset.magnitude - radius - contact.Radius;
                acceleration += offset.normalized * (8f * Mathf.Exp(-Mathf.Max(-0.5f * radius, gap) / (0.5f * radius)));
            }
            return Vector3.ClampMagnitude(velocity + acceleration * Time.fixedDeltaTime, speed);
        }
    }
}
