using System.Collections.Generic;
using UnityEditor;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;

namespace Nettle.XR {
    internal sealed class NettleXRPackage : IXRPackage {
        private sealed class LoaderMetadata : IXRLoaderMetadata {
            public string loaderName => "Nettle XR Display";
            public string loaderType => typeof(NettleXRLoader).FullName;
            public List<BuildTargetGroup> supportedBuildTargets { get; } = new() { BuildTargetGroup.Standalone };
        }

        private sealed class PackageMetadata : IXRPackageMetadata {
            public string packageName => "Nettle XR Display";
            public string packageId => "com.nettle.xr.display";
            public string settingsType => typeof(NettleXRSettings).FullName;
            public List<IXRLoaderMetadata> loaderMetadata { get; } = new() { new LoaderMetadata() };
        }

        public IXRPackageMetadata metadata { get; } = new PackageMetadata();

        public bool PopulateNewSettingsInstance(ScriptableObject obj) => obj is NettleXRSettings;
    }
}
