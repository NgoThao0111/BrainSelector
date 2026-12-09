using System;
using BrainFrameWork;
using UnityEngine;

namespace TwoWayTraffic
{
    [Serializable]
    public sealed class RuleBasedBrain : Brain<BrainContext, Vector3>
    {
        [SerializeField, Min(0.01f)] private float acceleration = 10000f;

        public override Vector3 Evaluate(BrainContext context)
        {
            Vector3 position = context.Read(TrafficSnapshot.Position);
            Vector3 heading = (context.Read(TrafficSnapshot.Destination) - position).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, heading);
            float speed = context.Read(TrafficSnapshot.Speed);
            float radius = context.Read(TrafficSnapshot.Radius);
            float aheadGap = float.PositiveInfinity;
            bool oncoming = false, rightBlocked = false;

            foreach (var contact in context.Read(TrafficSnapshot.Contacts))
            {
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
                    aheadGap = Mathf.Min(aheadGap, ahead - clearance);
            }

            // Gặp xe ngược chiều thì giảm tốc và né phải nếu vùng bên phải trống.
            if (oncoming)
                return rightBlocked ? Vector3.zero : (heading + right).normalized * (speed * 0.4f);

            // Đường phía trước trống: tăng tốc dần từ vận tốc hiện tại đến tốc độ tối đa.
            if (float.IsPositiveInfinity(aheadGap))
            {
                Vector3 velocity = context.Read(TrafficSnapshot.Velocity);
                float currentSpeed = Mathf.Max(0f, Vector3.Dot(velocity, heading));
                float nextSpeed = Mathf.MoveTowards(currentSpeed, speed, acceleration * Time.fixedDeltaTime);
                Debug.Log($"Current speed: {currentSpeed} Target speed: {speed}");
                //return heading * nextSpeed;
                return heading * speed;
            }

            // Giữ khoảng cách với xe trước hoặc vật cản nằm trên hướng tới đích.
            return heading * Mathf.Min(speed, Mathf.Max(0f, (aheadGap - 0.5f) / 1.2f));
        }
    }
}
