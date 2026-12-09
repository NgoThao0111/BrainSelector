using System;
using BrainFrameWork;
using UnityEngine;

namespace TwoWayTraffic
{
    [Serializable]
    public sealed class RuleBasedBrain : Brain<BrainContext, Vector3>
    {
        public override Vector3 Evaluate(BrainContext context)
        {
            Vector3 position = context.Read(TrafficSnapshot.Position);
            Vector3 heading = (context.Read(TrafficSnapshot.Destination) - position).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, heading);
            float speed = context.Read(TrafficSnapshot.Speed);
            float radius = context.Read(TrafficSnapshot.Radius);
            float aheadGap = float.PositiveInfinity;
            bool oncoming = false, rightBlocked = false;
            var contacts = context.Read(TrafficSnapshot.Contacts);
            int frontVehicle = -1;
            float nearestAhead = float.PositiveInfinity;

            for (int i = 0; i < contacts.Count; i++)
            {
                var contact = contacts[i];
                Vector3 offset = contact.Position - position;
                float ahead = Vector3.Dot(offset, heading);
                float lateral = Vector3.Dot(offset, right);
                float clearance = radius + contact.Radius;
                if (ahead < -clearance) continue;

                float rightLaneOffset = 2f * radius;
                if (ahead < clearance + 4f && Mathf.Abs(lateral - rightLaneOffset) < clearance)
                    rightBlocked = true;

                if (ahead <= 0f || Mathf.Abs(lateral) >= clearance) continue;
                if (contact.IsVehicle && Vector3.Dot(contact.Velocity, heading) < -0.5f)
                    oncoming |= ahead - clearance < 7f;
                else
                {
                    aheadGap = Mathf.Min(aheadGap, ahead - clearance);
                    // if (ahead < nearestAhead)
                    // {
                    //     nearestAhead = ahead;
                    //     frontVehicle = contact.IsVehicle ? i : -1;
                    // }
                }
            }

            // Gặp xe ngược chiều thì giảm tốc và né phải nếu vùng bên phải trống.
            if (oncoming)
                return rightBlocked ? Vector3.zero : (heading + right).normalized * (speed * 0.4f);

            // // Chỉ vượt xe phía trước khi xe đó chậm hơn và đã ở gần.
            // if (frontVehicle >= 0 && aheadGap < 2f * radius &&
            //     Vector3.Dot(contacts[frontVehicle].Velocity, heading) < speed - 0.5f)
            // {
            //     var front = contacts[frontVehicle];
            //     float sideOffset = radius + front.Radius + 0.25f;
            //     bool leftFree = true;
            //     bool rightFree = true;

            //     for (int i = 0; i < contacts.Count; i++)
            //     {
            //         if (i == frontVehicle) continue;
            //         var contact = contacts[i];
            //         Vector3 offset = contact.Position - position;
            //         float ahead = Vector3.Dot(offset, heading);
            //         float lateral = Vector3.Dot(offset, right);
            //         float clearance = radius + contact.Radius + 0.25f;

            //         // Kiểm tra cả phía sau và phía trước xe định vượt.
            //         if (ahead < -clearance || ahead > nearestAhead + clearance + 2f * radius)
            //             continue;

            //         if (Mathf.Abs(lateral + sideOffset) < clearance) leftFree = false;
            //         if (Mathf.Abs(lateral - sideOffset) < clearance) rightFree = false;
            //     }

            //     // Ưu tiên vượt trái; nếu không đủ chỗ thì thử bên phải.
            //     if (leftFree) return (heading - right).normalized * (speed * 0.6f);
            //     if (rightFree) return (heading + right).normalized * (speed * 0.6f);
            // }

            // Đường phía trước trống: đi ở tốc độ tối đa.
            if (float.IsPositiveInfinity(aheadGap))
            {
                return heading * speed;
            }

            // Giữ khoảng cách với xe trước hoặc vật cản nằm trên hướng tới đích.
            return heading * Mathf.Min(speed, Mathf.Max(0f, (aheadGap - 0.5f) / 1.2f));
        }
    }
}
