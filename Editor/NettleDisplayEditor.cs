using UnityEditor;
using UnityEngine;

namespace Nettle.XR {
    [CustomEditor(typeof(NettleDisplay))]
    internal sealed class NettleDisplayEditor : UnityEditor.Editor {
        public override bool RequiresConstantRepaint() => Application.isPlaying;

        public override void OnInspectorGUI() {
            DrawDefaultInspector();
            var display = (NettleDisplay)target;
            if (!display.TryGetWorldPose(out _, out _)) {
                EditorGUILayout.HelpBox("Use a positive, uniform scale for the display and its hierarchy.", MessageType.Warning);
                return;
            }
            if (display != NettleDisplay.Active || !NettleXR.TryGetFrame(out var frame)) {
                return;
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Live Display", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Device", frame.Device.ToString());
            EditorGUILayout.LabelField("Tracking", frame.Tracking.ToString());
            EditorGUILayout.LabelField("Physical panel", $"{frame.PhysicalSizeMeters.x:0.000} × {frame.PhysicalSizeMeters.y:0.000} m");
            EditorGUILayout.LabelField("Local panel", $"{frame.LocalSize.x:0.000} × {frame.LocalSize.y:0.000} units");
            EditorGUILayout.LabelField("Per eye", $"{frame.EyeResolution.x} × {frame.EyeResolution.y}");
            EditorGUILayout.LabelField("Packed output", $"{frame.PackedResolution.x} × {frame.PackedResolution.y} @ {frame.PackedRefreshHz:0.##} Hz");
            EditorGUILayout.LabelField("Format", frame.Format.ToString());
            EditorGUILayout.LabelField("Head (world)", frame.HeadWorld.ToString("F3"));
            EditorGUILayout.LabelField("Left eye (world)", frame.LeftEyeWorld.ToString("F3"));
            EditorGUILayout.LabelField("Right eye (world)", frame.RightEyeWorld.ToString("F3"));
        }
    }
}
