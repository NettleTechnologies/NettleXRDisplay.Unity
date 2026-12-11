using UnityEditor;
using UnityEngine;

namespace Nettle.XR {
    [CustomEditor(typeof(NettleXRSettings))]
    internal sealed class NettleXRSettingsEditor : UnityEditor.Editor {
        public override void OnInspectorGUI() {
            serializedObject.Update();
            var oldWidth = EditorGUIUtility.labelWidth;
            try {
                var property = serializedObject.GetIterator();
                for (var enterChildren = true; property.NextVisible(enterChildren); enterChildren = false) {
                    if (property.propertyPath == "m_Script") {
                        continue;
                    }

                    var name = property.propertyPath == NettleXRSettings.TrackingPredictionProperty
                                            ? "Tracking Prediction (ms)" : property.displayName;
                    var label = new GUIContent(name, property.tooltip);
                    var requiredWidth = EditorStyles.label.CalcSize(label).x + 24f;
                    if (!property.hasVisibleChildren && requiredWidth + 95f > EditorGUIUtility.currentViewWidth) {
                        EditorGUILayout.LabelField(label, EditorStyles.wordWrappedLabel);
                        EditorGUILayout.PropertyField(property, GUIContent.none);
                    } else {
                        EditorGUIUtility.labelWidth = Mathf.Max(oldWidth, requiredWidth);
                        EditorGUILayout.PropertyField(property, label, true);
                    }
                }
            } finally {
                EditorGUIUtility.labelWidth = oldWidth;
            }
            serializedObject.ApplyModifiedProperties();
        }
    }
}
