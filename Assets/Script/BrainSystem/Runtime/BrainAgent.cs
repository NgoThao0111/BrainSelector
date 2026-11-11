using System;
using System.Collections.Generic;
using BrainSystem.Input;
using UnityEngine;

namespace BrainSystem.Runtime
{
    [DisallowMultipleComponent]
    [AddComponentMenu("AI/Brain Agent")]
    public sealed class BrainAgent : MonoBehaviour
    {
        public string agentName = "Agent";
        public MonoBehaviour sensor;
        public StateSchema stateSchema;
        public List<MethodBinding> stateBindings = new List<MethodBinding>();
        public MonoBehaviour executor;
        public ActionSchema actionSchema;
        public List<MethodBinding> actionBindings = new List<MethodBinding>();
        public BrainBehaviour brain;

        private IBrainRunner runner;
        private BrainContext context;
        public AgentState State => context?.State;
        public IBrainRunner Runner => runner;

        // Constructing a runner validates configuration without invoking sensor/executor methods.
        public IBrainRunner CreateRunner(BrainContext executionContext)
        {
            if (brain == null) throw new InvalidOperationException("Select a brain component.");
            if (brain.gameObject != gameObject)
                throw new InvalidOperationException("The selected brain must be on this agent's GameObject.");
            return brain.CreateRunner(executionContext)
                ?? throw new InvalidOperationException("The selected brain returned no runner.");
        }

        public void ValidateConfiguration() => CreateRunner(new BrainContext(this));

        private void OnEnable()
        {
            try
            {
                context = new BrainContext(this);
                runner = CreateRunner(context);
            }
            catch (Exception error) { Fail(error); }
        }
        private void Update()
        {
            try { runner?.Tick(Time.deltaTime); }
            catch (Exception error) { Fail(error); }
        }
        private void OnDisable()
        {
            runner = null;
            context = null;
        }
        private void Fail(Exception error)
        {
            Debug.LogError($"Brain '{agentName}': {error}", this);
            enabled = false;
        }
    }
}