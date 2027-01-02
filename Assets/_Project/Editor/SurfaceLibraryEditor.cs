using Game.Features.MagicSystem.Surfaces;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    [CustomEditor(typeof(SurfaceLibrary))]
    public sealed class SurfaceLibraryEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var library = (SurfaceLibrary)target;
            if (!library.Rebuild())
                EditorGUILayout.HelpBox("Invalid definition, empty ID or duplicate ID. Check effects and periods.", MessageType.Error);
            if (!library.Material)
                EditorGUILayout.HelpBox("Only definitions with custom views will be visible.", MessageType.Warning);
            if (!library.Contacts || !library.Actors)
                EditorGUILayout.HelpBox("Assign both surface and actor rule libraries.", MessageType.Error);
        }
    }

    [CustomEditor(typeof(SurfaceDefinition))]
    public sealed class SurfaceDefinitionEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            if (!((SurfaceDefinition)target).Valid)
                EditorGUILayout.HelpBox("Check ID, geometry, 0.1 s intervals, recipients and status references. Tick/exit effects support damage and healing.", MessageType.Error);
        }
    }
}
