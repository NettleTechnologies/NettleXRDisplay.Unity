using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.PackageManager;
using UnityEditor.XR.Management;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Nettle.XR {
    internal sealed class NettleXRBuild : XRBuildHelper<NettleXRSettings> {
        public override string BuildSettingsKey => "Nettle.XR.Display.Settings";

        private static bool UsesNettle(BuildReport report) {
            if (report.summary.platform != BuildTarget.StandaloneWindows64) {
                return false;
            }

            return NettleXRProjectSetup.UsesNettle();
        }

        public override void OnPreprocessBuild(BuildReport report) {
            if (!UsesNettle(report)) {
                return;
            }

            NettleXRProjectSetup.ConfigureShadowsIfEnabled();
            base.OnPreprocessBuild(report);
            var sdk = PackageInfo.FindForAssetPath("Packages/com.antilatency.sdk/package.json");
            if (sdk != null && sdk.version != "4.6.2") {
                UnityEngine.Debug.LogWarning($"[NettleXR] Antilatency SDK {sdk.version} found. Reference SDK is 4.6.2.");
            }
        }

        public override void OnPostprocessBuild(BuildReport report) {
            base.OnPostprocessBuild(report);
            if (!UsesNettle(report)) {
                return;
            }

            var exe = Path.GetFullPath(report.summary.outputPath);
            var playerRoot = Path.GetDirectoryName(exe);
            var data = Path.Combine(playerRoot, Path.GetFileNameWithoutExtension(exe) + "_Data");
            var subsystems = Path.Combine(data, "UnitySubsystems", "NettleXRDisplay");
            var package = PackageInfo.FindForAssetPath("Packages/com.nettle.xr.display/package.json");
            Directory.CreateDirectory(subsystems);
            File.Copy(Path.Combine(package.resolvedPath, "Runtime", "UnitySubsystemsManifest.json"),
                Path.Combine(subsystems, "UnitySubsystemsManifest.json"), true);

            var box = Path.GetFullPath(Path.Combine("NettleXR", "NettleBox"));
            var boxSdk = NettleXRSettings.NettleBoxSdkDirectory(box);
            if (!Directory.Exists(boxSdk)) {
                return;
            }

            var outputBox = Path.Combine(playerRoot, "NettleXR", "NettleBox");
            foreach (var source in Directory.EnumerateFiles(boxSdk, "*.dll", SearchOption.AllDirectories)) {
                var destination = Path.Combine(outputBox, Path.GetRelativePath(boxSdk, source));
                Directory.CreateDirectory(Path.GetDirectoryName(destination));
                CopyIfDifferentPath(source, destination);
            }
        }

        private static void CopyIfDifferentPath(string source, string destination) {
            if (!string.Equals(source, destination, System.StringComparison.OrdinalIgnoreCase)) {
                File.Copy(source, destination, true);
            }
        }
    }
}
