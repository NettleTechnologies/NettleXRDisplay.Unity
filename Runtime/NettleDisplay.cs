using System.Collections.Generic;
using UnityEngine;

namespace Nettle.XR {
    [ExecuteAlways, DisallowMultipleComponent, AddComponentMenu("NettleXR/Nettle Display")]
    public sealed class NettleDisplay : MonoBehaviour {
        private static readonly List<NettleDisplay> _enabledDisplays = new();

        [UnityEngine.Serialization.FormerlySerializedAs("renderCamera")]
        [SerializeField, Tooltip("The camera that renders this panel. If unset, uses Main Camera.")]
        private Camera _renderCamera;

        [UnityEngine.Serialization.FormerlySerializedAs("previewSize")]
        [SerializeField, Tooltip("Local panel dimensions to draw when hardware data is unavailable.")]
        private Vector2 _previewSize = new(16f / 9f, 1f);

        public Camera RenderCamera => _renderCamera != null ? _renderCamera : Camera.main;
        internal static Camera ResolveRenderCamera(NettleDisplay panel) =>
            panel != null ? panel.RenderCamera : Camera.main;

        public Vector2 PreviewSize => _previewSize;
        public static NettleDisplay Active {
            get {
                foreach (var display in _enabledDisplays) {
                    if (display != null && display.isActiveAndEnabled && Application.IsPlaying(display.gameObject) == Application.isPlaying) {
                        return display;
                    }
                }

                return null;
            }
        }

        private void OnEnable() => _enabledDisplays.Add(this);
        private void OnDisable() => _enabledDisplays.Remove(this);

        internal bool TryGetWorldPose(out Pose pose, out float scale) {
            var rotation = transform.rotation;
            pose = new Pose(transform.position, rotation);
            var matrix = transform.localToWorldMatrix;
            var axes = Matrix4x4.Rotate(rotation);
            scale = matrix.GetColumn(0).magnitude;
            if (!float.IsFinite(scale) || scale < 1e-5f) {
                return false;
            }

            for (var axis = 0; axis < 3; axis++) {
                if ((matrix.GetColumn(axis) / scale - axes.GetColumn(axis)).sqrMagnitude > 1e-8f) {
                    return false;
                }
            }
            return true;
        }
    }
}
