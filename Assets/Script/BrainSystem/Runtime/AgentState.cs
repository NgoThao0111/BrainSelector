using System;
using System.Collections.Generic;
using BrainSystem.Input;

namespace BrainSystem.Runtime
{
    public class AgentState
    {
        private readonly StateSchema schema;
        private readonly Dictionary<string, object> values = new();

        public AgentState(StateSchema schema)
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
            return SchemaValueParser.Parse(
                field.defaultValue,
                field.type,
                field.enumValues);
        }

        private static bool IsValidType(StateDefinition field, object value)
        {
            return SchemaValueParser.IsValidValue(
                value,
                field.type,
                field.enumValues);
        }
    }
}
