using System;
using System.Collections.Generic;
using BrainSystem.Input;
using BrainSystem.Input.RuleBased;
using UnityEngine;

namespace BrainSystem.Runtime
{
    public enum BrainSelectorMode { SingleBrain, RuleBased }

    [Serializable]
    public sealed class BrainSelectionRule
    {
        public ConditionNode condition = new ConditionNode();
        public BrainBehaviour brain;
        [Min(0f)] public float duration = 1f;
    }

    [Serializable]
    public sealed class BrainSelectorSettings
    {
        public BrainSelectorMode mode;
        public List<BrainSelectionRule> rules = new List<BrainSelectionRule>();
    }

    // One runner per component instance; every runner receives the SAME context instance.
    public sealed class BrainSelectorRunner : IBrainRunner
    {
        private readonly BrainContext context;
        private readonly BrainSelectorMode mode;
        private readonly Dictionary<BrainBehaviour, IBrainRunner> runners = new Dictionary<BrainBehaviour, IBrainRunner>();
        private readonly List<BrainSelectionRule> rules = new List<BrainSelectionRule>();
        private readonly List<StateDefinition> definitions = new List<StateDefinition>();
        public BrainBehaviour ActiveBrain { get; private set; }
        public IBrainRunner ActiveRunner => ActiveBrain == null ? null : runners[ActiveBrain];
        public float HoldRemaining { get; private set; }

        public BrainSelectorRunner(BrainAgent agent, BrainContext context)
        {
            this.context = context ?? throw new ArgumentNullException(nameof(context));
            if (agent.selector == null) throw new InvalidOperationException("Selector settings are required.");
            mode = agent.selector.mode;
            if (mode != BrainSelectorMode.SingleBrain && mode != BrainSelectorMode.RuleBased)
                throw new InvalidOperationException("Unsupported selector mode.");
            foreach (var brain in agent.brains)
            {
                if (brain == null || brain.gameObject != agent.gameObject)
                    throw new InvalidOperationException("Every brain must be a component on this agent's GameObject.");
                if (runners.ContainsKey(brain)) throw new InvalidOperationException("The brain list contains a duplicate component reference.");
                runners.Add(brain, brain.CreateRunner(context)
                    ?? throw new InvalidOperationException($"Brain '{brain.brainName}' returned no runner."));
            }
            if (runners.Count == 0) throw new InvalidOperationException("Add at least one brain.");
            if (mode == BrainSelectorMode.SingleBrain)
            {
                if (agent.brain == null || !runners.ContainsKey(agent.brain))
                    throw new InvalidOperationException("Choose a single brain from the brain list.");
                ActiveBrain = agent.brain;
                return;
            }
            foreach (var rule in agent.selector.rules)
            {
                if (rule?.condition == null) throw new InvalidOperationException("Selector rule needs a condition.");
                if (rule.brain == null || !runners.ContainsKey(rule.brain))
                    throw new InvalidOperationException("Selector rule must reference a brain from the brain list.");
                if (float.IsNaN(rule.duration) || float.IsInfinity(rule.duration) || rule.duration < 0f)
                    throw new InvalidOperationException("Brain duration must be finite and non-negative.");
                var condition = new ConditionNode { stateName = rule.condition.stateName,
                    op = rule.condition.op, comparingValue = rule.condition.comparingValue };
                var definition = context.StateSchema.FindStateByName(condition.stateName);
                condition.Validate(definition);
                rules.Add(new BrainSelectionRule { condition = condition, brain = rule.brain, duration = rule.duration });
                definitions.Add(definition);
            }
        }

        public void Tick(float deltaTime)
        {
            if (mode == BrainSelectorMode.RuleBased)
            {
                HoldRemaining = Math.Max(0f, HoldRemaining - deltaTime);
                if (HoldRemaining <= 0f)
                {
                    context.RefreshState();
                    ActiveBrain = null;
                    for (int i = rules.Count - 1; i >= 0; i--)
                    {
                        if (!rules[i].condition.Evaluate(context.State, definitions[i])) continue;
                        ActiveBrain = rules[i].brain;
                        HoldRemaining = rules[i].duration;
                        break;
                    }
                }
            }
            ActiveRunner?.Tick(deltaTime);
        }
    }
}