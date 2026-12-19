﻿using System.Linq;
using NUnit.Framework;
using RiseOn.Consent.Platforms.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace RiseOn.Consent.Tests {
    internal sealed class ConsentViewTests {
        [Test]
        public void DefaultsUseNativeNoticeAndSimulationOrder() {
            var settings = ScriptableObject.CreateInstance<ConsentSettings>();
            try {
                Assert.That(settings.noticeViewPrefab, Is.Null);
                Assert.That(settings.sortingOrder, Is.EqualTo(31000));
            } finally {
                Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void EditorThemeMatchesEditorSkin() {
            var previous = ConsentPlatform.Installed;
            try {
                ConsentPlatform.Install(new ConsentPlatformEditor());
                Assert.That(ConsentTheme.IsDark, Is.EqualTo(EditorGUIUtility.isProSkin));
            } finally {
                ConsentPlatform.Install(previous);
            }
        }

        [Test]
        public void AllPackAssembliesRequireOdinExceptRequirements() {
            foreach (var path in AssetDatabase.FindAssets("t:AssemblyDefinitionAsset", new[] { "Packages/com.riseon.consent" }).Select(AssetDatabase.GUIDToAssetPath)) {
                var text = System.IO.File.ReadAllText(path);
                if (path.Contains("Requirements")) continue;
                Assert.That(text, Does.Contain("ODIN_INSPECTOR_4_1"), path);
            }
        }
    }
}