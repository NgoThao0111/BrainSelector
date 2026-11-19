using System;
using System.Collections.Generic;
using System.Linq;
using BrainSystem.Input;
using BrainSystem.Runtime;
using UnityEditor;
using UnityEngine;

namespace BrainSystem.Editor
{
    internal static class BrainSelectorEditor
    {
        public static void Draw(SerializedObject host, List<BrainBehaviour> brains, StateSchema states)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("5. Brain selector", EditorStyles.boldLabel);
            var selector = host.FindProperty("selector");
            var mode = selector.FindPropertyRelative("mode");
            EditorGUILayout.PropertyField(mode, new GUIContent("Selector type"));
            if ((BrainSelectorMode)mode.enumValueIndex == BrainSelectorMode.SingleBrain)
            {
                BrainChoice(host.FindProperty("brain"), "Single brain", brains);
                return;
            }
            EditorGUILayout.HelpBox("Last matching rule wins. The chosen brain runs for Duration seconds before selecting again. Duration 0 checks every frame. No match: no brain ticks. Inactive runners are paused and resume their own state when selected again.", MessageType.Info);
            var rules = selector.FindPropertyRelative("rules");
            for (int i = 0; i < rules.arraySize; i++)
            {
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField("Selector rule " + (i + 1), EditorStyles.boldLabel);
                bool up = GUILayout.Button("Up", GUILayout.Width(36));
                bool down = GUILayout.Button("Down", GUILayout.Width(48));
                bool remove = GUILayout.Button("Remove", GUILayout.Width(65));
                EditorGUILayout.EndHorizontal();
                var rule = rules.GetArrayElementAtIndex(i);
                Condition(rule.FindPropertyRelative("condition"), states);
                BrainChoice(rule.FindPropertyRelative("brain"), "Then brain", brains);
                EditorGUILayout.PropertyField(rule.FindPropertyRelative("duration"), new GUIContent("Duration (seconds)"));
                EditorGUILayout.EndVertical();
                if (remove) { rules.DeleteArrayElementAtIndex(i); break; }
                if (up && i > 0) { rules.MoveArrayElement(i, i - 1); break; }
                if (down && i + 1 < rules.arraySize) { rules.MoveArrayElement(i, i + 1); break; }
            }
            if (GUILayout.Button("Add selector rule"))
            {
                int index = rules.arraySize++;
                var rule = rules.GetArrayElementAtIndex(index);
                var condition = rule.FindPropertyRelative("condition");
                condition.FindPropertyRelative("stateName").stringValue = "";
                condition.FindPropertyRelative("op").enumValueIndex = 0;
                condition.FindPropertyRelative("comparingValue").stringValue = "";
                rule.FindPropertyRelative("brain").objectReferenceValue = null;
                rule.FindPropertyRelative("duration").floatValue = 1f;
            }
        }

        private static void BrainChoice(SerializedProperty property, string label, List<BrainBehaviour> brains)
        {
            var options = brains.Where(b => b != null).Distinct().ToArray();
            var labels = new[] { property.objectReferenceValue == null ? "<Select>" : "<Missing from brain list>" }
                .Concat(options.Select((b, i) => (i + 1) + ". " + b.brainName + " (" + b.GetType().Name + ")")).ToArray();
            int index = Array.IndexOf(options, property.objectReferenceValue as BrainBehaviour) + 1;
            int next = EditorGUILayout.Popup(label, index, labels);
            if (next != index && next > 0) property.objectReferenceValue = options[next - 1];
        }

        private static void Condition(SerializedProperty condition, StateSchema states)
        {
            string[] names = states == null ? Array.Empty<string>() : states.fields.Where(s => s != null)
                .Select(s => s.stateName).Where(n => !string.IsNullOrWhiteSpace(n)).ToArray();
            var stateName = condition.FindPropertyRelative("stateName");
            if (BrainEditorFields.Select(stateName, "If state", names))
            {
                condition.FindPropertyRelative("op").enumValueIndex = 0;
                condition.FindPropertyRelative("comparingValue").stringValue = "";
            }
            var state = states == null ? null : states.fields.Find(s => s != null && s.stateName == stateName.stringValue);
            bool numeric = state != null && (state.type == InputValueType.Integer || state.type == InputValueType.Float);
            string[] operators = numeric ? new[] { "==", "!=", "<", "<=", ">", ">=" } : new[] { "==", "!=" };
            var op = condition.FindPropertyRelative("op");
            op.enumValueIndex = EditorGUILayout.Popup("Comparison", Mathf.Clamp(op.enumValueIndex, 0, operators.Length - 1), operators);
            BrainEditorFields.Value(condition.FindPropertyRelative("comparingValue"), "Value", state?.type, state?.enumValues?.ToArray());
        }
    }
}