using System.Collections.Generic;
using UnityEngine;
using System;


namespace BrainSystem.Input
{
    public enum StateValueType {Integer, Float, Boolean, String, Enum, FloatList, IntegerList}

    [Serializable]
    public class StateDefinition
    {
        public string stateName;
        public StateValueType type;

        // Used when type == Enum
        public List<string> enumValues = new();

        // Used to initialize the field
        public string defaultValue;
    }
    

    [CreateAssetMenu(
        fileName = "NewStateSchema",
        menuName = "AI Framework/Agent State Schema"
    )]
    public class StateSchema : ScriptableObject
    {
        public List<StateDefinition> fields = new List<StateDefinition>();

        /// <summary>
        /// Finds a state definition by name. Throws an exception if the state does not exist in the schema.
        /// </summary>
        public StateDefinition FindStateByName(string name)
        {
            var field = fields.Find(f => f.stateName == name);
            if (field == null)
                throw new InvalidOperationException(
                    $"State '{name}' not found in schema '{this.name}'.");

            return field;
        }
    }
}