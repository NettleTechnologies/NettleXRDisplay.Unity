using System.Runtime.InteropServices;
using UnityEngine;

namespace Nettle {
    /// <summary>
    /// Managed bridge to NettleXRDisplay.dll. The application pushes per-eye camera-local poses and
    /// projection tangents every frame; the native provider hands them to Unity in
    /// PopulateNextFrameDesc. Poses are relative to the XR camera transform (the device anchor) in
    /// Unity coordinates.
    /// </summary>
    public static class NettleXRDisplayBridge {
        [DllImport("NettleXRDisplay")]
        private static extern void NettleXRSetEyes(float[] leftPose, float[] rightPose, float[] leftProj, float[] rightProj, float separation);

        [DllImport("NettleXRDisplay")]
        private static extern void NettleXRSetTextureSize(int width, int height);

        [DllImport("NettleXRDisplay")]
        private static extern void NettleXRSetCulling(float left, float right, float top, float bottom);

        [DllImport("NettleXRDisplay")]
        private static extern void NettleXRClearCulling();

        [DllImport("NettleXRDisplay")]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool NettleXRIsLoaded();

        private static readonly float[] _leftPose = new float[7];
        private static readonly float[] _rightPose = new float[7];
        private static readonly float[] _leftProj = new float[4];
        private static readonly float[] _rightProj = new float[4];

        public static bool IsLoaded {
            get {
                try {
                    return NettleXRIsLoaded();
                }
                catch (System.DllNotFoundException) {
                    return false;
                }
            }
        }

        /// <summary>
        /// Pushes per-eye state to the provider. Poses are camera-local (device anchor space),
        /// projection tangents are (left, right, top, bottom) tangents of the half angles, with
        /// left/bottom negative.
        /// </summary>
        public static void SetEyes(Pose leftEyeLocal, Pose rightEyeLocal, Vector4 leftTangents, Vector4 rightTangents, float separation) {
            WritePose(_leftPose, leftEyeLocal);
            WritePose(_rightPose, rightEyeLocal);
            WriteTangents(_leftProj, leftTangents);
            WriteTangents(_rightProj, rightTangents);
            NettleXRSetEyes(_leftPose, _rightPose, _leftProj, _rightProj, separation);
        }

        public static void SetTextureSize(int width, int height) {
            NettleXRSetTextureSize(width, height);
        }

        /// <summary>Explicit symmetric culling frustum (tangents l,r,t,b) for off-axis; overrides the eye-union fallback.</summary>
        public static void SetCulling(Vector4 tangents) {
            NettleXRSetCulling(tangents.x, tangents.y, tangents.z, tangents.w);
        }

        public static void ClearCulling() {
            NettleXRClearCulling();
        }

        private static void WritePose(float[] target, Pose pose) {
            target[0] = pose.position.x;
            target[1] = pose.position.y;
            target[2] = pose.position.z;
            target[3] = pose.rotation.x;
            target[4] = pose.rotation.y;
            target[5] = pose.rotation.z;
            target[6] = pose.rotation.w;
        }

        private static void WriteTangents(float[] target, Vector4 tangents) {
            target[0] = tangents.x;
            target[1] = tangents.y;
            target[2] = tangents.z;
            target[3] = tangents.w;
        }
    }
}
