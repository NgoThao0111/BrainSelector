using BrainSystem.Runtime;
using UnityEditor;
using UnityEngine;

namespace BrainSystem.Editor
{
    public sealed class BrainAgentWindow : EditorWindow
    {
        [SerializeField] private BrainAgent agent;
        [SerializeField] private bool followSelection = true;
        [SerializeField] private Vector2 scrollPosition;
        private UnityEditor.Editor configurationEditor;

        [MenuItem("Window/AI/Brain Agent")]
        public static void OpenWindow()
        {
            var window = GetWindow<BrainAgentWindow>("Brain Agent");
            window.minSize = new Vector2(420f, 320f);
            window.FollowSelection();
            window.Show();
        }

        public static void Open(BrainAgent target)
        {
            var window = GetWindow<BrainAgentWindow>("Brain Agent");
            window.minSize = new Vector2(420f, 320f);
            window.SetAgent(target);
            window.Show();
            window.Focus();
        }

        private void OnEnable()
        {
            Undo.undoRedoPerformed += Repaint;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            FollowSelection();
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= Repaint;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            ClearEditor();
        }

        private void OnPlayModeChanged(PlayModeStateChange state)
        {
            ClearEditor();
            Repaint();
        }

        private void OnSelectionChange() => FollowSelection();

        private void FollowSelection()
        {
            if (!followSelection || Selection.activeGameObject == null) return;
            var selected = Selection.activeGameObject.GetComponent<BrainAgent>();
            if (selected != null) SetAgent(selected);
        }

        private void SetAgent(BrainAgent target)
        {
            if (agent == target) return;
            ClearEditor();
            agent = target;
            scrollPosition = Vector2.zero;
            Repaint();
        }

        private void ClearEditor()
        {
            if (configurationEditor != null) DestroyImmediate(configurationEditor);
            configurationEditor = null;
        }

        private void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                EditorGUI.BeginChangeCheck();
                var selected = (BrainAgent)EditorGUILayout.ObjectField(agent, typeof(BrainAgent), true);
                if (EditorGUI.EndChangeCheck())
                {
                    followSelection = false;
                    SetAgent(selected);
                }
                bool follow = GUILayout.Toggle(followSelection, "Follow selection", EditorStyles.toolbarButton, GUILayout.Width(110f));
                if (follow != followSelection)
                {
                    followSelection = follow;
                    FollowSelection();
                }
            }
            if (agent == null)
            {
                ClearEditor();
                EditorGUILayout.HelpBox("Select a GameObject with a Brain Agent component, or drag a Brain Agent into the field above.", MessageType.Info);
                return;
            }
            using (var scroll = new EditorGUILayout.ScrollViewScope(scrollPosition))
            {
                scrollPosition = scroll.scrollPosition;
                UnityEditor.Editor.CreateCachedEditor(agent, typeof(BrainAgentConfigurationEditor), ref configurationEditor);
                configurationEditor.OnInspectorGUI();
            }
        }

        private void OnInspectorUpdate()
        {
            if (Application.isPlaying) Repaint();
        }
    }
}