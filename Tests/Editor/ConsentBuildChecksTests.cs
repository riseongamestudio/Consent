using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RiseOn.Consent.Editor;
using RiseOn.Consent.Editor.Adapters;
using RiseOn.Core.Editor;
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
            Assert.That(SettingsAssetUtility.FindPath<ConsentSettings>(ConsentSettings.ResourceName), Is.Null, "Run build checks in a clean test project without Consent settings.");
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

        [TestCase(BuildTarget.StandaloneWindows64)]
        [TestCase(BuildTarget.StandaloneOSX)]
        [TestCase(BuildTarget.StandaloneLinux64)]
        [TestCase(BuildTarget.WebGL)]
        public void UnsupportedBuildSkipsMobileSettings(BuildTarget target) {
            settings.adMobAppIdAndroid = "";
            settings.adMobAppIdIOS = "invalid";
            settings.privacyPolicyUrl = "";
            Assert.DoesNotThrow(() => ConsentChecks.Validate(target));
            Assert.That(ConsentChecks.Issues(target), Is.Empty);
            AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(settings));
            Assert.DoesNotThrow(() => ConsentChecks.Validate(target));
            Assert.That(ConsentChecks.Issues(target), Is.Empty);
            Assert.That(adapter.SyncCalls, Is.Zero);
        }

        [UnityTest]
        public IEnumerator SharedAppIdRepaintDoesNotCreateSettings() {
            AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(settings));
            yield return null;
            var window = ScriptableObject.CreateInstance<ConsentSettingsTestWindow>();
            try {
                window.sharedAppId = true;
                window.position = new Rect(-20000, -20000, 340, 600);
                window.ShowUtility();
                foreach (var width in new[] { 340, 700 }) {
                    window.position = new Rect(-20000, -20000, width, 600);
                    window.repaints = 0;
                    for (var i = 0; i < 3; i++) {
                        window.SendEvent(new Event { type = EventType.Layout });
                        window.SendEvent(new Event { type = EventType.Repaint });
                        yield return null;
                    }
                    Assert.That(window.error, Is.Null);
                    Assert.That(window.repaints, Is.GreaterThan(0));
                    Assert.That(SettingsAssetUtility.FindPath<ConsentSettings>(ConsentSettings.ResourceName), Is.Null);
                    Assert.That(adapter.SyncCalls, Is.Zero);
                }
            } finally {
                window.Close();
            }
        }

        [UnityTest]
        public IEnumerator SettingsPageCreatesSettingsOnlyWhenClicked() {
            AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(settings));
            yield return null;
            var provider = ConsentSettingsProvider.Create();
            var window = ScriptableObject.CreateInstance<ConsentSettingsTestWindow>();
            var createdPath = "Assets/RiseOn/Consent/Resources/" + ConsentSettings.ResourceName + ".asset";
            try {
                window.provider = provider;
                window.position = new Rect(-20000, -20000, 340, 600);
                window.ShowUtility();
                foreach (var width in new[] { 340, 700 }) {
                    window.maxSize = new Vector2(width, 1000);
                    window.minSize = new Vector2(width, 100);
                    window.position = new Rect(-20000, -20000, width, 600);
                    window.repaints = 0;
                    for (var i = 0; i < 3; i++) {
                        window.SendEvent(new Event { type = EventType.Layout });
                        window.SendEvent(new Event { type = EventType.Repaint });
                        yield return null;
                    }

                    Assert.That(window.error, Is.Null);
                    Assert.That(window.repaints, Is.GreaterThan(0), "The provider must draw in batchmode.");
                    Assert.That(SettingsAssetUtility.FindPath<ConsentSettings>(ConsentSettings.ResourceName), Is.Null, "Opening the page must not create an asset.");
                    Assert.That(window.content.height, Is.GreaterThan(20), "The empty page must offer setup.");
                    Assert.That(window.content.width, Is.EqualTo(width).Within(1));
                    var emptyHeight = window.content.height;
                    Debug.Log("P01_PROVIDER_GEOMETRY target=" + EditorUserBuildSettings.activeBuildTarget + " width=" + width + " content=" + window.content + " window=" + window.position);
                    var click = new Vector2(window.content.xMax - 65, window.content.yMax - 24);
                    window.SendEvent(new Event { type = EventType.MouseDown, mousePosition = click, button = 0 });
                    window.SendEvent(new Event { type = EventType.MouseUp, mousePosition = click, button = 0 });
                    yield return null;

                    Assert.That(window.error, Is.Null);
                    var created = AssetDatabase.LoadAssetAtPath<ConsentSettings>(createdPath);
                    Assert.That(created, Is.Not.Null, "Clicking Create settings must create the Resources asset.");
                    Assert.That(created.PrivacyPolicyUrl(false), Is.EqualTo(ConsentSettings.DefaultPrivacyPolicyUrl));
                    for (var i = 0; i < 3; i++) {
                        window.SendEvent(new Event { type = EventType.Layout });
                        window.SendEvent(new Event { type = EventType.Repaint });
                        yield return null;
                    }
                    Assert.That(window.error, Is.Null);
                    Assert.That(window.content.height, Is.GreaterThan(emptyHeight + 100), "The provider must show the settings fields after creation.");
                    Assert.That(AssetDatabase.FindAssets("t:" + nameof(ConsentSettings)).Select(AssetDatabase.GUIDToAssetPath).Count(path => Path.GetFileNameWithoutExtension(path) is ConsentSettings.ResourceName), Is.EqualTo(1));
                    provider.deactivateHandler?.Invoke();
                    AssetDatabase.DeleteAsset(createdPath);
                    yield return null;
                }
            } finally {
                window.Close();
                provider.deactivateHandler?.Invoke();
                AssetDatabase.DeleteAsset(createdPath);
            }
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

    internal sealed class ConsentSettingsTestWindow : EditorWindow {
        internal SettingsProvider provider;
        internal bool sharedAppId;
        internal Rect content;
        internal int repaints;
        internal Exception error;

        private void OnGUI() {
            try {
                if (sharedAppId) ConsentAppIdField.Draw();
                else provider.guiHandler("");
                if (Event.current.type is EventType.Repaint) {
                    content = GUILayoutUtility.GetLastRect();
                    repaints++;
                }
            } catch (Exception exception) {
                error = exception;
            }
        }
    }
}