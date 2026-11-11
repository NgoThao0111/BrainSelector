using System;
using UnityEngine;
using UnityEngine.Scripting;

namespace BrainSystem.Demo
{
    // Commands affect the model directly. No dependency on brain, sensor or state schema.
    [Preserve]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public sealed class DemoAgentExecutor : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float initialSpeed = 0f;
        private Rigidbody model;
        private float acceleration;

        private void Awake()
        {
            model = GetComponent<Rigidbody>();
            if (model.isKinematic) throw new InvalidOperationException("DemoAgentExecutor requires a non-kinematic Rigidbody.");
            model.linearVelocity = transform.forward * initialSpeed;
        }

        private void FixedUpdate()
        {
            float speed = Mathf.Max(0f, Vector3.Dot(model.linearVelocity, transform.forward)
                + acceleration * Time.fixedDeltaTime);
            model.linearVelocity = transform.forward * speed;
        }

        // Sets continuous acceleration in units/second squared until another command changes it.
        [Preserve]
        public void Accelerate(float acceleration) => this.acceleration = acceleration;

        [Preserve]
        public void Stop()
        {
            acceleration = 0f;
            model.linearVelocity = Vector3.zero;
            model.angularVelocity = Vector3.zero;
        }
    }
}