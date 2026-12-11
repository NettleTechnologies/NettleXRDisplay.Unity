#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR;

namespace Nettle.XR {
    internal static class NettleXRStereoCulling {
        private static readonly Dictionary<Camera, Matrix4x4> _appliedMatrices = new();
        private static readonly List<XRDisplaySubsystem> _displays = new();
        private static bool? _nativeEnabled;

        [DllImport("NettleXRDisplay")]
        private static extern void NettleXRSetStereoCullingCorrection(int enabled);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register() {
            Unregister();
            _nativeEnabled = null;
            RenderPipelineManager.beginCameraRendering += BeginCamera;
            RenderPipelineManager.endCameraRendering += EndCamera;
            Application.quitting += Unregister;
        }

        private static void Unregister() {
            RenderPipelineManager.beginCameraRendering -= BeginCamera;
            RenderPipelineManager.endCameraRendering -= EndCamera;
            Application.quitting -= Unregister;
            foreach (var entry in _appliedMatrices) {
                Restore(entry.Key, entry.Value);
            }

            _appliedMatrices.Clear();
            if (_nativeEnabled == true) {
                NettleXRSetStereoCullingCorrection(0);
            }
        }

        private static bool EnableNativeCorrection() {
            if (_nativeEnabled.HasValue) {
                return _nativeEnabled.Value;
            }

            try {
                NettleXRSetStereoCullingCorrection(1);
                _nativeEnabled = true;
            } catch (EntryPointNotFoundException) {
                _nativeEnabled = false;
            } catch (DllNotFoundException) {
                _nativeEnabled = false;
            }
            return _nativeEnabled.Value;
        }

        private static void BeginCamera(ScriptableRenderContext context, Camera camera) {
            var graphics = SystemInfo.graphicsDeviceType;
            if ((graphics != GraphicsDeviceType.Direct3D11 && graphics != GraphicsDeviceType.Direct3D12) ||
                !camera.stereoEnabled || camera.targetTexture != null ||
                (camera.cameraType != CameraType.Game && camera.cameraType != CameraType.VR) ||
                _appliedMatrices.ContainsKey(camera) ||
                !Matches(camera.cullingMatrix, camera.projectionMatrix * camera.worldToCameraMatrix)) {
                return;
            }

            SubsystemManager.GetSubsystems(_displays);
            var display = _displays.Find(IsNettleDisplay);
            if (display == null ||
                !EnableNativeCorrection() || display.GetRenderPassCount() != 1) {
                return;
            }

            display.GetRenderPass(0, out var pass);
            if (pass.GetRenderParameterCount() != 2) {
                return;
            }

            pass.GetRenderParameter(camera, 0, out var leftEye);
            pass.GetRenderParameter(camera, 1, out var rightEye);
            display.GetCullingParameters(camera, pass.cullingPassIndex, out var culling);

            // Unity measures the culling clip distances from the shifted origin.
            // Carry the eye clip depths forward so the shared volume keeps those world-space limits.
            var view = culling.stereoViewMatrix;
            var leftDepth = -view.MultiplyPoint3x4(leftEye.view.inverse.GetColumn(3)).z;
            var rightDepth = -view.MultiplyPoint3x4(rightEye.view.inverse.GetColumn(3)).z;
            var setback = Mathf.Min(leftDepth, rightDepth);
            if (!(setback > camera.nearClipPlane * 0.0001f)) {
                return;
            }

            var near = camera.nearClipPlane + setback;
            var far = camera.farClipPlane + Mathf.Max(leftDepth, rightDepth);
            var projection = culling.stereoProjectionMatrix;
            if (!float.IsFinite(near) || !float.IsFinite(far) || far <= near ||
                !(projection.m00 > 0) || !(projection.m11 > 0)) {
                return;
            }

            var corrected = Matrix4x4.Frustum(
                near * (projection.m02 - 1) / projection.m00,
                near * (projection.m02 + 1) / projection.m00,
                near * (projection.m12 - 1) / projection.m11,
                near * (projection.m12 + 1) / projection.m11, near, far) * view;
            camera.cullingMatrix = corrected;
            _appliedMatrices.Add(camera, corrected);
        }

        private static bool IsNettleDisplay(XRDisplaySubsystem display) =>
            display.running && display.subsystemDescriptor.id == "NettleDisplay";

        private static void EndCamera(ScriptableRenderContext context, Camera camera) {
            if (_appliedMatrices.Remove(camera, out var applied)) {
                Restore(camera, applied);
            }
        }

        private static void Restore(Camera camera, Matrix4x4 applied) {
            if (camera != null && camera.cullingMatrix == applied) {
                camera.ResetCullingMatrix();
            }
        }

        private static bool Matches(Matrix4x4 left, Matrix4x4 right) {
            for (int i = 0; i < 16; ++i) {
                if (!Mathf.Approximately(left[i], right[i])) {
                    return false;
                }
            }

            return true;
        }
    }
}
#endif
