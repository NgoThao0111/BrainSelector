using System;
using System.Collections.Generic;
using BrainSystem.Input;
using BrainSystem.Input.RuleBased;

namespace BrainSystem.Runtime.RuleBased
{
    public sealed class RuleBasedRunner : IBrainRunner
    {
        private readonly BrainContext context;
        private readonly float interval;
        private readonly List<ConditionNode> conditions = new List<ConditionNode>();
        private readonly List<StateDefinition> definitions = new List<StateDefinition>();
        private readonly List<Action> commands = new List<Action>();
        private float remaining;
        public int ActiveRuleIndex { get; private set; } = -1;

        public RuleBasedRunner(BrainContext context, RuleBasedAgent settings)
        {
            this.context = context ?? throw new ArgumentNullException(nameof(context));
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            interval = settings.checkInterval;
            if (float.IsNaN(interval) || float.IsInfinity(interval) || interval < 0.01f)
                throw new InvalidOperationException("Check interval must be finite and at least 0.01 seconds.");
            for (int i = 0; i < settings.rules.Count; i++)
            {
                try
                {
                    var rule = settings.rules[i];
                    if (rule?.condition == null) throw new InvalidOperationException("Condition is required.");
                    var condition = new ConditionNode {
                        stateName = rule.condition.stateName, op = rule.condition.op,
                        comparingValue = rule.condition.comparingValue
                    };
                    var definition = context.StateSchema.FindStateByName(condition.stateName);
                    condition.Validate(definition);
                    conditions.Add(condition);
                    definitions.Add(definition);
                    commands.Add(context.Prepare(FromSerialized(context.ActionSchema, rule.command)));
                }
                catch (Exception error) { throw new InvalidOperationException($"Rule {i + 1}: {error.Message}", error); }
            }
        }

        public void Tick(float deltaTime)
        {
            remaining -= deltaTime;
            if (remaining > 0f) return;
            remaining = interval;
            context.RefreshState();
            ActiveRuleIndex = -1;
            for (int i = conditions.Count - 1; i >= 0; i--)
            {
                if (!conditions[i].Evaluate(context.State, definitions[i])) continue;
                ActiveRuleIndex = i;
                commands[i]();
                break;
            }
        }

        private static ActionCommand FromSerialized(ActionSchema schema, ThenAction command)
        {
            if (command == null) throw new ArgumentNullException(nameof(command));
            var definition = schema.FindActionByName(command.actionName);
            var values = new Dictionary<string, object>();
            foreach (var supplied in command.parameters)
            {
                var parameter = Array.Find(definition.parameters ?? Array.Empty<ActionParamDefinition>(),
                    p => p != null && p.paramName == supplied.paramName);
                if (parameter == null) throw new ArgumentException($"Unknown parameter '{supplied.paramName}'.");
                values.Add(supplied.paramName, SchemaValueParser.Parse(supplied.value, parameter.type, parameter.enumValues));
            }
            return new ActionCommand(schema, command.actionName, values);
        }
    }
}