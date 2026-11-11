using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BrainSystem.Input;
using UnityEngine;

namespace BrainSystem.Runtime
{
    [Serializable]
    public class MethodBinding
    {
        public string name;
        public string methodName;
    }

    // Targets expose ordinary public instance methods; no framework interface is required.
    public static class BrainMethods
    {
        public static Type ValueType(InputValueType type)
        {
            switch (type)
            {
                case InputValueType.Integer: return typeof(int);
                case InputValueType.Float: return typeof(float);
                case InputValueType.Boolean: return typeof(bool);
                case InputValueType.String:
                case InputValueType.Enum: return typeof(string);
                case InputValueType.FloatList: return typeof(List<float>);
                case InputValueType.IntegerList: return typeof(List<int>);
                default: throw new NotSupportedException(type.ToString());
            }
        }
        public static IEnumerable<MethodInfo> Methods(MonoBehaviour target)
        {
            if (target == null) return Enumerable.Empty<MethodInfo>();
            return target.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public)
                .Where(m => m.DeclaringType != typeof(MonoBehaviour) && m.DeclaringType != typeof(Behaviour)
                    && m.DeclaringType != typeof(Component) && m.DeclaringType != typeof(UnityEngine.Object)
                    && m.DeclaringType != typeof(object) && !m.IsSpecialName && !m.ContainsGenericParameters
                    && !m.GetParameters().Any(p => p.IsOut || p.ParameterType.IsByRef));
        }
        public static IEnumerable<MethodInfo> Sensors(MonoBehaviour target, StateDefinition state) =>
            Methods(target).Where(m => m.ReturnType == ValueType(state.type) && m.GetParameters().Length == 0);
        public static IEnumerable<MethodInfo> Actions(MonoBehaviour target, ActionDefinition action) =>
            Methods(target).Where(m => m.ReturnType == typeof(void) && Matches(m.GetParameters(), action.parameters));
        private static bool Matches(ParameterInfo[] actual, ActionParamDefinition[] expected)
        {
            expected = expected ?? Array.Empty<ActionParamDefinition>();
            if (actual.Length != expected.Length) return false;
            for (int i = 0; i < actual.Length; i++)
                if (expected[i] == null || actual[i].ParameterType != ValueType(expected[i].type)) return false;
            return true;
        }
        public static MethodInfo Resolve(IEnumerable<MethodInfo> methods, List<MethodBinding> bindings, string name)
        {
            var matches = bindings.Where(b => b != null && b.name == name).ToArray();
            if (matches.Length != 1) throw new InvalidOperationException($"Expected one method binding for '{name}'.");
            var candidates = methods.Where(m => m.Name == matches[0].methodName).ToArray();
            if (candidates.Length != 1) throw new InvalidOperationException($"Missing or ambiguous method for '{name}'. Select a compatible public method.");
            return candidates[0];
        }
    }
}