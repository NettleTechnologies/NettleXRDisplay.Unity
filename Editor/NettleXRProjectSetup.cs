using System.Linq;
using System;
using UnityEditor;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;

namespace Nettle.XR {
    [InitializeOnLoad]
    internal static class NettleXRProjectSetup {
        private const BuildTargetGroup _windowsGroup = BuildTargetGroup.Standalone;

        static NettleXRProjectSetup() {
            EditorApplication.delayCall += InstallDefaults;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private static void InstallDefaults() {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64) {
                return;
            }

            var settings = GetOrCreateSettings();
            // Select Nettle only when XR Management has no existing Standalone configuration.
            if (!settings.HasManagerSettingsForBuildTarget(_windowsGroup)) {
                if (EnableNettleLoader()) {
                    EnableStartup();
                }
            }

            ConfigureShadowsIfEnabled();
        }

        internal static XRGeneralSettings StandaloneSettings =>
            XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(_windowsGroup);

        private static XRGeneralSettingsPerBuildTarget GetOrCreateSettings() {
            if (EditorBuildSettings.TryGetConfigObject(
                    XRGeneralSettings.settingsKey, out XRGeneralSettingsPerBuildTarget settings)) {
                return settings;
            }

            settings = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
            if (!AssetDatabase.IsValidFolder("Assets/XR")) {
                AssetDatabase.CreateFolder("Assets", "XR");
            }

            AssetDatabase.CreateAsset(settings, AssetDatabase.GenerateUniqueAssetPath("Assets/XR/XRGeneralSettings.asset"));
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.settingsKey, settings, true);
            return settings;
        }

        internal static bool EnableNettleLoader() {
            var settings = GetOrCreateSettings();
            if (!settings.HasManagerSettingsForBuildTarget(_windowsGroup)) {
                settings.CreateDefaultManagerSettingsForBuildTarget(_windowsGroup);
            }

            var manager = settings.SettingsForBuildTarget(_windowsGroup).Manager;
            if (!manager.activeLoaders.Any(loader => loader is NettleXRLoader) &&
                !XRPackageMetadataStore.AssignLoader(manager, typeof(NettleXRLoader).FullName, _windowsGroup)) {
                return false;
            }

            if (!manager.TrySetLoaders(manager.activeLoaders.OrderByDescending(loader => loader is NettleXRLoader).ToList())) {
                return false;
            }

            EditorUtility.SetDirty(manager);
            AssetDatabase.SaveAssetIfDirty(manager);
            return true;
        }

        internal static bool EnableStartup() {
            var general = StandaloneSettings;
            if (general == null) {
                return false;
            }

            general.InitManagerOnStart = true;
            EditorUtility.SetDirty(general);
            AssetDatabase.SaveAssetIfDirty(general);
            return true;
        }

        internal static bool UsesNettle() =>
            StandaloneSettings?.Manager?.activeLoaders.Any(loader => loader is NettleXRLoader) == true;

        private static void OnPlayModeChanged(PlayModeStateChange state) {
            if (state == PlayModeStateChange.ExitingEditMode &&
                EditorUserBuildSettings.activeBuildTarget == BuildTarget.StandaloneWindows64) {
                ConfigureShadowsIfEnabled();
            }
        }

        internal static void ConfigureShadowsIfEnabled() {
            if (UsesNettle()) {
                ConfigureShadows();
            }
        }

        internal static UnityEngine.Object QualitySettingsAsset =>
            AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset").FirstOrDefault();

        internal static void VisitShadowSettings(SerializedObject quality,
            Action<SerializedProperty, RenderPipelineAsset, string> visit) {
            var levels = quality.FindProperty("m_QualitySettings");
            for (int i = 0; levels != null && i < levels.arraySize; i++) {
                var level = levels.GetArrayElementAtIndex(i);
                var pipeline = level.FindPropertyRelative("customRenderPipeline")?.objectReferenceValue as RenderPipelineAsset
                    ?? GraphicsSettings.defaultRenderPipeline;
                if (pipeline == null) {
                    continue;
                }

                var sphereProperty = pipeline.GetType().FullName switch {
                    "UnityEngine.Rendering.HighDefinition.HDRenderPipelineAsset" => "m_ShouldUseConservativeEnclosingSphere",
                    "UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset" => "m_ConservativeEnclosingSphere",
                    _ => null
                };
                if (sphereProperty != null) {
                    visit(level, pipeline, sphereProperty);
                }
            }
        }

        internal static bool CanEditPipeline(RenderPipelineAsset pipeline) =>
            AssetDatabase.GetAssetPath(pipeline).StartsWith("Assets/", StringComparison.Ordinal) &&
            AssetDatabase.IsOpenForEdit(pipeline);

        internal static bool ConfigureShadows(bool fixOffset = true, bool fixSphere = true) {
            var file = QualitySettingsAsset;
            if (file == null) {
                return false;
            }

            var changed = false;
            using var quality = new SerializedObject(file);
            VisitShadowSettings(quality, (level, pipeline, sphereProperty) => {
                var offset = level.FindPropertyRelative("shadowNearPlaneOffset");
                if (fixOffset && offset != null) {
                    offset.floatValue = 0;
                }

                // Configure assets owned by the project. Registry and Git packages stay read-only.
                if (!fixSphere || !CanEditPipeline(pipeline)) {
                    return;
                }

                using var settings = new SerializedObject(pipeline);
                var sphere = settings.FindProperty(sphereProperty);
                if (sphere != null && !sphere.boolValue) {
                    sphere.boolValue = true;
                    settings.ApplyModifiedPropertiesWithoutUndo();
                    AssetDatabase.SaveAssetIfDirty(pipeline);
                    changed = true;
                }
            });

            if (quality.ApplyModifiedPropertiesWithoutUndo()) {
                AssetDatabase.SaveAssetIfDirty(file);
                changed = true;
            }
            return changed;
        }
    }
}
