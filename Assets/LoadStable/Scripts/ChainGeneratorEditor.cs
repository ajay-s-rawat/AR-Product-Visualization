
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ChainGenerator))]
public class ChainGeneratorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space(12);

        ChainGenerator generator = (ChainGenerator)target;

        using (new EditorGUI.DisabledScope(Application.isPlaying))
        {
            // Generate button
            GUI.backgroundColor = new Color(0.35f, 0.75f, 0.45f);

            if (GUILayout.Button(
                "Generate Complete Chain",
                GUILayout.Height(38)))
            {
                generator.GenerateChainInEditor();
            }

            EditorGUILayout.Space(5);

            // Delete button
            GUI.backgroundColor = new Color(0.85f, 0.35f, 0.35f);

            if (GUILayout.Button(
                "Delete Chain & Mesh",
                GUILayout.Height(35)))
            {
                bool confirmed = EditorUtility.DisplayDialog(
                    "Delete Generated Chain",
                    "This will permanently delete all generated chain links and the shared mesh asset. Continue?",
                    "Delete",
                    "Cancel");

                if (confirmed)
                {
                    generator.DeleteGeneratedChain();
                }
            }

            GUI.backgroundColor = Color.white;
        }

        EditorGUILayout.Space(5);

        EditorGUILayout.HelpBox(
            "Generate creates the chain and its shared mesh. Delete removes all generated links and the shared mesh asset.",
            MessageType.Info);
    }
}
