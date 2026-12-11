using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Management;

namespace Nettle.XR {
    public enum NettleDevice {
        Unknown = 0, NettleBox = 1, NettleDesk = 2
    }
    public enum NettleTrackingState {
        Default = 0, Tracked = 1, Held = 2
    }
    public enum NettleDisplayFormat {
        Unknown = 0, TopBottomFramePacked = 1
    }

    public readonly struct NettleDisplayFrame {
        public ulong TrackingSequence {
            get;
        }
        public double LastTrackedAgeSeconds {
            get;
        }
        public NettleDevice Device {
            get;
        }
        public NettleTrackingState Tracking {
            get;
        }
        public NettleDisplayFormat Format => NettleDisplayFormat.TopBottomFramePacked;
        public Vector2 PhysicalSizeMeters {
            get;
        }
        public Vector2 LocalSize {
            get;
        }
        public float LocalUnitsPerMeter {
            get;
        }
        public Vector2Int EyeResolution {
            get;
        }
        public Vector2Int PackedResolution {
            get;
        }
        public float PackedRefreshHz {
            get;
        }
        public Matrix4x4 PanelToWorld {
            get;
        }
        public Matrix4x4 PanelMetersToWorld =>
            PanelToWorld * Matrix4x4.Scale(Vector3.one * LocalUnitsPerMeter);
        public Matrix4x4 WorldToPanelMeters => PanelMetersToWorld.inverse;
        public Vector3 LeftEyeInPanel {
            get;
        }
        public Vector3 RightEyeInPanel {
            get;
        }
        public Vector3 HeadInPanel => (LeftEyeInPanel + RightEyeInPanel) * .5f;
        public Vector3 LeftEyeWorld => PanelToWorld.MultiplyPoint3x4(LeftEyeInPanel);
        public Vector3 RightEyeWorld => PanelToWorld.MultiplyPoint3x4(RightEyeInPanel);
        public Vector3 HeadWorld => PanelToWorld.MultiplyPoint3x4(HeadInPanel);
        public bool HasHeadRotation {
            get;
        }
        public Quaternion HeadRotationInPanel {
            get;
        }
        public Quaternion HeadRotationWorld => PanelToWorld.rotation * HeadRotationInPanel;

        internal NettleDisplayFrame(in NettleNativeFrame native, Matrix4x4 panelToWorld) {
            TrackingSequence = native.TrackingSequence;
            LastTrackedAgeSeconds = native.LastTrackedSeconds;
            Device = native.Device;
            Tracking = native.Tracking;
            PhysicalSizeMeters = native.PhysicalMeters;
            LocalSize = native.LocalSize;
            LocalUnitsPerMeter = native.LocalUnitsPerMeter;
            EyeResolution = new Vector2Int(native.EyeWidth, native.EyeHeight);
            PackedResolution = new Vector2Int(native.PackedWidth, native.PackedHeight);
            PackedRefreshHz = native.PackedRefreshHz;
            PanelToWorld = panelToWorld;
            LeftEyeInPanel = native.Left;
            RightEyeInPanel = native.Right;
            HasHeadRotation = native.HasHeadRotation != 0;
            HeadRotationInPanel = native.HeadRotation;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct NettleNativeFrame {
        internal ulong TrackingSequence;
        internal double LastTrackedSeconds;
        internal Vector3 Left, Right;
        internal Quaternion HeadRotation;
        internal Vector2 PhysicalMeters, LocalSize;
        internal float LocalUnitsPerMeter, PackedRefreshHz;
        internal NettleDevice Device;
        internal NettleTrackingState Tracking;
        internal int HasHeadRotation, EyeWidth, EyeHeight, PackedWidth, PackedHeight, Reserved;
    }

    /// <summary>Latest stereo frame timing and its exponential moving averages, in milliseconds.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public readonly struct NettleFrameTiming {
        private readonly uint _submittedSamples, _trackingPresentSamples, _displaySamples, _trackingDisplaySamples;
        private readonly double _trackingPresentMs, _averageTrackingPresentMs;
        private readonly double _presentMs, _averagePresentMs, _trackingMs, _averageTrackingMs;
        private readonly double _ageSeconds, _displayAgeSeconds;

        public uint SubmittedSampleCount => _submittedSamples;
        public uint TrackingToPresentSampleCount => _trackingPresentSamples;
        public uint DisplaySampleCount => _displaySamples;
        public uint TrackingToDisplaySampleCount => _trackingDisplaySamples;
        public bool HasTrackingToPresentTiming => _trackingPresentSamples != 0;
        public bool HasDisplayTiming => _displaySamples != 0;
        public bool HasTrackingToDisplayTiming => _trackingDisplaySamples != 0;
        public double TrackingToPresentMs => HasTrackingToPresentTiming ? _trackingPresentMs : double.NaN;
        public double AverageTrackingToPresentMs => HasTrackingToPresentTiming ? _averageTrackingPresentMs : double.NaN;
        public double PresentToDisplayMs => HasDisplayTiming ? _presentMs : double.NaN;
        public double AveragePresentToDisplayMs => HasDisplayTiming ? _averagePresentMs : double.NaN;
        public double TrackingToDisplayMs => HasTrackingToDisplayTiming ? _trackingMs : double.NaN;
        public double AverageTrackingToDisplayMs => HasTrackingToDisplayTiming ? _averageTrackingMs : double.NaN;
        public double SampleAgeSeconds => _ageSeconds;
        public double DisplaySampleAgeSeconds => HasDisplayTiming ? _displayAgeSeconds : double.NaN;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct NettleNativeStylus {
        internal Vector3 Position;
        internal Quaternion Rotation;
        internal int Tracked;
        internal int Pressed;
    }

    [StructLayout(LayoutKind.Sequential, Size = 48)]
    internal struct NettleNativeIdentifiedStylus {
        internal long Id;
        internal NettleNativeStylus State;
    }

    public readonly struct NettleStylusState {
        /// <summary>Device identifier, persistent when the SDK publishes a hardware serial.</summary>
        public long Id {
            get;
        }
        public bool IsTracked {
            get;
        }
        public bool IsPressed {
            get;
        }
        public Pose PoseInPanelMeters {
            get;
        }
        public Pose WorldPose {
            get;
        }

        internal NettleStylusState(in NettleNativeIdentifiedStylus sample, in NettleDisplayFrame frame) {
            Id = sample.Id;
            var native = sample.State;
            IsTracked = native.Tracked != 0;
            IsPressed = native.Pressed != 0;
            PoseInPanelMeters = new Pose(native.Position, native.Rotation);
            WorldPose = IsTracked
                ? new Pose(frame.PanelMetersToWorld.MultiplyPoint3x4(native.Position),
                    frame.PanelToWorld.rotation * native.Rotation)
                : Pose.identity;
        }
    }

    public static class NettleXR {
        private static NettleNativeIdentifiedStylus[] _stylusSamples = new NettleNativeIdentifiedStylus[4];
        /// <summary>Reads the latest display and tracking sample. Call on the Unity main thread.</summary>
        public static bool TryGetFrame(out NettleDisplayFrame frame) {
            frame = default;
            if (XRGeneralSettings.Instance?.Manager?.activeLoader is not NettleXRLoader loader ||
                loader.GetLoadedSubsystem<XRDisplaySubsystem>() is not { running: true }) {
                return false;
            }

            var panel = NettleDisplay.Active;
            var camera = NettleDisplay.ResolveRenderCamera(panel);
            if (camera == null || NettleXRReadDisplayFrame(out var native) == 0) {
                return false;
            }

            frame = new NettleDisplayFrame(native, loader.PanelToWorld(camera));
            return true;
        }

        /// <summary>Reads the first connected ILLUMETRY IO stylus on the main thread.</summary>
        public static bool TryGetStylusState(out NettleStylusState state) => TryGetStylusAt(0, out state);

        /// <summary>Reads a connected stylus by its current index, ordered by device ID.</summary>
        public static bool TryGetStylusAt(int index, out NettleStylusState state) {
            state = default;
            if (index < 0 || !TryGetFrame(out var frame) || index >= ReadStylusSamples()) {
                return false;
            }

            state = new NettleStylusState(_stylusSamples[index], frame);
            return true;
        }

        /// <summary>Reads a connected stylus by ID on the main thread.</summary>
        public static bool TryGetStylusState(long id, out NettleStylusState state) {
            state = default;
            if (!TryGetFrame(out var frame)) {
                return false;
            }

            var count = ReadStylusSamples();
            for (var i = 0; i < count; ++i) {
                if (_stylusSamples[i].Id != id) {
                    continue;
                }

                state = new NettleStylusState(_stylusSamples[i], frame);
                return true;
            }
            return false;
        }

        /// <summary>Replaces the supplied list with connected styluses in ID order. Call on the main thread.</summary>
        public static int GetStylusStates(List<NettleStylusState> states) {
            if (states == null) {
                throw new ArgumentNullException(nameof(states));
            }

            states.Clear();
            if (TryGetFrame(out var frame)) {
                FillStylusStates(frame, states);
            }

            return states.Count;
        }

        internal static void FillStylusStates(in NettleDisplayFrame frame, List<NettleStylusState> states) {
            states.Clear();
            var count = ReadStylusSamples();
            for (var i = 0; i < count; ++i) {
                states.Add(new NettleStylusState(_stylusSamples[i], frame));
            }
        }

        private static int ReadStylusSamples() {
            var count = NettleXRReadStyluses(_stylusSamples, _stylusSamples.Length);
            if (count <= _stylusSamples.Length) {
                return count;
            }

            Array.Resize(ref _stylusSamples, count);
            return Math.Min(NettleXRReadStyluses(_stylusSamples, count), count);
        }

        internal static Transform PoseReference() {
            var panel = NettleDisplay.Active;
            if (panel != null && panel.RenderCamera != null && panel.TryGetWorldPose(out _, out _)) {
                return panel.transform;
            }

            return Camera.main?.transform;
        }

        /// <summary>Reads the latest stereo timing when available. Call on the Unity main thread.</summary>
        public static bool TryGetFrameTiming(out NettleFrameTiming timing) {
            timing = default;
            return XRGeneralSettings.Instance?.Manager?.activeLoader is NettleXRLoader loader &&
                loader.GetLoadedSubsystem<XRDisplaySubsystem>() is { running: true } &&
                NettleXRReadFrameTiming(out timing) != 0;
        }

        /// <summary>Reads the active tracking prediction horizon in milliseconds on the Unity main thread.</summary>
        public static bool TryGetTrackingPrediction(out float milliseconds) {
            milliseconds = 0;
            if (XRGeneralSettings.Instance?.Manager?.activeLoader is not NettleXRLoader loader ||
                loader.GetLoadedSubsystem<XRDisplaySubsystem>() is not { running: true }) {
                return false;
            }

            milliseconds = NettleXRReadTrackingPrediction();
            return true;
        }

        [DllImport("NettleXRDisplay")]
        private static extern int NettleXRReadDisplayFrame(out NettleNativeFrame frame);

        [DllImport("NettleXRDisplay")]
        private static extern int NettleXRReadStyluses([Out] NettleNativeIdentifiedStylus[] states, int capacity);

        [DllImport("NettleXRDisplay")]
        private static extern int NettleXRReadFrameTiming(out NettleFrameTiming timing);

        [DllImport("NettleXRDisplay")]
        private static extern float NettleXRReadTrackingPrediction();
    }
}
