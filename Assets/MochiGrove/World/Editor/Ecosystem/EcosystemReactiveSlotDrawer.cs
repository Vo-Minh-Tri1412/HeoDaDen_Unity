using MochiGrove.Environment.Integration;
using MochiGrove.World.Runtime.Ecosystem;
using UnityEditor;
using UnityEngine;

namespace MochiGrove.World.Editor.Ecosystem
{
    [CustomPropertyDrawer(typeof(EcosystemReactiveSlot))]
    internal sealed class EcosystemReactiveSlotDrawer : PropertyDrawer
    {
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) =>
            3 * EditorGUIUtility.singleLineHeight + 2 * EditorGUIUtility.standardVerticalSpacing;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);
            position.height = EditorGUIUtility.singleLineHeight;
            float step = position.height + EditorGUIUtility.standardVerticalSpacing;
            EditorGUI.PropertyField(position, property.FindPropertyRelative("sourceMaterial"));
            position.y += step;
            EditorGUI.PropertyField(position, property.FindPropertyRelative("materialSlot"));
            position.y += step;
            var profile = property.FindPropertyRelative("profile");
            EditorGUI.BeginChangeCheck();
            var selected = EditorGUI.ObjectField(position, "Reactive profile", profile.objectReferenceValue,
                typeof(ReactiveMaterialProfile), false);
            if (EditorGUI.EndChangeCheck()) profile.objectReferenceValue = selected;
            EditorGUI.EndProperty();
        }
    }
}
