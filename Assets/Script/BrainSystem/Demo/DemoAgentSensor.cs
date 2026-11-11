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
    }
}