using System;
using Game.Features.Core.Tags;
using Game.Features.MagicSystem.Reactions;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    [CustomEditor(typeof(ReactionRule))]
    public sealed class ReactionRuleEditor : UnityEditor.Editor
    {
        private static readonly MagicTag[] Tags = (MagicTag[])Enum.GetValues(typeof(MagicTag));
        private static readonly string[] Names = Enum.GetNames(typeof(MagicTag));

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("Id"));
            DrawTag("_requiredTagA", "Required Tag A");
            DrawTag("_requiredTagB", "Required Tag B");
            DrawPropertiesExcluding(serializedObject, "m_Script", "Id", "_requiredTagA", "_requiredTagB");
            serializedObject.ApplyModifiedProperties();
            if (!((ReactionRule)target).IsValid())
                EditorGUILayout.HelpBox("Set an ID, two single tags, a non-negative cooldown and valid outcomes.", MessageType.Warning);
        }

        private void DrawTag(string field, string label)
        {
            var property = serializedObject.FindProperty(field);
            int index = Array.IndexOf(Tags, (MagicTag)property.ulongValue);
            EditorGUI.BeginChangeCheck();
            int selected = EditorGUILayout.Popup(label, index, Names);
            if (EditorGUI.EndChangeCheck() && selected >= 0) property.ulongValue = (ulong)Tags[selected];
        }
    }
}
