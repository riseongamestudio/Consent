using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RiseOn.Consent.Editor;
using RiseOn.Consent.Editor.Adapters;
using RiseOn.Utils.Editor;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.TestTools;

namespace RiseOn.Consent.Tests {
    internal sealed class ConsentBuildChecksTests {
        private string root;
        private ConsentSettings settings;
        private ConsentSettings sdk;
        private ConsentAdapter[] adapters;
        private SdkAdapter adapter;

        [UnitySetUp]
        public IEnumerator Setup() {
            Assert.That(SettingsAssetUtils.FindPath<ConsentSettings>(ConsentSettings.ResourceName), Is.Null, "Run build checks in a clean test project without Consent settings.");
            root = "Assets/ConsentBuildChecks-" + Guid.NewGuid().ToString("N");
            Directory.CreateDirectory(root + "/Resources");
            AssetDatabase.Refresh();
            settings = ScriptableObject.CreateInstance<ConsentSettings>();
            settings.adMobAppIdAndroid = "ca-app-pub-111~222";
            settings.adMobAppIdIOS = "ca-app-pub-333~444";
            AssetDatabase.CreateAsset(settings, root + "/Resources/" + ConsentSettings.ResourceName + ".asset");
            sdk = ScriptableObject.CreateInstance<ConsentSettings>();
            AssetDatabase.CreateAsset(sdk, root + "/SdkSettings.asset");
            adapters = (ConsentAdapter[]) ConsentAdapter.All.Clone();
            adapter = new SdkAdapter(sdk);
            for (var i = 0; i < ConsentAdapter.All.Length; i++) ConsentAdapter.All[i] = adapter;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Cleanup() {
            if (adapters != null) Array.Copy(adapters, ConsentAdapter.All, adapters.Length);
            if (root != null) AssetDatabase.DeleteAsset(root);
            yield return null;
            Undo.ClearAll();
        }

        [TestCase(BuildTarget.Android, "", false)]
        [TestCase(BuildTarget.iOS, "", false)]
        [TestCase(BuildTarget.Android, "", true)]
        [TestCase(BuildTarget.iOS, "", true)]
        [TestCase(BuildTarget.Android, "different", false)]
        [TestCase(BuildTarget.iOS, "different", false)]
        [TestCase(BuildTarget.Android, "matching", false)]
        [TestCase(BuildTarget.iOS, "matching", false)]
        [TestCase(BuildTarget.Android, "matching", true)]
        [TestCase(BuildTarget.iOS, "matching", true)]
        public void PrebuildValidationNeverWritesSdkSettings(BuildTarget target, string ids, bool invalidPolicy) {
            sdk.adMobAppIdAndroid = ids is "matching" ? settings.AdMobAppIdAndroid : ids;
            sdk.adMobAppIdIOS = ids is "matching" ? settings.AdMobAppIdIOS : ids;
            if (invalidPolicy) settings.privacyPolicyUrl = "";
            EditorUtility.SetDirty(settings);
            EditorUtility.SetDirty(sdk);
            AssetDatabase.SaveAssets();
            var sdkPath = AssetDatabase.GetAssetPath(sdk);
            var ownPath = AssetDatabase.GetAssetPath(settings);
            var sdkBytes = File.ReadAllBytes(sdkPath);
            var ownBytes = File.ReadAllBytes(ownPath);
            var android = sdk.adMobAppIdAndroid;
            var ios = sdk.adMobAppIdIOS;

            if (ids is "matching" && !invalidPolicy) Assert.DoesNotThrow(() => ConsentChecks.Validate(target));
            else {
                var error = Assert.Throws<BuildFailedException>(() => ConsentChecks.Validate(target));
                if (ids.Length is 0) Assert.That(error.Message, Does.Contain("no AdMob"));
                if (invalidPolicy) Assert.That(error.Message, Does.Contain("privacy policy URL is empty"));
            }

            Assert.That(adapter.SyncCalls, Is.Zero);
            Assert.That(sdk.adMobAppIdAndroid, Is.EqualTo(android));
            Assert.That(sdk.adMobAppIdIOS, Is.EqualTo(ios));
            Assert.That(EditorUtility.IsDirty(sdk), Is.False);
            Assert.That(EditorUtility.IsDirty(settings), Is.False);
            AssetDatabase.SaveAssets();
            Assert.That(File.ReadAllBytes(sdkPath), Is.EqualTo(sdkBytes));
            Assert.That(File.ReadAllBytes(ownPath), Is.EqualTo(ownBytes));
        }

        [Test]
        public void ExplicitFixFillsOnlyEmptySdkIdsAndCanBeUndone() {
            sdk.adMobAppIdAndroid = "";
            sdk.adMobAppIdIOS = "ca-app-pub-555~666";
            EditorUtility.SetDirty(sdk);
            AssetDatabase.SaveAssets();
            var issues = adapter.Issues(settings).ToArray();
            var empty = issues.Single(issue => issue.Target is BuildTarget.Android);
            Assert.That(empty.Blocking, Is.True);
            Assert.That(empty.FixLabel, Is.EqualTo("Fill empty IDs"));
            Assert.That(empty.Message, Does.Contain("existing IDs stay unchanged"));
            Assert.That(adapter.SyncCalls, Is.Zero);
            empty.Fix();
            Assert.That(adapter.SyncCalls, Is.EqualTo(1));
            Assert.That(sdk.adMobAppIdAndroid, Is.EqualTo(settings.AdMobAppIdAndroid));
            Assert.That(sdk.adMobAppIdIOS, Is.EqualTo("ca-app-pub-555~666"));
            Undo.FlushUndoRecordObjects();
            Undo.PerformUndo();
            Assert.That(sdk.adMobAppIdAndroid, Is.Empty);
            Assert.That(sdk.adMobAppIdIOS, Is.EqualTo("ca-app-pub-555~666"));
        }

        [Test]
        public void AbsentSdkDoesNotRequireAppIds() {
            Assert.That(new SdkAdapter(null).Issues(settings), Is.Empty);
        }

        private sealed class SdkAdapter : ConsentAdapter {
            private readonly ConsentSettings sdk;
            public int SyncCalls { get; private set; }
            public override string Name => "Test SDK";

            public SdkAdapter(ConsentSettings sdk) {
                this.sdk = sdk;
            }

            public override IEnumerable<SettingsIssue> Issues(ConsentSettings settings) {
                return AppIds(sdk ? new SerializedObject(sdk) : null, nameof(ConsentSettings.adMobAppIdAndroid), nameof(ConsentSettings.adMobAppIdIOS), settings, "Test SDK settings");
            }

            public override void Sync(ConsentSettings settings, bool emptyOnly = false) {
                SyncCalls++;
                SyncAppIds(new SerializedObject(sdk), nameof(ConsentSettings.adMobAppIdAndroid), nameof(ConsentSettings.adMobAppIdIOS), settings, emptyOnly);
            }
        }
    }
}