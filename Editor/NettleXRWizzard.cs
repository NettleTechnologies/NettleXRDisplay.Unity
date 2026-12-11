using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Nettle.XR {
    internal sealed class NettleXRWizzard : EditorWindow {
        private const BuildTarget _target = BuildTarget.StandaloneWindows64;
        private Vector2 _scroll;
        private string _error;

        [MenuItem("Window/Nettle XR Wizzard")]
        private static void Open() {
            var window = GetWindow<NettleXRWizzard>("Nettle XR Wizzard");
            window.minSize = new Vector2(420, 400);
        }

        private void OnInspectorUpdate() => Repaint();

        private void OnGUI() {
            using var view = new EditorGUILayout.ScrollViewScope(_scroll);
            _scroll = view.scrollPosition;
            EditorGUILayout.LabelField("Nettle XR Wizzard", EditorStyles.boldLabel);
            if (!string.IsNullOrEmpty(_error)) {
                EditorGUILayout.HelpBox(_error, MessageType.Warning);
            }

            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)) {
                DrawPlatform();
                DrawXR();
                DrawShadows();
                DrawCamera();
            }

            DrawHardware();
        }

        private void DrawPlatform() {
            Section("Build and graphics");
            Check("Build target", EditorUserBuildSettings.activeBuildTarget.ToString(),
                EditorUserBuildSettings.activeBuildTarget == _target,
                () => EditorUserBuildSettings.SwitchActiveBuildTargetAsync(BuildTargetGroup.Standalone, _target));

            var graphics = PlayerSettings.GetGraphicsAPIs(_target);
            var automatic = PlayerSettings.GetUseDefaultGraphicsAPIs(_target);
            var supported = graphics.Length != 0 && IsDirect3D(graphics[0]);
            Check("Windows graphics API", (automatic ? "Automatic · " : "") + string.Join(", ", graphics),
                supported, FixGraphics);
            EditorGUILayout.LabelField("Editor graphics API", SystemInfo.graphicsDeviceType.ToString());
            if (!IsDirect3D(SystemInfo.graphicsDeviceType)) {
                EditorGUILayout.HelpBox("Restart the Editor after setting a supported Windows graphics API.", MessageType.Info);
            }
        }

        private static bool IsDirect3D(GraphicsDeviceType api) =>
            api is GraphicsDeviceType.Direct3D11 or GraphicsDeviceType.Direct3D12;

        private static bool FixGraphics() {
            var graphics = PlayerSettings.GetGraphicsAPIs(_target);
            var preferred = graphics.FirstOrDefault(IsDirect3D);
            if (!IsDirect3D(preferred)) {
                preferred = GraphicsDeviceType.Direct3D11;
            }

            PlayerSettings.SetUseDefaultGraphicsAPIs(_target, false);
            PlayerSettings.SetGraphicsAPIs(_target, new[] { preferred }.Concat(graphics.Where(api => api != preferred)).ToArray());
            return true;
        }

        private void DrawXR() {
            Section("XR Plug-in Management");
            var general = NettleXRProjectSetup.StandaloneSettings;
            var loaders = general?.Manager?.activeLoaders;
            var first = loaders?.FirstOrDefault();
            Check("Standalone loaders", first == null ? "None" : string.Join(", ", loaders.Where(loader => loader != null).Select(loader => loader.name)),
                first is NettleXRLoader, NettleXRProjectSetup.EnableNettleLoader);
            Check("Initialize XR on Startup", general?.InitManagerOnStart == true ? "Enabled" : "Disabled",
                general?.InitManagerOnStart == true, general != null ? NettleXRProjectSetup.EnableStartup : null);

            var device = NettleXRSettings.PlayModeDevice;
            Check("Play Mode device", device == NettleXRSettings.Device.NettleDesk ? "ILLUMETRY IO / NettleDesk" : device.ToString(),
                device != NettleXRSettings.Device.Off, () => SetXRSetting(NettleXRSettings.PlayModeDeviceProperty, (int)NettleXRSettings.Device.Auto));
        }

        private static bool SetXRSetting(string name, int value) {
            var settings = NettleXRSettings.Current;
            if (settings == null) {
                return false;
            }

            return SetProperty(settings, name, property => property.intValue = value);
        }

        private void DrawShadows() {
            Section("Render pipeline and shadows");
            var pipeline = GraphicsSettings.currentRenderPipeline;
            EditorGUILayout.LabelField("Active pipeline asset", pipeline == null ? "Built-in Render Pipeline" : pipeline.name);
            var asset = NettleXRProjectSetup.QualitySettingsAsset;
            var offsets = new List<string>();
            var spheres = new List<string>();
            var seen = new HashSet<RenderPipelineAsset>();
            bool offsetFix = false, offsetUnknown = false, sphereFix = false, sphereUneditable = false;
            if (asset != null) {
                using var quality = new SerializedObject(asset);
                NettleXRProjectSetup.VisitShadowSettings(quality, (level, rp, propertyName) => {
                    var label = level.FindPropertyRelative("name")?.stringValue ?? rp.name;
                    var offset = level.FindPropertyRelative("shadowNearPlaneOffset");
                    offsets.Add(offset == null ? $"{label} · unavailable" : $"{label} · {offset.floatValue:g}");
                    offsetFix |= offset != null && offset.floatValue != 0;
                    offsetUnknown |= offset == null;

                    if (!seen.Add(rp)) {
                        return;
                    }

                    using var settings = new SerializedObject(rp);
                    var sphere = settings.FindProperty(propertyName);
                    var editable = NettleXRProjectSetup.CanEditPipeline(rp);
                    spheres.Add($"{rp.name} · {(sphere == null ? "Unavailable" : sphere.boolValue ? "On" : editable ? "Off" : "Off (read-only)")}");
                    sphereFix |= sphere != null && !sphere.boolValue && editable;
                    sphereUneditable |= sphere == null || !sphere.boolValue && !editable;
                });
            }

            const string noPipeline = "Assign a URP or HDRP asset in Graphics or Quality settings.";
            Check("Shadow Near Plane Offset", offsets.Count == 0 ? noPipeline : string.Join("\n", offsets),
                offsets.Count > 0 && !offsetFix && !offsetUnknown,
                offsetFix ? () => NettleXRProjectSetup.ConfigureShadows(fixSphere: false) : null);
            Check("Conservative Enclosing Sphere", spheres.Count == 0 ? noPipeline : string.Join("\n", spheres),
                spheres.Count > 0 && !sphereFix && !sphereUneditable,
                sphereFix ? () => NettleXRProjectSetup.ConfigureShadows(fixOffset: false) : null);
        }

        private void DrawCamera() {
            Section("Scene camera");
            var camera = NettleDisplay.ResolveRenderCamera(NettleDisplay.Active);
            if (camera == null) {
                Check("Nettle XR camera", "No active Main Camera or Nettle Display render camera.", false);
                return;
            }

            using (new EditorGUI.DisabledScope(true)) {
                EditorGUILayout.ObjectField("Nettle XR camera", camera, typeof(Camera), true);
            }

            if (camera.TryGetComponent<NettleXRCamera>(out var output)) {
                EditorGUILayout.LabelField("Display mode", output.Mode.ToString());
            }

            var data = camera.GetComponents<MonoBehaviour>().FirstOrDefault(component => component != null &&
                            component.GetType().FullName is "UnityEngine.Rendering.Universal.UniversalAdditionalCameraData"
                                or "UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData");
            if (data != null) {
                using var settings = new SerializedObject(data);
                var xr = settings.FindProperty("m_AllowXRRendering") ?? settings.FindProperty("xrRendering");
                if (xr != null) {
                    var path = xr.propertyPath;
                    Check("XR Rendering", xr.boolValue ? "Enabled" : "Disabled", xr.boolValue,
                        () => SetProperty(data, path, property => property.boolValue = true));
                }
            }
            Check("Target Texture", camera.targetTexture == null ? "None" : camera.targetTexture.name,
                camera.targetTexture == null, () => SetProperty(camera, "m_TargetTexture", property => property.objectReferenceValue = null));
        }

        private void DrawHardware() {
            Section("Installed SDKs");
            var sdk = PackageInfo.FindForAssetPath("Packages/com.antilatency.sdk/package.json");
            EditorGUILayout.LabelField("ILLUMETRY IO / NettleDesk", sdk == null ? "Antilatency SDK not found" : $"Antilatency SDK {sdk.version}");
            var box = NettleXRSettings.NettleBoxSdkDirectory(Path.GetFullPath("NettleXR/NettleBox"));
            EditorGUILayout.LabelField("NettleBox", File.Exists(Path.Combine(box, "Tracking.dll")) ? "Tracking.dll found" : "Tracking.dll not found");
            EditorGUILayout.LabelField("SDK check uses project files. Device and tracking status are checked at runtime.",
                EditorStyles.wordWrappedMiniLabel);
        }

        private static bool SetProperty(UnityEngine.Object target, string name, Action<SerializedProperty> set) {
            using var state = new SerializedObject(target);
            var property = state.FindProperty(name);
            if (property == null) {
                return false;
            }

            set(property);
            if (!state.ApplyModifiedProperties()) {
                return false;
            }

            AssetDatabase.SaveAssetIfDirty(target);
            return true;
        }

        private static void Section(string title) {
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
        }

        private void Check(string title, string current, bool passed, Func<bool> fix = null) {
            using var row = new EditorGUILayout.HorizontalScope(EditorStyles.helpBox);
            using (new EditorGUILayout.VerticalScope()) {
                EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
                EditorGUILayout.LabelField(current, EditorStyles.wordWrappedLabel);
            }
            if (passed) {
                GUILayout.Label("OK", GUILayout.Width(54));
            } else if (fix == null) {
                GUILayout.Label("Check", GUILayout.Width(54));
            } else if (GUILayout.Button("Fix", GUILayout.Width(54))) {
                _error = fix() ? null : $"Could not update {title}. Check the project settings and try again.";
                GUIUtility.ExitGUI();
            }
        }
    }
}
