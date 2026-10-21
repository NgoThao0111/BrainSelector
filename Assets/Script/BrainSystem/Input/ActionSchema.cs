using System.Collections.Generic;
using UnityEngine;
using System;


namespace BrainSystem.Input
{
    public enum ActionParamType {Integer, Float, Boolean, String, Enum, FloatList, IntegerList}

    [Serializable]
    public class ActionParamDefinition
    {
        public string paramName;               // "targetSpeed"
        public ActionParamType type;
        public string[] enumValues;       // only for Enum: {"slow","normal","fast"}
        public bool hasRange;
        public float min, max;            // optional validation
        public string defaultValue;       // optional, stored as string
    }

    [Serializable]
    public class ActionDefinition
    {
        public string actionName;
        public ActionParamDefinition[] parameters;
    }

    [CreateAssetMenu(
        fileName = "NewActionSchema",
        menuName = "AI Framework/Agent Action Schema"
    )]
    public class ActionSchema : ScriptableObject
    {
        public List<ActionDefinition> fields = new List<ActionDefinition>();

        public ActionDefinition FindActionByName(string name)
        {
            var field = fields.Find(f => f.actionName == name);
            if (field == null)
                throw new InvalidOperationException(
                    $"Action '{name}' not found in schema '{this.name}'.");

            return field;
        }
    }
}