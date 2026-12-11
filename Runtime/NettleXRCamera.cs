using UnityEngine;

namespace Nettle.XR {
    [DisallowMultipleComponent, RequireComponent(typeof(Camera))]
    [AddComponentMenu("NettleXR/Nettle XR Camera")]
    public sealed class NettleXRCamera : MonoBehaviour {
        public enum OutputMode {
            Mono, Stereo
        }

        [UnityEngine.Serialization.FormerlySerializedAs("mode")]
        [SerializeField, Tooltip("Affects the physical output when this camera is selected by Nettle XR.")]
        private OutputMode _mode;

        [UnityEngine.Serialization.FormerlySerializedAs("initialized")]
        [SerializeField, HideInInspector]
        private bool _initialized;

        public OutputMode Mode {
            get {
                Initialize();
                return _mode;
            }
            set {
                _mode = value;
                _initialized = true;
            }
        }

        /// <summary>Returns the settings for a camera, including a camera created this frame.</summary>
        public static NettleXRCamera GetOrAdd(Camera camera) {
            if (!camera.TryGetComponent<NettleXRCamera>(out var settings)) {
                settings = camera.gameObject.AddComponent<NettleXRCamera>();
            }

            settings.Initialize();
            return settings;
        }

        private void Awake() => Initialize();

        private void Reset() {
            _initialized = false;
            Initialize();
        }

        private void Initialize() {
            if (!_initialized) {
                Mode = CompareTag("MainCamera") ? OutputMode.Stereo : OutputMode.Mono;
            }
        }
    }
}
