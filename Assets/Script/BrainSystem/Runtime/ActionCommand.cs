using System;
using System.Collections.Generic;
using BrainSystem.Input;

namespace BrainSystem.Runtime
{
    /// <summary>
    /// Represents a command to execute an action with specific parameters. Validates the parameters against the action schema and provides methods to retrieve parameter values.
    /// </summary>
    public class ActionCommand
    {
        private readonly Dictionary<string, object> parameters = new Dictionary<string, object>();

        public string ActionName { get; }

        public static ActionCommand FromSerialized(ActionSchema schema, ThenAction command)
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

        public ActionCommand(ActionSchema schema, string actionName, IReadOnlyDictionary<string, object> paramValues)
        {
            if (schema == null)
                throw new ArgumentNullException(nameof(schema));
                
            if (string.IsNullOrWhiteSpace(actionName))
                throw new ArgumentException("An action name is required.", nameof(actionName));

            ActionDefinition definition = schema.FindActionByName(actionName);
            if (definition == null)
                throw new ArgumentException(
                    $"Unknown action: {actionName}", nameof(actionName));

            ActionName = actionName;
            paramValues = paramValues ?? new Dictionary<string, object>();

            ActionParamDefinition[] definitions = definition.parameters ?? Array.Empty<ActionParamDefinition>();

            foreach (string suppliedName in paramValues.Keys)
            {
                if (Array.Find(definitions, parameter =>
                        parameter != null && parameter.paramName == suppliedName) == null)
                {
                    throw new ArgumentException(
                        $"Unknown parameter '{suppliedName}' for action '{actionName}'.",
                        nameof(paramValues));
                }
            }

            foreach (ActionParamDefinition parameter in definitions)
            {
                if (parameter == null || string.IsNullOrWhiteSpace(parameter.paramName))
                    throw new InvalidOperationException(
                        $"Action '{actionName}' contains an invalid parameter definition.");

                if (!paramValues.TryGetValue(parameter.paramName, out object value))
                {
                    if (string.IsNullOrEmpty(parameter.defaultValue))
                        throw new ArgumentException(
                            $"Missing parameter '{parameter.paramName}' for action '{actionName}'.",
                            nameof(paramValues));

                    value = ParseDefault(parameter);
                }

                ValidateValue(parameter, value);
                parameters.Add(parameter.paramName, CopyListValue(value));
            }
        }

        public object Get(string parameterName)
        {
            if (!parameters.TryGetValue(parameterName, out object value))
                throw new ArgumentException(
                    $"Unknown action parameter: {parameterName}",
                    nameof(parameterName));

            return value;
        }

        public T Get<T>(string parameterName)
        {
            object value = Get(parameterName);
            if (value is T typedValue)
                return typedValue;

            throw new InvalidOperationException(
                $"Parameter '{parameterName}' is not of type {typeof(T).Name}.");
        }

        private static object ParseDefault(ActionParamDefinition parameter)
        {
            object parsedValue = SchemaValueParser.Parse(
                parameter.defaultValue,
                parameter.type,
                parameter.enumValues);

            if (parsedValue is List<float> floatValues)
            {
                foreach (float value in floatValues)
                {
                    if (float.IsNaN(value) || float.IsInfinity(value))
                        throw new FormatException(
                            "Float list values must be finite.");
                }
            }

            return parsedValue;
        }

        private static void ValidateValue(
            ActionParamDefinition parameter,
            object value)
        {
            if (value == null)
                throw new ArgumentException(
                    $"Parameter '{parameter.paramName}' cannot be null.");

            bool validType = SchemaValueParser.IsValidValue(
                value,
                parameter.type,
                parameter.enumValues);

            if (parameter.type == InputValueType.Float
                && value is float finiteFloatValue
                && (float.IsNaN(finiteFloatValue)
                    || float.IsInfinity(finiteFloatValue)))
            {
                validType = false;
            }

            if (!validType)
                throw new ArgumentException(
                    $"Invalid value type or value for parameter '{parameter.paramName}'.");

            if (!parameter.hasRange)
                return;

            float numericValue;
            if (value is int intValue)
                numericValue = intValue;
            else if (value is float floatValue)
                numericValue = floatValue;
            else
                return;

            if (numericValue < parameter.min || numericValue > parameter.max)
                throw new ArgumentOutOfRangeException(
                    parameter.paramName,
                    numericValue,
                    $"Value must be between {parameter.min} and {parameter.max}.");
        }

        private static object CopyListValue(object value)
        {
            if (value is List<float> floatValues)
                return new List<float>(floatValues);
            if (value is List<int> integerValues)
                return new List<int>(integerValues);
            return value;
        }
    }
}
