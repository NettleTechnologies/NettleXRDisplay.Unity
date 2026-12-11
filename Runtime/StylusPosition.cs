using UnityEngine;

namespace Nettle.XR {
    [DisallowMultipleComponent, AddComponentMenu("NettleXR/Stylus Position")]
    public sealed class StylusPosition : MonoBehaviour {
        [UnityEngine.Serialization.FormerlySerializedAs("stylusIndex")]
        [SerializeField, Min(0), Tooltip("Initial slot when Stylus ID is zero. Slots are ordered by device ID.")]
        private int _stylusIndex;

        [UnityEngine.Serialization.FormerlySerializedAs("stylusId")]
        [SerializeField, Tooltip("Device ID shown in Scene View. Zero selects by the initial index.")]
        private long _stylusId;

        private long _boundId;
        private bool _reportedCircularReference;

        public NettleStylusState State {
            get; private set;
        }
        public bool IsConnected {
            get; private set;
        }

        private void LateUpdate() {
            var id = _stylusId > 0 ? _stylusId : _boundId;
            IsConnected = id > 0
                ? NettleXR.TryGetStylusState(id, out var state)
                : NettleXR.TryGetStylusAt(_stylusIndex, out state);
            State = state;
            if (!IsConnected) {
                return;
            }

            _boundId = state.Id;
            if (!state.IsTracked) {
                return;
            }

            var reference = NettleXR.PoseReference();
            if (reference != null && reference.IsChildOf(transform)) {
                if (!_reportedCircularReference) {
                    Debug.LogWarning("[NettleXR] Stylus Position cannot move the panel reference or its parent.", this);
                }

                _reportedCircularReference = true;
                return;
            }

            _reportedCircularReference = false;
            var pose = state.WorldPose;
            transform.SetPositionAndRotation(pose.position, pose.rotation);
        }

        private void OnValidate() => _boundId = 0;

        private void OnDisable() {
            _boundId = 0;
            IsConnected = false;
            State = default;
        }
    }
}
