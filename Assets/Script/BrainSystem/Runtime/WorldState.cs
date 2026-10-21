using System;
using System.Collections.Generic;
using BrainSystem.Input;
using System.Globalization;
using System.Linq;

namespace BrainSystem.Runtime
{
    public class WorldState
    {
        private readonly StateSchema schema;
        private readonly Dictionary<string, object> values = new();

        public WorldState(StateSchema schema)
        {
            this.schema = schema;

            foreach (var field in schema.fields)
            {
                values[field.stateName] = ParseDefault(field);
            }
        }

        /// <summary>
        /// Sets the value of a state field. Throws an exception if the field does not exist or if the value type is invalid.
        /// </summary>
        public void Set(string stateName, object value)
        {
            var definition = schema.FindStateByName(stateName);

            if (definition == null)
                throw new ArgumentException(
                    $"Unknown state field: {stateName}");

            if (!IsValidType(definition, value))
                throw new ArgumentException(
                    $"Invalid value type for '{stateName}'");

            values[stateName] = value;
        }

        /// <summary>
        /// Checks if the world state contains a field with the specified name. Returns true if the field exists, false otherwise.
        /// </summary>
        /// <param name="stateName"></param>
        /// <returns></returns>
        public bool Contains(string stateName)
        {
            return schema.FindStateByName(stateName) != null;
        }

        /// <summary>
        /// Gets the value of a state field. Throws an exception if the field does not exist. Use the generic version to get a strongly typed value.
        /// </summary>
        public object Get(string stateName)
        {
            if (!values.TryGetValue(stateName, out var value))
                throw new ArgumentException(
                    $"Unknown state field: {stateName}");

            return value;
        }

        /// <summary>
        /// Gets the value of a state field as a strongly typed value. Throws an exception if the field does not exist or if the value type does not match the requested type.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="stateName"></param>
        /// <returns></returns>
        public T Get<T>(string stateName)
        {
            object value = Get(stateName);

            if (value is T typedValue)
                return typedValue;

            throw new InvalidOperationException(
                $"Field '{stateName}' is not of type {typeof(T).Name}");
        }
        
        private static object ParseDefault(StateDefinition field)
        {
            switch (field.type)
            {
                case StateValueType.Integer:
                    return int.Parse(field.defaultValue);

                case StateValueType.Float:
                    return float.Parse(
                        field.defaultValue,
                        CultureInfo.InvariantCulture);

                case StateValueType.Boolean:
                    return bool.Parse(field.defaultValue);

                case StateValueType.String:
                    return field.defaultValue;

                case StateValueType.Enum:
                    if (!field.enumValues.Contains(field.defaultValue))
                        throw new InvalidOperationException(
                            $"Invalid enum default for '{field.stateName}'");

                    return field.defaultValue;

                case StateValueType.FloatList:
                    return ParseFloatList(field.defaultValue);

                case StateValueType.IntegerList:
                    return ParseIntegerList(field.defaultValue);

                default:
                    throw new NotSupportedException();
            }
        }

        private static List<float> ParseFloatList(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return new List<float>();

            return text.Split(',')
                .Select(x => float.Parse(
                    x.Trim(),
                    CultureInfo.InvariantCulture))
                .ToList();
        }

        private static List<int> ParseIntegerList(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return new List<int>();

            return text.Split(',')
                .Select(x => int.Parse(x.Trim()))
                .ToList();
        }

        private static bool IsValidType(StateDefinition field, object value)
        {
            if (value == null)
                return false;

            switch (field.type)
            {
                case StateValueType.Integer:
                    return value is int;

                case StateValueType.Float:
                    return value is float;

                case StateValueType.Boolean:
                    return value is bool;

                case StateValueType.String:
                    return value is string;

                case StateValueType.Enum:
                    return value is string enumValue
                        && field.enumValues.Contains(enumValue);

                case StateValueType.FloatList:
                    return value is List<float>;

                case StateValueType.IntegerList:
                    return value is List<int>;

                default:
                    return false;
            }
        }
    }
}
