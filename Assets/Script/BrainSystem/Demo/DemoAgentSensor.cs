using System;
using UnityEngine;
using UnityEngine.Scripting;

namespace BrainSystem.Demo
{
    [Preserve]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public sealed class DemoAgentSensor : MonoBehaviour
    {
        [SerializeField] private Transform destination;
        [Header("Obstacle Detection")]
        [SerializeField] private float sensorRange = 30f;
        [SerializeField] private LayerMask obstacleLayer = ~0;
        [SerializeField] private float raycastOriginDistance = 2f;
        [SerializeField] private float obstacleDistance = 15f;
        private Rigidbody model;

        private void Reset() => model = GetComponent<Rigidbody>();
        private void Awake()
        {
            if (model == null) model = GetComponent<Rigidbody>();
        }

        [Preserve]
        public float GetSpeed()
        {
            if (model == null) throw new InvalidOperationException("Assign Model on DemoAgentSensor.");
            return model.linearVelocity.magnitude;
        }

        [Preserve]
        public float GetDistanceToDestination()
        {
            if (model == null) throw new InvalidOperationException("Assign Model on DemoAgentSensor.");
            if (destination == null) throw new InvalidOperationException("Assign Destination on DemoAgentSensor.");
            return Vector3.Distance(model.position, destination.position);
        }

        [Preserve]
        public Boolean GetObstacleAhead()
        {
            Vector3 origin = transform.position + transform.forward * raycastOriginDistance;

            // Detect obstacles in front of the car.
            bool hitObstacle = Physics.Raycast(
                origin,
                transform.forward,
                out RaycastHit hit,
                sensorRange,
                obstacleLayer
            );

            if (hitObstacle && hit.distance <= obstacleDistance)
            {
                return true;
            }
            else
            {
                return false;
            }
        }
    }
}