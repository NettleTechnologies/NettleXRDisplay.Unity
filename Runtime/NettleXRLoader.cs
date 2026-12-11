using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR;
using UnityEngine.XR.Management;

namespace Nettle.XR {
    public sealed class NettleXRLoader : XRLoaderHelper {
        private readonly List<XRDisplaySubsystemDescriptor> _descriptors = new();
        private NettleXRSettings.Device _device;
        private bool _prepared;
        private bool _autoPrediction;
        private bool _authoredPanelActive;
        private Matrix4x4 _authoredPanelToWorld;
        private bool _frameCapture;
        private bool _monoDisplay;
        private int _borderlessRequestFrame = -1;

        public override bool Initialize() {
            _device = NettleXRSettings.Device.Auto;
#if UNITY_EDITOR
            _device = NettleXRSettings.PlayModeDevice;
#endif
            if (_device == NettleXRSettings.Device.Off) {
                return false;
            }

            if ((Application.platform != RuntimePlatform.WindowsEditor &&
                             Application.platform != RuntimePlatform.WindowsPlayer) ||
                            SystemInfo.graphicsDeviceType is not (GraphicsDeviceType.Direct3D11 or GraphicsDeviceType.Direct3D12)) {
                Debug.Log("[NettleXR] Stereo requires Windows x64 and D3D11 or D3D12. Continuing in mono.");
                return false;
            }

            CreateSubsystem<XRDisplaySubsystemDescriptor, XRDisplaySubsystem>(_descriptors, "NettleDisplay");
            if (GetLoadedSubsystem<XRDisplaySubsystem>() != null && PrepareDisplay()) {
                return true;
            }

            if (GetLoadedSubsystem<XRDisplaySubsystem>() == null) {
                Debug.LogWarning("[NettleXR] Display subsystem was not registered. Continuing in mono.");
            }

            DestroySubsystem<XRDisplaySubsystem>();
            return false;
        }

        public override bool Start() {
            var display = GetLoadedSubsystem<XRDisplaySubsystem>();
            if (display == null || (!_prepared && !PrepareDisplay())) {
                return false;
            }

            _monoDisplay = IsMono(NettleDisplay.ResolveRenderCamera(NettleDisplay.Active));
            NettleXRSetMonoDisplay(_monoDisplay ? 1 : 0);
            display.textureLayout = XRDisplaySubsystem.TextureLayout.Texture2DArray;
            display.Start();
            if (display.running) {
                if (_autoPrediction) {
                    Application.focusChanged += OnPredictionFocusChanged;
                }
#if UNITY_EDITOR
                UnityEditor.EditorApplication.update -= UpdateFrameCapture;
                UnityEditor.EditorApplication.update += UpdateFrameCapture;
#endif
                Application.onBeforeRender -= UpdatePanelReference;
                Application.onBeforeRender += UpdatePanelReference;
                RenderPipelineManager.beginContextRendering += AttachCameraSettings;
                UpdatePanelReference();
                return true;
            }

            Stop();
            Debug.LogWarning("[NettleXR] Display subsystem did not start. Continuing in mono.");
            return false;
        }

        public override bool Stop() {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.update -= UpdateFrameCapture;
#endif
            if (_frameCapture) {
                NettleXRSetFrameCapture(0);
                _frameCapture = false;
            }
            Application.focusChanged -= OnPredictionFocusChanged;
            _autoPrediction = false;
            Application.onBeforeRender -= UpdatePanelReference;
            RenderPipelineManager.beginContextRendering -= AttachCameraSettings;
            _authoredPanelActive = false;
            _borderlessRequestFrame = -1;
            var display = GetLoadedSubsystem<XRDisplaySubsystem>();
            if (display != null && display.running) {
                display.Stop();
            }

            if (_prepared) {
                NettleXRStopHardware();
                _prepared = false;
            }
            return true;
        }

        private static void OnPredictionFocusChanged(bool _) => NettleXRPredictionFocusChanged();

        internal Matrix4x4 PanelToWorld(Camera camera) =>
            _authoredPanelActive ? _authoredPanelToWorld : camera.transform.localToWorldMatrix;

        private void UpdateFrameCapture() {
            var capture = FrameDebugger.enabled;
            if (capture == _frameCapture) {
                return;
            }

            NettleXRSetFrameCapture(capture ? 1 : 0);
            _frameCapture = capture;
        }

        private void UpdatePanelReference() {
            UpdateFrameCapture();
            var panel = NettleDisplay.Active;
            var camera = NettleDisplay.ResolveRenderCamera(panel);
            var mono = IsMono(camera);
            if (mono != _monoDisplay) {
                _monoDisplay = mono;
                NettleXRSetMonoDisplay(mono ? 1 : 0);
            }
            if (Application.platform == RuntimePlatform.WindowsPlayer) {
                UpdatePlayerWindow();
            }

            if (panel != null && camera != null && panel.TryGetWorldPose(out var pose, out var scale)) {
                var inverse = Quaternion.Inverse(camera.transform.rotation);
                var position = inverse * (pose.position - camera.transform.position);
                var rotation = inverse * pose.rotation;
                NettleXRSetPanelReference(position.x, position.y, position.z,
                    rotation.x, rotation.y, rotation.z, rotation.w, scale);
                _authoredPanelToWorld = Matrix4x4.TRS(pose.position, pose.rotation, Vector3.one * scale);
                _authoredPanelActive = true;
                return;
            }

            if (_authoredPanelActive) {
                NettleXRSetPanelReference(0, 0, 0, 0, 0, 0, 1, 0);
                _authoredPanelActive = false;
            }
        }

