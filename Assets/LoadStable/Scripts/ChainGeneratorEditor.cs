#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ChainGenerator))]
public class ChainGeneratorEditor : Editor
{
    private static readonly string[] FixedJointExcludedProperties =
    {
        "m_Script",

        // Configurable Joint - Linear Motion
        "linearXMotion",
        "linearYMotion",
        "linearZMotion",

        // Configurable Joint - Angular Motion and limits
        "angularXMotion",
        "angularYMotion",
        "angularZMotion",
        "angularXLowLimit",
        "angularXHighLimit",
        "angularYLimit",
        "angularZLimit",

        // Configurable Joint - Spring, axes and solver
        "angularLimitSpring",
        "angularLimitDamper",
        "jointAxis",
        "jointSecondaryAxis",
        "projectionMode",
        "projectionDistance",
        "projectionAngle",
        "enablePreprocessing"
    };

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        SerializedProperty jointTypeProperty =
            serializedObject.FindProperty("jointType");

        bool isFixedJoint =
            jointTypeProperty != null &&
            jointTypeProperty.enumValueIndex ==
                (int)ChainGenerator.JointType.Fixed;

        // Draw the existing ChainGenerator fields, conditionally hiding
        // Configurable Joint-only settings when Fixed is selected.
        if (isFixedJoint)
        {
            DrawPropertiesExcluding(
                serializedObject,
                FixedJointExcludedProperties);
        }
        else
        {
            DrawPropertiesExcluding(
                serializedObject,
                "m_Script");
        }

        serializedObject.ApplyModifiedProperties();

        // Preserve the existing Generate/Delete controls and help text.
        EditorGUILayout.Space(12);

        ChainGenerator generator = (ChainGenerator)target;

        using (new EditorGUI.DisabledScope(Application.isPlaying))
        {
            GUI.backgroundColor = new Color(0.35f, 0.75f, 0.45f);

            if (GUILayout.Button(
                "Generate Complete Chain",
                GUILayout.Height(38)))
            {
                generator.GenerateChainInEditor();
            }

            EditorGUILayout.Space(5);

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
        }

        GUI.backgroundColor = Color.white;

        EditorGUILayout.Space(5);

        EditorGUILayout.HelpBox(
            "Generate creates the chain and its shared mesh. Delete removes all generated links and the shared mesh asset.",
            MessageType.Info);
    }
}
#endif