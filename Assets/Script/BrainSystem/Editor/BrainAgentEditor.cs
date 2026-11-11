using System;
using System.Linq;
using BrainSystem.Input;
using BrainSystem.Runtime;
using UnityEditor;
using UnityEngine;

namespace BrainSystem.Editor
{
    [CustomEditor(typeof(BrainAgent))]
    public sealed class BrainAgentEditor : UnityEditor.Editor
    {
        private UnityEditor.Editor brainEditor;
        private BrainAgent Agent => (BrainAgent)target;
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            using (new EditorGUI.DisabledScope(Application.isPlaying))
            {
                EditorGUILayout.LabelField("1. Agent", EditorStyles.boldLabel);
                Field("agentName");
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("2. State settings", EditorStyles.boldLabel);
                Field("sensor");
                Schema<StateSchema>("stateSchema", "Create StateSchema");
                var states = (StateSchema)serializedObject.FindProperty("stateSchema").objectReferenceValue;
                if (states != null)
                {
                    EditSchema(states);
                    foreach (var state in states.fields)
                    {
                        if (state == null || string.IsNullOrWhiteSpace(state.stateName)) continue;
                        Binding("stateBindings", state.stateName, BrainMethods.Sensors(
                            (MonoBehaviour)serializedObject.FindProperty("sensor").objectReferenceValue, state).Select(m => m.Name).ToArray());
                    }
                }
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("3. Action settings", EditorStyles.boldLabel);
                Field("executor");
                Schema<ActionSchema>("actionSchema", "Create ActionSchema");
                var actions = (ActionSchema)serializedObject.FindProperty("actionSchema").objectReferenceValue;
                if (actions != null)
                {
                    EditSchema(actions);
                    foreach (var action in actions.fields)
                    {
                        if (action == null || string.IsNullOrWhiteSpace(action.actionName)) continue;
                        Binding("actionBindings", action.actionName, BrainMethods.Actions(
                            (MonoBehaviour)serializedObject.FindProperty("executor").objectReferenceValue, action).Select(m => m.Name).ToArray());
                    }
                }
                EditorGUILayout.HelpBox("Sensor: public method, no parameters, exact return type. Executor: public void method; parameter types and order must match ActionSchema. Enum maps to string; lists map to List<T>.", MessageType.Info);
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("4. Brain", EditorStyles.boldLabel);
                Field("brain");
            }
            serializedObject.ApplyModifiedProperties();
            using (new EditorGUI.DisabledScope(Application.isPlaying)) DrawBrain();
            if (GUILayout.Button("Validate configuration"))
            {
                try { Agent.ValidateConfiguration(); Debug.Log($"Brain '{Agent.agentName}': configuration is valid.", Agent); }
                catch (Exception error) { Debug.LogError($"Brain '{Agent.agentName}': {error.Message}", Agent); }
            }
            if (Application.isPlaying)
            {
                if (Agent.State != null && Agent.stateSchema != null)
                    foreach (var state in Agent.stateSchema.fields)
                        EditorGUILayout.LabelField(state.stateName, Convert.ToString(Agent.State.Get(state.stateName)));
                Repaint();
            }
        }

        private void Field(string name) => EditorGUILayout.PropertyField(serializedObject.FindProperty(name), true);

        private void Schema<T>(string property, string label) where T : ScriptableObject
        {
            Field(property);
            if (serializedObject.FindProperty(property).objectReferenceValue != null || !GUILayout.Button(label)) return;
            string path = EditorUtility.SaveFilePanelInProject(label, typeof(T).Name, "asset", "Choose schema asset location");
            if (string.IsNullOrEmpty(path)) return;
            var asset = CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            serializedObject.FindProperty(property).objectReferenceValue = asset;
        }

        private static void EditSchema(ScriptableObject schema)
        {
            EditorGUILayout.HelpBox("Schema asset is shared: edits affect all agents using it. Enter a valid default for each state (for example 0 for Float).", MessageType.Info);
            var data = new SerializedObject(schema);
            data.Update();
            EditorGUILayout.PropertyField(data.FindProperty("fields"), true);
            data.ApplyModifiedProperties();
        }

        private void Binding(string property, string name, string[] methods)
        {
            var list = serializedObject.FindProperty(property);
            SerializedProperty binding = null;
            for (int i = 0; i < list.arraySize; i++)
            {
                var item = list.GetArrayElementAtIndex(i);
                if (item.FindPropertyRelative("name").stringValue == name) { binding = item; break; }
            }
            if (binding == null)
            {
                int index = list.arraySize++;
                binding = list.GetArrayElementAtIndex(index);
                binding.FindPropertyRelative("name").stringValue = name;
                binding.FindPropertyRelative("methodName").stringValue = "";
            }
            BrainEditorFields.Select(binding.FindPropertyRelative("methodName"), name + " → method", methods);
        }

        private void DrawBrain()
        {
            if (Agent.brain == null)
            {
                if (GUILayout.Button("Add brain..."))
                {
                    var menu = new GenericMenu();
                    foreach (var type in TypeCache.GetTypesDerivedFrom<BrainBehaviour>()
                        .Where(t => !t.IsAbstract && !t.ContainsGenericParameters).OrderBy(t => t.FullName))
                    {
                        Type selected = type;
                        menu.AddItem(new GUIContent(type.FullName), false, () =>
                        {
                            var component = Agent.GetComponent(selected) as BrainBehaviour;
                            if (component == null) component = (BrainBehaviour)Undo.AddComponent(Agent.gameObject, selected);
                            Undo.RecordObject(Agent, "Select brain");
                            Agent.brain = component;
                            EditorUtility.SetDirty(Agent);
                            PrefabUtility.RecordPrefabInstancePropertyModifications(Agent);
                        });
                    }
                    menu.ShowAsContext();
                }
                EditorGUILayout.HelpBox("Select a brain component on this GameObject, or add one using Add brain. Each brain supplies its own settings and runner.", MessageType.Info);
                return;
            }
            if (Agent.brain.gameObject != Agent.gameObject)
            {
                EditorGUILayout.HelpBox("Select a brain on this agent's GameObject.", MessageType.Error);
                return;
            }
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("5. " + ObjectNames.NicifyVariableName(Agent.brain.GetType().Name), EditorStyles.boldLabel);
            CreateCachedEditor(Agent.brain, null, ref brainEditor);
            brainEditor.OnInspectorGUI();
        }

        private void OnDisable()
        {
            if (brainEditor != null) DestroyImmediate(brainEditor);
        }
    }
}
