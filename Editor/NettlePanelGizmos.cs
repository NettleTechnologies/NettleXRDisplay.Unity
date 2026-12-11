using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Management;

namespace Nettle.XR {
    [InitializeOnLoad]
    internal static class NettlePanelGizmos {
        private static double _nextRepaint;
        private static readonly List<NettleStylusState> _styluses = new();

        static NettlePanelGizmos() {
            SceneView.duringSceneGui += DrawPanel;
            EditorApplication.update += RefreshScene;
        }

        [MenuItem("GameObject/NettleXR/Nettle Display", false, 10)]
        private static void CreatePanel(MenuCommand command) {
            CreateSceneObject<NettleDisplay>(command, "Nettle Display", Camera.main?.transform);
        }

        [MenuItem("GameObject/NettleXR/Head Position", false, 11)]
        private static void CreateHead(MenuCommand command) => CreateSceneObject<HeadPosition>(command, "Nettle Head Position");

        [MenuItem("GameObject/NettleXR/Stylus Position", false, 12)]
        private static void CreateStylus(MenuCommand command) => CreateSceneObject<StylusPosition>(command, "Nettle Stylus Position");

        private static void CreateSceneObject<T>(MenuCommand command, string name, Transform align = null) where T : Component {
            var instance = new GameObject(name, typeof(T));
            GameObjectUtility.SetParentAndAlign(instance, command.context as GameObject);
            if (align != null) {
                instance.transform.SetPositionAndRotation(align.position, align.rotation);
            }

            Undo.RegisterCreatedObjectUndo(instance, "Create " + name);
            Selection.activeGameObject = instance;
        }

        private static XRDisplaySubsystem RunningDisplay() {
            if (!Application.isPlaying ||
                XRGeneralSettings.Instance?.Manager?.activeLoader is not NettleXRLoader loader) {
                return null;
            }

            var display = loader.GetLoadedSubsystem<XRDisplaySubsystem>();
            return display is { running: true } ? display : null;
        }

        private static void RefreshScene() {
            var now = EditorApplication.timeSinceStartup;
            if (!Application.isPlaying || now < _nextRepaint || SceneView.lastActiveSceneView is not { drawGizmos: true } ||
                RunningDisplay() == null) {
                return;
            }

            _nextRepaint = now + 1.0 / 30;
            SceneView.RepaintAll();
        }

        private static void DrawPanel(SceneView sceneView) {
            if (!sceneView.drawGizmos || Event.current?.type != EventType.Repaint) {
                return;
            }

            var hasFrame = NettleXR.TryGetFrame(out var frame);
            var panel = NettleDisplay.Active;
            if (!hasFrame && panel == null) {
                return;
            }

            var matrix = hasFrame ? frame.PanelToWorld : panel.transform.localToWorldMatrix;
            var size = hasFrame ? frame.LocalSize : PreviewSize(panel);
            var halfWidth = size.x * .5f;
            var halfHeight = size.y * .5f;
            var bottomLeft = matrix.MultiplyPoint3x4(new Vector3(-halfWidth, -halfHeight, 0));
            var topLeft = matrix.MultiplyPoint3x4(new Vector3(-halfWidth, halfHeight, 0));
            var topRight = matrix.MultiplyPoint3x4(new Vector3(halfWidth, halfHeight, 0));
            var bottomRight = matrix.MultiplyPoint3x4(new Vector3(halfWidth, -halfHeight, 0));
            using var drawing = new Handles.DrawingScope(Color.white, Matrix4x4.identity);
            Handles.DrawAAPolyLine(3f, bottomLeft, topLeft, topRight, bottomRight, bottomLeft);
            var state = hasFrame ? frame.Tracking.ToString() : "Preview";
            Handles.Label(topLeft, $"Nettle Display · {size.x:0.00} × {size.y:0.00} · {state}");
            if (!hasFrame) {
                return;
            }

            var mirror = RunningDisplay()?.GetPreferredMirrorBlitMode();
            for (var eye = 0; eye < 2; eye++) {
                var position = eye == 0 ? frame.LeftEyeWorld : frame.RightEyeWorld;
                var selected = mirror == (int)(eye == 0 ? XRMirrorViewBlitMode.LeftEye : XRMirrorViewBlitMode.RightEye);
                Handles.color = eye == 0 ? Color.cyan : Color.yellow;
                var handleSize = HandleUtility.GetHandleSize(position) * (selected ? .12f : .08f);
                Handles.SphereHandleCap(0, position, Quaternion.identity, handleSize, EventType.Repaint);
                Handles.Label(position, eye == 0 ? "Left Eye" : "Right Eye");
                var thickness = selected ? 2f : 1f;
                Handles.DrawLine(position, bottomLeft, thickness);
                Handles.DrawLine(position, topLeft, thickness);
                Handles.DrawLine(position, topRight, thickness);
                Handles.DrawLine(position, bottomRight, thickness);
            }
            DrawStyluses(frame);
        }

        private static Vector2 PreviewSize(NettleDisplay panel) {
            var settings = NettleXRSettings.Current;
            var size = NettleXRSettings.PlayModeDevice switch {
                NettleXRSettings.Device.NettleBox => new Vector2(1.44f, .81f),
                NettleXRSettings.Device.NettleDesk => new Vector2(.53136f, .29888f),
                _ => Vector2.zero
            };
            if (size.y <= 0f) {
                return panel.PreviewSize;
            }

            return settings is { NormalizePanelHeight: true } ? size / size.y : size;
        }

        private static void DrawStyluses(in NettleDisplayFrame frame) {
            NettleXR.FillStylusStates(frame, _styluses);
            var center = frame.PanelToWorld.MultiplyPoint3x4(Vector3.zero);
            for (var i = 0; i < _styluses.Count; ++i) {
                var stylus = _styluses[i];
                if (!stylus.IsTracked) {
                    continue;
                }

                var pose = stylus.WorldPose;
                var size = HandleUtility.GetHandleSize(pose.position);
                Handles.color = stylus.IsPressed ? Color.green : new Color(1f, .43f, .15f);
                Handles.DrawDottedLine(center, pose.position, 4f);
                Handles.SphereHandleCap(0, pose.position, pose.rotation, size * .08f, EventType.Repaint);
                Handles.ArrowHandleCap(0, pose.position, pose.rotation, size * .28f, EventType.Repaint);
                var p = stylus.PoseInPanelMeters.position;
                Handles.Label(pose.position, $"Stylus {i} · ID {stylus.Id}\n({p.x:0.000}, {p.y:0.000}, {p.z:0.000}) m");
            }
        }

    }
}
