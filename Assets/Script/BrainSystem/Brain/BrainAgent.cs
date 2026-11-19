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
        public List<BrainBehaviour> brains = new List<BrainBehaviour>();
        public BrainSelectorSettings selector = new BrainSelectorSettings();
        [SerializeField, HideInInspector] private bool brainListInitialized;

        private BrainSelectorRunner runner;
        private BrainContext context;
        public AgentState State => context?.State;
        public IBrainRunner Runner => runner?.ActiveRunner;
        public BrainBehaviour ActiveBrain => runner?.ActiveBrain;
        public float BrainHoldRemaining => runner?.HoldRemaining ?? 0f;

        // Constructing a runner validates configuration without invoking sensor/executor methods.
        public IBrainRunner CreateRunner(BrainContext executionContext)
        {
            return new BrainSelectorRunner(this, executionContext);
        }

        public void ValidateConfiguration() => CreateRunner(new BrainContext(this));

        private void OnEnable()
        {
            try
            {
                context = new BrainContext(this);
                runner = (BrainSelectorRunner)CreateRunner(context);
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
        private void OnValidate()
        {
            // Migrate the former single brain reference into the new list.
            if (brainListInitialized) return;
            if (brain != null && brains.Count == 0) brains.Add(brain);
            brainListInitialized = true;
        }

        private void Fail(Exception error)
        {
            Debug.LogError($"Brain '{agentName}': {error}", this);
            enabled = false;
        }
    }
}
