using System;
using System.Collections.Generic;
using System.Globalization;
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
            switch (parameter.type)
            {
                case ActionParamType.Integer:
                    return int.Parse(parameter.defaultValue, CultureInfo.InvariantCulture);
                case ActionParamType.Float:
                    return float.Parse(parameter.defaultValue, CultureInfo.InvariantCulture);
                case ActionParamType.Boolean:
                    return bool.Parse(parameter.defaultValue);
                case ActionParamType.String:
                    return parameter.defaultValue;
                case ActionParamType.Enum:
                    return parameter.defaultValue;
                case ActionParamType.FloatList:
                    return ParseFloatList(parameter.defaultValue);
                case ActionParamType.IntegerList:
                    return ParseIntegerList(parameter.defaultValue);
                default:
                    throw new NotSupportedException(
                        $"Unsupported parameter type for '{parameter.paramName}'.");
            }
        }

        private static void ValidateValue(
            ActionParamDefinition parameter,
            object value)
        {
            if (value == null)
                throw new ArgumentException(
                    $"Parameter '{parameter.paramName}' cannot be null.");

            bool validType;
            switch (parameter.type)
            {
                case ActionParamType.Integer:
                    validType = value is int;
                    break;
                case ActionParamType.Float:
                    validType = value is float
                        && !float.IsNaN((float)value)
                        && !float.IsInfinity((float)value);
                    break;
                case ActionParamType.Boolean:
                    validType = value is bool;
                    break;
                case ActionParamType.String:
                    validType = value is string;
                    break;
                case ActionParamType.Enum:
                    validType = value is string enumValue
                        && parameter.enumValues != null
                        && Array.IndexOf(parameter.enumValues, enumValue) >= 0;
                    break;
                case ActionParamType.FloatList:
                    validType = value is List<float>;
                    break;
                case ActionParamType.IntegerList:
                    validType = value is List<int>;
                    break;
                default:
                    throw new NotSupportedException(
                        $"Unsupported parameter type for '{parameter.paramName}'.");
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

        private static List<float> ParseFloatList(string value)
        {
            var result = new List<float>();
            if (string.IsNullOrWhiteSpace(value))
                return result;

            foreach (string item in value.Split(','))
            {
                float parsed = float.Parse(
                    item.Trim(), CultureInfo.InvariantCulture);
                if (float.IsNaN(parsed) || float.IsInfinity(parsed))
                    throw new FormatException("Float list values must be finite.");
                result.Add(parsed);
            }

            return result;
        }

        private static List<int> ParseIntegerList(string value)
        {
            var result = new List<int>();
            if (string.IsNullOrWhiteSpace(value))
                return result;

            foreach (string item in value.Split(','))
                result.Add(int.Parse(item.Trim(), CultureInfo.InvariantCulture));

            return result;
        }
    }
}