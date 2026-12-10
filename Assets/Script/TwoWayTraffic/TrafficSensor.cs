using System;
using System.Collections.Generic;
using UnityEngine;

namespace TwoWayTraffic
{
    [Serializable]
    public sealed class TrafficSensor
    {
        [SerializeField] private LayerMask vehicleLayers;
        [SerializeField] private LayerMask obstacleLayers;
        [SerializeField, Min(0f)] private float forwardRange = 8f;
        [SerializeField, Range(0f, 360f)] private float fanAngle = 120f;
        [SerializeField, Min(0f)] private float surroundRange = 2f;

        public List<TrafficContact> Scan(Rigidbody body, Vector3 forward, bool resolveVehicles = false)
        {
            var contacts = new List<TrafficContact>();
            var vehicleIndices = new Dictionary<Rigidbody, int>();

            // Một truy vấn vật lý, sau đó lọc vùng gần 360 độ hoặc vùng quạt phía trước.
            var hits = Physics.OverlapSphere(body.position, Mathf.Max(forwardRange, surroundRange),
                vehicleLayers | obstacleLayers, QueryTriggerInteraction.Collide);

            foreach (var hit in hits)
            {
                Rigidbody other = hit.attachedRigidbody;
                if (other == body || hit.transform.IsChildOf(body.transform))
                    continue;

                Bounds bounds = hit.bounds;
                Vector3 offset = TrafficSnapshot.Flat(bounds.center - body.position);
                float radius = TrafficSnapshot.Flat(bounds.extents).magnitude;
                float edgeDistance = Mathf.Max(0f, offset.magnitude - radius);
                float angularRadius = offset.magnitude <= radius ? 180f :
                    Mathf.Asin(radius / offset.magnitude) * Mathf.Rad2Deg;
                bool inFan = edgeDistance <= forwardRange &&
                    Vector3.Angle(forward, offset) <= fanAngle * 0.5f + angularRadius;
                if (edgeDistance > surroundRange && !inFan)
                    continue;

                bool isVehicle = (vehicleLayers.value & (1 << hit.gameObject.layer)) != 0;
                Vector3 velocity = other ? TrafficSnapshot.Flat(other.linearVelocity) : Vector3.zero;
                Vector3 position = TrafficSnapshot.Flat(bounds.center);

                // Các collider gắn chung Rigidbody của xe được gộp để Boid chỉ tính xe đó một lần.
                if (isVehicle && other && vehicleIndices.TryGetValue(other, out int index))
                {
                    var previous = contacts[index];
                    float combinedRadius = Mathf.Max(previous.Radius,
                        Vector3.Distance(previous.Position, position) + radius);
                    contacts[index] = new TrafficContact(previous.Position, velocity, combinedRadius, true, previous.Vehicle);
                    continue;
                }

                if (isVehicle && other)
                    vehicleIndices.Add(other, contacts.Count);
                var vehicle = resolveVehicles && isVehicle && other ? other.GetComponent<TrafficVehicle>() : null;
                contacts.Add(new TrafficContact(position, velocity, radius, isVehicle, vehicle));
            }

            return contacts;
        }
    }
}
