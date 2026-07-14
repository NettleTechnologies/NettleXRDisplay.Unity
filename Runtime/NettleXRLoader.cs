using System.Collections.Generic;
using UnityEngine.XR;
using UnityEngine.XR.Management;

namespace Nettle {
    /// <summary>
    /// XR Plug-in Management loader for the Nettle native display provider (NettleXRDisplay.dll).
    /// Creates the XRDisplaySubsystem with id "NettleDisplay" declared in UnitySubsystemsManifest.json.
    /// </summary>
    public class NettleXRLoader : XRLoaderHelper {
        private static readonly List<XRDisplaySubsystemDescriptor> s_DisplayDescriptors = new List<XRDisplaySubsystemDescriptor>();

        public override bool Initialize() {
            CreateSubsystem<XRDisplaySubsystemDescriptor, XRDisplaySubsystem>(s_DisplayDescriptors, "NettleDisplay");
            return GetLoadedSubsystem<XRDisplaySubsystem>() != null;
        }

        public override bool Start() {
            StartSubsystem<XRDisplaySubsystem>();
            return true;
        }

        public override bool Stop() {
            StopSubsystem<XRDisplaySubsystem>();
            return true;
        }

        public override bool Deinitialize() {
            DestroySubsystem<XRDisplaySubsystem>();
            return true;
        }
    }
}
