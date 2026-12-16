#if UNITY_EDITOR
using AgeOfTheBrick.MapGeneration;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AgeOfTheBrick.MapGeneration.Editor
{
    [CustomEditor(typeof(MapGeneratorHost))]
    public class MapGeneratorHostEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();

            var host = (MapGeneratorHost)target;
            using (new EditorGUI.DisabledScope(Application.isPlaying))
            {
                if (GUILayout.Button("Generate preview"))
                {
                    // Collapse the clear + spawn steps into one undo entry.
                    Undo.IncrementCurrentGroup();
                    int group = Undo.GetCurrentGroup();
                    host.GeneratePreview();
                    Undo.SetCurrentGroupName("Generate map preview");
                    Undo.CollapseUndoOperations(group);
                    EditorSceneManager.MarkSceneDirty(host.gameObject.scene);
                }

                if (GUILayout.Button("Clear generated"))
                {
                    Undo.IncrementCurrentGroup();
                    host.ClearGenerated();
                    Undo.SetCurrentGroupName("Clear generated map");
                    EditorSceneManager.MarkSceneDirty(host.gameObject.scene);
                }
            }

            EditorGUILayout.HelpBox(
                "Preview leaves editable objects under 'Generated'. To keep a hand-tweaked map, save the scene and " +
                "turn off 'Generate On Play'.",
                MessageType.Info);
        }
    }
}
#endif