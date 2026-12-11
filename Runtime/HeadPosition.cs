using UnityEngine;

namespace Nettle.XR {
    [DisallowMultipleComponent, AddComponentMenu("NettleXR/Head Position")]
    public sealed class HeadPosition : MonoBehaviour {
        private bool _reportedCircularReference;

        private void LateUpdate() {
            if (!NettleXR.TryGetFrame(out var frame)) {
                return;
            }

            var reference = NettleXR.PoseReference();
            if (reference != null && reference.IsChildOf(transform)) {
                if (!_reportedCircularReference) {
                    Debug.LogWarning("[NettleXR] Head Position cannot move the panel reference or its parent.", this);
                }

                _reportedCircularReference = true;
                return;
            }

            _reportedCircularReference = false;
            if (frame.HasHeadRotation) {
                transform.SetPositionAndRotation(frame.HeadWorld, frame.HeadRotationWorld);
            } else {
                transform.position = frame.HeadWorld;
            }
        }
    }
}
