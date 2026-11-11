using System;
using System.Collections.Generic;
using BrainSystem.Input.RuleBased;
using UnityEngine;

namespace BrainSystem.Runtime.RuleBased
{
    [Serializable]
    public class BrainRule
    {
        public ConditionNode condition = new ConditionNode();
        public ThenAction command = new ThenAction();
    }

    [DisallowMultipleComponent]
    [RequireComponent(typeof(BrainAgent))]
    [AddComponentMenu("AI/Brains/Rule Based Agent")]
    public sealed class RuleBasedAgent : BrainBehaviour
    {
        [Min(0.01f)] public float checkInterval = 0.2f;
        [Tooltip("Last matching rule wins. Put higher priority rules at the bottom.")]
        public List<BrainRule> rules = new List<BrainRule>();

        public override IBrainRunner CreateRunner(BrainContext context) => new RuleBasedRunner(context, this);
    }
}