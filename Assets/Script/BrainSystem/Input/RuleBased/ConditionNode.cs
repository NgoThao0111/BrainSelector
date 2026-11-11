using System;
using BrainSystem.Runtime;

namespace BrainSystem.Input.RuleBased
{
    public enum ConditionOperator { Equal, NotEqual, LessThan, LessThanOrEqual, GreaterThan, GreaterThanOrEqual }

    [Serializable]
    public class ConditionNode
    {
        public string stateName;
        public ConditionOperator op;
        public string comparingValue;

        public void Validate(StateDefinition definition)
        {
            SchemaValueParser.Parse(comparingValue, definition.type, definition.enumValues);
            if (op != ConditionOperator.Equal && op != ConditionOperator.NotEqual
                && definition.type != InputValueType.Integer && definition.type != InputValueType.Float)
                throw new InvalidOperationException($"State '{stateName}' only supports == and !=.");
        }

        public bool Evaluate(AgentState state, StateDefinition definition)
        {
            object actual = state.Get(stateName);
            object expected = SchemaValueParser.Parse(comparingValue, definition.type, definition.enumValues);
            bool equal = EqualValues(actual, expected);
            switch (op)
            {
                case ConditionOperator.Equal: return equal;
                case ConditionOperator.NotEqual: return !equal;
                case ConditionOperator.LessThan: return Convert.ToDouble(actual) < Convert.ToDouble(expected);
                case ConditionOperator.LessThanOrEqual: return Convert.ToDouble(actual) <= Convert.ToDouble(expected);
                case ConditionOperator.GreaterThan: return Convert.ToDouble(actual) > Convert.ToDouble(expected);
                case ConditionOperator.GreaterThanOrEqual: return Convert.ToDouble(actual) >= Convert.ToDouble(expected);
                default: throw new InvalidOperationException("Unknown comparison operator.");
            }
        }

        private static bool EqualValues(object actual, object expected)
        {
            if (actual is System.Collections.IList a && expected is System.Collections.IList b)
            {
                if (a.Count != b.Count) return false;
                for (int i = 0; i < a.Count; i++) if (!Equals(a[i], b[i])) return false;
                return true;
            }
            return Equals(actual, expected);
        }
    }
}