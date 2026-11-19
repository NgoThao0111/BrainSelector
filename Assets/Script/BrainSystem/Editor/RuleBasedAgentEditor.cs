using System;
using System.Linq;
using BrainSystem.Input;
using BrainSystem.Runtime;
using BrainSystem.Runtime.RuleBased;
using UnityEditor;
using UnityEngine;

namespace BrainSystem.Editor
{
    [CustomEditor(typeof(RuleBasedAgent))]
    public sealed class RuleBasedAgentEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var settings = (RuleBasedAgent)target;
            var host = settings.GetComponent<BrainAgent>();
            serializedObject.Update();
            using (new EditorGUI.DisabledScope(Application.isPlaying))
            {
                EditorGUILayout.PropertyField(serializedObject.FindProperty("brainName"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("checkInterval"));
                EditorGUILayout.HelpBox("Each check refreshes all states, then executes the LAST matching rule once. No match: no new command. Reorder rules to change priority. Values use a decimal point; lists use commas.", MessageType.Info);
                if (host == null) EditorGUILayout.HelpBox("Add BrainAgent to this GameObject to configure schemas and bindings.", MessageType.Warning);
                Rules(host?.stateSchema, host?.actionSchema);
            }
            serializedObject.ApplyModifiedProperties();
            if (Application.isPlaying && host != null && host.ActiveBrain == settings && host.Runner is RuleBasedRunner runner)
            {
                EditorGUILayout.LabelField("Matching rule", runner.ActiveRuleIndex < 0 ? "None" : (runner.ActiveRuleIndex + 1).ToString());
                Repaint();
            }
        }
        private void Rules(StateSchema states, ActionSchema actions)
        {
            var rules = serializedObject.FindProperty("rules");
            string[] stateNames = states == null ? Array.Empty<string>() : states.fields.Where(s => s != null).Select(s => s.stateName).Where(n => !string.IsNullOrWhiteSpace(n)).ToArray();
            string[] actionNames = actions == null ? Array.Empty<string>() : actions.fields.Where(a => a != null).Select(a => a.actionName).Where(n => !string.IsNullOrWhiteSpace(n)).ToArray();
            for (int i = 0; i < rules.arraySize; i++)
            {
                var rule = rules.GetArrayElementAtIndex(i);
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField("Rule " + (i + 1), EditorStyles.boldLabel);
                bool up = GUILayout.Button("↑", GUILayout.Width(28));
                bool down = GUILayout.Button("↓", GUILayout.Width(28));
                bool remove = GUILayout.Button("Remove", GUILayout.Width(65));
                EditorGUILayout.EndHorizontal();
                var condition = rule.FindPropertyRelative("condition");
                var stateName = condition.FindPropertyRelative("stateName");
                if (BrainEditorFields.Select(stateName, "If state", stateNames))
                {
                    condition.FindPropertyRelative("comparingValue").stringValue = "";
                    condition.FindPropertyRelative("op").enumValueIndex = 0;
                }
                var state = states == null ? null : states.fields.Find(s => s != null && s.stateName == stateName.stringValue);
                var comparison = condition.FindPropertyRelative("op");
                bool numeric = state != null && (state.type == InputValueType.Float || state.type == InputValueType.Integer);
                string[] operators = numeric ? new[] { "==", "!=", "<", "<=", ">", ">=" } : new[] { "==", "!=" };
                comparison.enumValueIndex = EditorGUILayout.Popup("Comparison", Mathf.Clamp(comparison.enumValueIndex, 0, operators.Length - 1), operators);
                BrainEditorFields.Value(condition.FindPropertyRelative("comparingValue"), "Value", state?.type, state?.enumValues?.ToArray());
                var command = rule.FindPropertyRelative("command");
                var actionName = command.FindPropertyRelative("actionName");
                bool changed = BrainEditorFields.Select(actionName, "Then action", actionNames);
                var action = actions == null ? null : actions.fields.Find(a => a != null && a.actionName == actionName.stringValue);
                if (action != null) Parameters(command.FindPropertyRelative("parameters"), action, changed);
                EditorGUILayout.EndVertical();
                if (remove) { rules.DeleteArrayElementAtIndex(i); break; }
                if (up && i > 0) { rules.MoveArrayElement(i, i - 1); break; }
                if (down && i < rules.arraySize - 1) { rules.MoveArrayElement(i, i + 1); break; }
            }
            if (GUILayout.Button("Add rule"))
            {
                int index = rules.arraySize++;
                var rule = rules.GetArrayElementAtIndex(index);
                var condition = rule.FindPropertyRelative("condition");
                condition.FindPropertyRelative("stateName").stringValue = "";
                condition.FindPropertyRelative("op").enumValueIndex = 0;
                condition.FindPropertyRelative("comparingValue").stringValue = "";
                var command = rule.FindPropertyRelative("command");
                command.FindPropertyRelative("actionName").stringValue = "";
                command.FindPropertyRelative("parameters").ClearArray();
            }
        }

        private static void Parameters(SerializedProperty values, ActionDefinition action, bool reset)
        {
            var definitions = action.parameters ?? Array.Empty<ActionParamDefinition>();
            // Preserve values by parameter name when the schema changes, never by position.
            var old = new System.Collections.Generic.Dictionary<string, string>();
            if (!reset)
                for (int i = 0; i < values.arraySize; i++)
                {
                    var item = values.GetArrayElementAtIndex(i);
                    old[item.FindPropertyRelative("paramName").stringValue] = item.FindPropertyRelative("value").stringValue;
                }
            values.arraySize = definitions.Length;
            for (int i = 0; i < definitions.Length; i++)
            {
                var definition = definitions[i];
                if (definition == null) continue;
                var item = values.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("paramName").stringValue = definition.paramName;
                var value = item.FindPropertyRelative("value");
                value.stringValue = old.TryGetValue(definition.paramName ?? "", out string previous) ? previous : definition.defaultValue ?? "";
                BrainEditorFields.Value(value, definition.paramName, definition.type, definition.enumValues);
            }
        }

    }
}
