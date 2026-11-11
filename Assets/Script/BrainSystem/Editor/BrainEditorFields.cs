using System;
using System.Linq;
using BrainSystem.Input;
using UnityEditor;
using UnityEngine;

namespace BrainSystem.Editor
{
    internal static class BrainEditorFields
    {
        public static bool Select(SerializedProperty property, string label, string[] options)
        {
            options = options.Distinct().ToArray();
            string current = property.stringValue;
            string placeholder = string.IsNullOrEmpty(current) ? "<Select>" : "<Missing: " + current + ">";
            string[] labels = new[] { placeholder }.Concat(options).ToArray();
            int index = Array.IndexOf(options, current) + 1;
            int next = EditorGUILayout.Popup(label, index, labels);
            if (next == index || next == 0) return false;
            property.stringValue = options[next - 1];
            return true;
        }

        public static void Value(SerializedProperty value, string label, InputValueType? type, string[] enumValues)
        {
            if (type == InputValueType.Enum) Select(value, label, enumValues ?? Array.Empty<string>());
            else if (type == InputValueType.Boolean)
            {
                bool.TryParse(value.stringValue, out bool current);
                value.stringValue = EditorGUILayout.Toggle(label, current) ? "true" : "false";
            }
            else EditorGUILayout.PropertyField(value, new GUIContent(label + (type.HasValue ? " (" + type + ")" : "")));
            if (type.HasValue && !SchemaValueParser.IsValidString(value.stringValue, type.Value, enumValues))
                EditorGUILayout.HelpBox("Enter a valid " + type.Value + " value.", MessageType.Warning);
        }
    }
}
