using System;
using System.Collections.Generic;
using RiseOn.Core.Editor;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Consent.Editor.Adapters {
    /// <summary>
    /// What Consent knows about one other plugin that writes the same build values or runs its own consent flow.<br/>
    /// The project's AdMob app ids are Consent's: an edit of them, on any page that shows them, is written into the plugin's settings at once by <see cref="Sync"/>, and an empty copy needs the settings page's explicit fix before a build.<br/>
    /// A copy edited in the plugin's own window shows as an issue that stops the build, with a fix that makes it the project's.<br/>
    /// Consent reads the plugin's settings before the build, so a conflict stops the build however late the plugin writes, names the plugin in the message, and offers the fix.<br/>
    /// Plugins without an adapter are only caught by the checks on the build output.
    /// </summary>
    [InitializeOnLoad]
    internal abstract class ConsentAdapter {
        private static readonly HashSet<UnityEngine.Object> editedAssets = new();

        static ConsentAdapter() {
            Undo.undoRedoPerformed += SaveEditedAssets;

            static void SaveEditedAssets() {
                foreach (var asset in editedAssets) {
                    if (asset) DeferredSave.Request(asset);
                }
            }
        }

        public static readonly ConsentAdapter[] All = { new GoogleMobileAdsAdapter(), new AppLovinAdapter(), new LevelPlayAdapter() };

        public abstract string Name { get; }

        public abstract IEnumerable<SettingsIssue> Issues(ConsentSettings settings);

        /// <summary>Writes Consent's AdMob app ids into the plugin's settings, when it has them; with <paramref name="emptyOnly"/>, into an empty field alone.</summary>
        public abstract void Sync(ConsentSettings settings, bool emptyOnly = false);

        /// <summary>Every adapter's <see cref="Sync"/>.</summary>
        public static void SyncAll(ConsentSettings settings, bool emptyOnly = false) {
            editedAssets.Add(settings);
            foreach (var adapter in All) adapter.Sync(settings, emptyOnly);
        }

        /// <summary>The asset's serialized field, or null when the asset or the field is missing.</summary>
        protected static SerializedProperty Field(SerializedObject asset, string name) {
            return asset?.FindProperty(name);
        }

        protected static SerializedObject Load(string assetPath) {
            var asset = AssetDatabase.LoadMainAssetAtPath(assetPath);
            return asset ? new SerializedObject(asset) : null;
        }

        protected static SerializedObject Find(string typeName) {
            foreach (var path in AssetFindUtility.Paths("t:" + typeName)) {
                var asset = AssetDatabase.LoadMainAssetAtPath(path);
                if (asset && asset.GetType().Name == typeName) return new SerializedObject(asset);
            }

            return null;
        }

        protected static Action Set(SerializedObject asset, string field, string value) {
            return () => {
                asset.Update();
                asset.FindProperty(field).stringValue = value;
                asset.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssetIfDirty(asset.targetObject);
            };
        }

        /// <summary>Writes Consent's app ids into the plugin's two fields, saving the file only when either changes.</summary>
        protected static void SyncAppIds(SerializedObject asset, string android, string ios, ConsentSettings settings, bool emptyOnly) {
            var a = Field(asset, android);
            var i = Field(asset, ios);
            if (a == null || i == null) return;

            var changed = Write(a, settings.AdMobAppIdAndroid, emptyOnly) | Write(i, settings.AdMobAppIdIOS, emptyOnly);
            if (!changed) return;

            asset.ApplyModifiedProperties();
            editedAssets.Add(asset.targetObject);
            DeferredSave.Request(asset.targetObject);

            static bool Write(SerializedProperty field, string value, bool emptyOnly) {
                var theirs = field.stringValue?.Trim() ?? "";
                if (theirs == value || emptyOnly && theirs.Length > 0) return false;

                field.stringValue = value;
                return true;
            }
        }

        /// <summary>
        /// The plugin's app id fields against Consent's: an empty or differing value stops the build; only the settings page's explicit fix writes settings.
        /// </summary>
        protected IEnumerable<SettingsIssue> AppIds(SerializedObject asset, string android, string ios, ConsentSettings settings, string where) {
            // A version of the plugin that renamed its fields would otherwise drop out of the sync without a word.
            if (asset != null && (Field(asset, android) == null || Field(asset, ios) == null)) {
                yield return new SettingsIssue(BuildTarget.NoTarget, true, $"{Name}'s settings have no {android} or {ios} field, so Consent cannot keep their AdMob app ids; this {Name} version needs a newer com.riseon.consent.").WithIdentity("adapter.fields", GetType().Name, "An installed SDK has incompatible app ID settings fields; review its Consent integration.");
                yield break;
            }

            foreach (var issue in AppId(this, Field(asset, android), settings.AdMobAppIdAndroid, BuildTarget.Android, where, settings)) yield return issue;
            foreach (var issue in AppId(this, Field(asset, ios), settings.AdMobAppIdIOS, BuildTarget.iOS, where, settings)) yield return issue;

            static IEnumerable<SettingsIssue> AppId(ConsentAdapter context, SerializedProperty field, string consent, BuildTarget target, string where, ConsentSettings settings) {
                var theirs = field?.stringValue?.Trim() ?? "";
                if (field == null || theirs == consent) yield break;

                var platform = target is BuildTarget.Android ? "Android" : "iOS";
                if (theirs.Length is 0) {
                    yield return new SettingsIssue(target, true, $"{context.Name} has no AdMob {platform} app id ({where}). Fill empty IDs copies Consent's app IDs into this SDK's empty fields; existing IDs stay unchanged.", "Fill empty IDs", () => context.Sync(settings, emptyOnly: true)).WithIdentity("adapter.app-id.missing", context.GetType().Name, "An installed SDK has an empty AdMob app ID; review it against Consent settings.");
                    yield break;
                }

                yield return new SettingsIssue(target, true, $"{context.Name} has AdMob {platform} app id {theirs}, the project's is {Quote(consent)} ({where}). Use it copies this ID to Consent and every installed SDK's settings.", "Use it", () => ConsentAppIdField.Set(target, theirs)).WithIdentity("adapter.app-id.conflict", context.GetType().Name, "An installed SDK has a different AdMob app ID; review it against Consent settings.");

                static string Quote(string value) {
                    return value.Length is 0 ? "empty" : value;
                }
            }
        }
    }

}