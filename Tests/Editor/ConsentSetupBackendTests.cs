using System.IO;
using NUnit.Framework;
using RiseOn.Consent.Editor;
using RiseOn.Core.Editor;
using RiseOn.Core.TestSupport;
using UnityEditor;

namespace RiseOn.Consent.Tests {
    [Category("UnityRequired")]
    public sealed class ConsentSetupBackendTests {
        [Test]
        public void OfflineValidationChecksBothMobileTargetsRegardlessOfActiveBuildTarget() {
            const string path = ConsentSetupBackend.SettingsPath;
            if (File.Exists(path) || File.Exists(path + ".meta") || Directory.Exists(path) ||
                SettingsAssetUtility.FindPath<ConsentSettings>(ConsentSettings.ResourceName) != null)
                Assert.Ignore("This test requires a project without Consent settings.");

            using var guard = new FileGuard(path);
            var backend = new ConsentSetupBackend();
            Assert.Throws<System.InvalidOperationException>(() => backend.Apply(ConsentSetupAction.Create));
            Assert.That(File.Exists(path), Is.False);
            var settings = ConsentSettingsProvider.LoadOrCreate();
            settings.adMobAppIdAndroid = "ca-app-pub-111~222";
            settings.adMobAppIdIOS = "invalid";
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssetIfDirty(settings);
            Assert.Throws<System.InvalidOperationException>(() => backend.Preview(ConsentSetupAction.Validate));
            settings.adMobAppIdIOS = "ca-app-pub-333~444";
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssetIfDirty(settings);
            Assert.That(backend.Preview(ConsentSetupAction.Validate), Is.Empty);
        }
    }
}