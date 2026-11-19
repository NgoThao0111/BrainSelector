using BrainSystem.Runtime;
using UnityEditor;
using UnityEngine;

namespace BrainSystem.Editor
{
    [CustomEditor(typeof(BrainAgent))]
    public sealed class BrainAgentEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var agent = (BrainAgent)target;
            EditorGUILayout.LabelField("Agent", agent.agentName);
            EditorGUILayout.LabelField("Brains", agent.brains.Count.ToString());
            EditorGUILayout.HelpBox("Configure states, actions, brains and the selector in the Brain Agent window.", MessageType.Info);
            if (GUILayout.Button("Open Brain Agent")) BrainAgentWindow.Open(agent);
        }
    }
}