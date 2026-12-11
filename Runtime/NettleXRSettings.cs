using System;
using System.IO;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.XR.Management;

[assembly: InternalsVisibleTo("Nettle.XR.Display.Editor")]

namespace Nettle.XR {
    [XRConfigurationData("Nettle XR Display", SettingsKey)]
    public sealed class NettleXRSettings : ScriptableObject {
        internal const string SettingsKey = "Nettle.XR.Display.Settings";
        internal const string PlayModeDeviceProperty = nameof(_playModeDevice);
        internal const string TrackingPredictionProperty = nameof(_trackingPredictionMs);

        internal enum Device {
            Off = 0, NettleBox = 1, NettleDesk = 2, Auto = 3
        }
        internal enum PredictionMode {
            Fixed, Auto
        }
        private enum PanelSize {
            PhysicalSize, NormalizeHeightToOneMeter
        }

        [UnityEngine.Serialization.FormerlySerializedAs("playModeDevice")]
        [SerializeField, Tooltip("Device selection for Play Mode. Windows Players use Auto.")]
        private Device _playModeDevice = Device.Auto;

        [UnityEngine.Serialization.FormerlySerializedAs("panelSize")]
        [SerializeField, Tooltip("Use the physical panel size or map its height to one Unity unit at scale 1. The aspect ratio is preserved.")]
        private PanelSize _panelSize = PanelSize.PhysicalSize;

        internal bool NormalizePanelHeight => _panelSize == PanelSize.NormalizeHeightToOneMeter;

        internal const float DefaultTrackingPredictionMs = 35f;

        [UnityEngine.Serialization.FormerlySerializedAs("trackingPredictionMode")]
        [SerializeField, Tooltip("Auto adjusts the prediction using foreground stereo display timings.")]
        private PredictionMode _trackingPredictionMode = PredictionMode.Fixed;

        [UnityEngine.Serialization.FormerlySerializedAs("trackingPredictionMs")]
        [SerializeField, Min(0f)]
        [Tooltip("Prediction horizon in Fixed mode and initial fallback in Auto. Set to 0 for no forward prediction.")]
        private float _trackingPredictionMs = DefaultTrackingPredictionMs;

        [UnityEngine.Serialization.FormerlySerializedAs("illumetryImageCorrection")]
        [SerializeField, Tooltip("Apply calibrated LCD overdrive and the glasses polarization profile on ILLUMETRY IO / NettleDesk when available.")]
        private bool _illumetryImageCorrection = true;

        [UnityEngine.Serialization.FormerlySerializedAs("illumetryStylus")]
        [SerializeField, Tooltip("Track the ILLUMETRY IO stylus using the optional Antilatency Hardware Extension Interface module.")]
        private bool _illumetryStylus;

        internal bool IllumetryImageCorrection => _illumetryImageCorrection;
        internal bool IllumetryStylus => _illumetryStylus;

        internal bool AutoTrackingPrediction => _trackingPredictionMode == PredictionMode.Auto;
        internal float InitialTrackingPredictionMs => _trackingPredictionMs;

        [Serializable]
        private struct Baseline {
            [UnityEngine.Serialization.FormerlySerializedAs("centerMeters")]
            public Vector3 CenterMeters;
            [UnityEngine.Serialization.FormerlySerializedAs("eyeSeparationMeters")]
            [Min(.001f)] public float EyeSeparationMeters;

            public float[] ToNative() =>
                new[] { CenterMeters.x, CenterMeters.y, CenterMeters.z, EyeSeparationMeters };
        }

        [UnityEngine.Serialization.FormerlySerializedAs("nettleBoxBaseline")]
        [SerializeField]
        private Baseline _nettleBoxBaseline = new() {
            CenterMeters = new Vector3(0, 0, -1.2f),
            EyeSeparationMeters = .06f
        };
        [UnityEngine.Serialization.FormerlySerializedAs("nettleDeskBaseline")]
        [SerializeField]
        private Baseline _nettleDeskBaseline = new() {
            CenterMeters = new Vector3(0, 0, -.6f),
            EyeSeparationMeters = .06f
        };

#if UNITY_EDITOR
        internal static string NettleBoxSdkDirectory(string fallback) {
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(
                "Packages/com.nettle.xr.nettlebox-sdk/package.json");
            return package == null ? fallback : Path.Combine(package.resolvedPath, "SDK~", "Windows", "x86_64");
        }
#endif

        internal float[] BoxBaseline => _nettleBoxBaseline.ToNative();
        internal float[] DeskBaseline => _nettleDeskBaseline.ToNative();
        internal static NettleXRSettings Current {
            get {
#if UNITY_EDITOR
                UnityEditor.EditorBuildSettings.TryGetConfigObject(SettingsKey, out NettleXRSettings settings);
                return settings;
#else
                var settings = Resources.FindObjectsOfTypeAll<NettleXRSettings>();
                return settings.Length == 0 ? null : settings[0];
#endif
            }
        }

        internal static Device PlayModeDevice => Current?._playModeDevice ?? Device.Auto;
    }
}
