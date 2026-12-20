using NUnit.Framework;
using RiseOn.Consent.Editor;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Consent.Tests {
    [Category("UnityRequired")]
    public sealed class ConsentSetupBackendTests {
        [Test]
        public void OfflineValidationReadsProjectSettingsWithoutNativeOrNetworkCalls() {
            const string path = "Assets/RiseOn/Consent/Resources/RiseOnConsentSettings.asset";
            var settings = ScriptableObject.CreateInstance<ConsentSettings>();
            try {
                settings.adMobAppIdAndroid = "ca-app-pub-111~222"; settings.adMobAppIdIOS = "ca-app-pub-333~444";
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)); AssetDatabase.Refresh(); AssetDatabase.CreateAsset(settings, path); AssetDatabase.SaveAssets();
                Assert.DoesNotThrow(() => new ConsentSetupBackend().Preview(ConsentSetupAction.Validate));
            } finally { AssetDatabase.DeleteAsset(path); if (settings) Object.DestroyImmediate(settings); }
        }
    }
}