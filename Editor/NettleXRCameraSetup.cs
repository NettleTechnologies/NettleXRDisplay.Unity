using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Nettle.XR {
    [InitializeOnLoad]
    internal static class NettleXRCameraSetup {
        static NettleXRCameraSetup() {
            QueueSetup();
            EditorSceneManager.sceneOpened += (_, _) => QueueSetup();
            ObjectChangeEvents.changesPublished += OnObjectsChanged;
        }

        private static void OnObjectsChanged(ref ObjectChangeEventStream stream) {
            for (int i = 0; i < stream.length; i++) {
                if (stream.GetEventType(i) is ObjectChangeKind.CreateGameObjectHierarchy or
                    ObjectChangeKind.ChangeGameObjectStructure or ObjectChangeKind.ChangeGameObjectStructureHierarchy) {
                    QueueSetup();
                    return;
                }
            }
        }

        private static void QueueSetup() {
            EditorApplication.delayCall -= AttachSettings;
            EditorApplication.delayCall += AttachSettings;
        }

        private static void AttachSettings() {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !NettleXRProjectSetup.UsesNettle()) {
                return;
            }

            var cameras = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var camera in cameras) {
                var scene = camera.gameObject.scene;
                if (!scene.isLoaded || EditorSceneManager.IsPreviewScene(scene) ||
                    (camera.gameObject.hideFlags & HideFlags.DontSave) != 0 ||
                    camera.TryGetComponent<NettleXRCamera>(out _)) {
                    continue;
                }

                Undo.AddComponent<NettleXRCamera>(camera.gameObject);
            }
        }
    }
}
