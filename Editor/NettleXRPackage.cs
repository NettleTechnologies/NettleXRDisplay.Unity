using System.Collections.Generic;
using UnityEditor;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;

namespace Nettle {
    /// <summary>
    /// Makes NettleXRLoader show up in the XR Plug-in Management UI (IXRPackage implementers are
    /// discovered by reflection). The packageId must match this package's name, otherwise
    /// XR Plug-in Management tries to install it from the registry when the loader is enabled.
    /// </summary>
    internal class NettleXRPackage : IXRPackage {
        private class LoaderMetadata : IXRLoaderMetadata {
            public string loaderName { get; set; }
            public string loaderType { get; set; }
            public List<BuildTargetGroup> supportedBuildTargets { get; set; }
        }

        private class PackageMetadata : IXRPackageMetadata {
            public string packageName { get; set; }
            public string packageId { get; set; }
            public string settingsType { get; set; }
            public List<IXRLoaderMetadata> loaderMetadata { get; set; }
        }

        private static readonly IXRPackageMetadata s_Metadata = new PackageMetadata {
            packageName = "Nettle XR Display",
            packageId = "com.nettle.xr.display",
            settingsType = typeof(NettleXRSettings).FullName,
            loaderMetadata = new List<IXRLoaderMetadata> {
                new LoaderMetadata {
                    loaderName = "Nettle XR Display",
                    loaderType = typeof(NettleXRLoader).FullName,
                    supportedBuildTargets = new List<BuildTargetGroup> {
                        BuildTargetGroup.Standalone
                    }
                }
            }
        };

        public IXRPackageMetadata metadata => s_Metadata;

        public bool PopulateNewSettingsInstance(ScriptableObject obj) {
            return true;
        }
    }
}