        private static bool IsMono(Camera camera) =>
            camera == null || NettleXRCamera.GetOrAdd(camera).Mode == NettleXRCamera.OutputMode.Mono;

        private static void AttachCameraSettings(ScriptableRenderContext context, List<Camera> cameras) {
            foreach (var camera in cameras) {
                if (camera != null && camera.cameraType is CameraType.Game or CameraType.VR) {
                    NettleXRCamera.GetOrAdd(camera);
                }
            }
        }

        private void UpdatePlayerWindow() {
            if (Screen.fullScreenMode == FullScreenMode.ExclusiveFullScreen) {
                if (_borderlessRequestFrame < 0) {
                    _borderlessRequestFrame = Time.frameCount;
                    Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
                    Debug.Log("[NettleXR] Switching Unity to Full Screen Window for stereo output.");
                }
                return;
            }

            // Unity applies the display mode change at the end of the frame.
            if (Time.frameCount <= _borderlessRequestFrame) {
                return;
            }

            _borderlessRequestFrame = -1;
            NettleXRUpdatePlayerWindow();
        }

        public override bool Deinitialize() {
            Stop();
            DestroySubsystem<XRDisplaySubsystem>();
            return base.Deinitialize();
        }

        private bool PrepareDisplay() {
            var root = Path.GetDirectoryName(Application.dataPath);
            var box = Path.Combine(root, "NettleXR", "NettleBox");
            var sdk = Path.Combine(Application.dataPath, "Plugins", "x86_64");
            var settings = NettleXRSettings.Current;
#if UNITY_EDITOR
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(
                "Packages/com.antilatency.sdk/package.json");
            sdk = package == null ? string.Empty : Path.Combine(package.resolvedPath, "Plugins", "Windows", "x64");
            var boxSdk = NettleXRSettings.NettleBoxSdkDirectory(box);
#else
            var boxSdk = box;
#endif
            try {
                var selected = (NettleXRSettings.Device)NettleXRPrepareDisplayWithTrackingPrediction((int)_device, sdk,
                    Path.Combine(boxSdk, "Tracking.dll"), null,
                    settings?.BoxBaseline, settings?.DeskBaseline, settings is { NormalizePanelHeight: true } ? 1 : 0,
                    settings?.InitialTrackingPredictionMs ?? NettleXRSettings.DefaultTrackingPredictionMs);
                _prepared = selected != NettleXRSettings.Device.Off;
                if (selected == NettleXRSettings.Device.NettleDesk) {
                    NettleXRConfigureIllumetry(settings is not { IllumetryImageCorrection: false } ? 1 : 0,
                                                                                            settings is { IllumetryStylus: true } ? 1 : 0);
                }

                if (_prepared && Application.platform == RuntimePlatform.WindowsPlayer) {
                    NettleXRUsePlayerHostWindow();
                }

                _autoPrediction = _prepared && settings is { AutoTrackingPrediction: true };
                if (_autoPrediction) {
                    NettleXREnableAutoPrediction();
                }

                Debug.Log(_prepared
                                    ? $"[NettleXR] {selected} selected."
                                    : $"[NettleXR] No unique ready display for {_device}. Continuing in mono.");
                return _prepared;
            } catch (Exception exception) when (exception is DllNotFoundException or
                  EntryPointNotFoundException or BadImageFormatException) {
                Debug.LogWarning($"[NettleXR] Native provider unavailable. Continuing in mono. {exception.Message}");
                return false;
            }
        }

        [DllImport("NettleXRDisplay", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern int NettleXRPrepareDisplayWithTrackingPrediction(int device, string illumetrySdk,
            string nettleBoxDll, string calibration, [In] float[] boxBaseline, [In] float[] deskBaseline,
            int normalizeHeight, float trackingPredictionMs);

        [DllImport("NettleXRDisplay")]
        private static extern void NettleXRStopHardware();

        [DllImport("NettleXRDisplay")]
        private static extern void NettleXRUsePlayerHostWindow();

        [DllImport("NettleXRDisplay")]
        private static extern void NettleXREnableAutoPrediction();

        [DllImport("NettleXRDisplay")]
        private static extern void NettleXRSetFrameCapture(int active);

        [DllImport("NettleXRDisplay")]
        private static extern void NettleXRSetMonoDisplay(int enabled);

        [DllImport("NettleXRDisplay")]
        private static extern void NettleXRConfigureIllumetry(int overdrive, int stylus);

        [DllImport("NettleXRDisplay")]
        private static extern void NettleXRPredictionFocusChanged();

        [DllImport("NettleXRDisplay")]
        private static extern void NettleXRUpdatePlayerWindow();

        [DllImport("NettleXRDisplay")]
        private static extern void NettleXRSetPanelReference(float x, float y, float z,
            float qx, float qy, float qz, float qw, float scale);
    }
}
