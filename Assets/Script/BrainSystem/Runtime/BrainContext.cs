using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BrainSystem.Input;
using UnityEngine;

namespace BrainSystem.Runtime
{
    // Shared, brain-independent access to model observations and bound executor actions.
    public sealed class BrainContext
    {
        private readonly MonoBehaviour sensor;
        private readonly MonoBehaviour executor;
        private readonly List<MethodInfo> sensors = new List<MethodInfo>();
        private readonly Dictionary<string, MethodInfo> actions = new Dictionary<string, MethodInfo>();
        public StateSchema StateSchema { get; }
        public ActionSchema ActionSchema { get; }
        public AgentState State { get; }

        public BrainContext(BrainAgent agent)
        {
            if (agent == null) throw new ArgumentNullException(nameof(agent));
            sensor = agent.sensor;
            executor = agent.executor;
            StateSchema = agent.stateSchema;
            ActionSchema = agent.actionSchema;
            if (sensor == null || executor == null || StateSchema == null || ActionSchema == null)
                throw new InvalidOperationException("Assign sensor, executor, StateSchema and ActionSchema.");
            CheckNames(StateSchema.fields.Select(s => s?.stateName), "state");
            CheckNames(ActionSchema.fields.Select(a => a?.actionName), "action");
            foreach (var definition in StateSchema.fields)
                sensors.Add(BrainMethods.Resolve(BrainMethods.Sensors(sensor, definition), agent.stateBindings, definition.stateName));
            foreach (var definition in ActionSchema.fields)
            {
                CheckNames((definition.parameters ?? Array.Empty<ActionParamDefinition>()).Select(p => p?.paramName), "parameter");
                actions.Add(definition.actionName, BrainMethods.Resolve(BrainMethods.Actions(executor, definition), agent.actionBindings, definition.actionName));
            }
            State = new AgentState(StateSchema);
        }

        public void RefreshState()
        {
            for (int i = 0; i < sensors.Count; i++)
                State.Set(StateSchema.fields[i].stateName, sensors[i].Invoke(sensor, null));
        }

        // A prepared command can be reused by any runner without repeating reflection lookups.
        public System.Action Prepare(ActionCommand command)
        {
            if (command == null) throw new ArgumentNullException(nameof(command));
            var definition = ActionSchema.FindActionByName(command.ActionName);
            var values = (definition.parameters ?? Array.Empty<ActionParamDefinition>())
                .ToDictionary(p => p.paramName, p => command.Get(p.paramName));
            // Revalidate against THIS context's schema, even if the caller used a different schema.
            var validated = new ActionCommand(ActionSchema, command.ActionName, values);
            var method = actions[command.ActionName];
            return () => method.Invoke(executor, (definition.parameters ?? Array.Empty<ActionParamDefinition>())
                .Select(p => validated.Get(p.paramName)).ToArray());
        }

        public void Execute(ActionCommand command) => Prepare(command)();

        private static void CheckNames(IEnumerable<string> names, string kind)
        {
            var seen = new HashSet<string>();
            foreach (string name in names)
                if (string.IsNullOrWhiteSpace(name) || !seen.Add(name))
                    throw new InvalidOperationException($"Every {kind} must have a unique, non-empty name.");
        }
    }
}