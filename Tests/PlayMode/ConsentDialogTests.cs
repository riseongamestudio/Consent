using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using RiseOn.Consent.Platforms.Editor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace RiseOn.Consent.Tests {
    [PrebuildSetup("RiseOn.Bootstrapper.Testing.BootTestSetup")]
    internal sealed class ConsentDialogTests {
        private static void Submit(Button button) {
            button.Focus();
            using var submit = NavigationSubmitEvent.GetPooled();
            button.SendEvent(submit);
        }

        [UnityTearDown]
        public IEnumerator Cleanup() {
            foreach (var host in Object.FindObjectsByType<ConsentEditorDialogHost>(FindObjectsSortMode.None)) Object.Destroy(host.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator NoticeWorksWithoutEventSystemAndOnlyCompletesOnce() {
            Assert.That(Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None), Is.Empty);
            var count = 0;
            ConsentEditorDialog.Show(DialogLook.AndroidAlert, "Privacy Policy", "Notice", new DialogChoice("Continue", () => count++));
            var host = Object.FindAnyObjectByType<ConsentEditorDialogHost>();
            yield return new WaitForSecondsRealtime(0.1f);
            Assert.That(host.GetComponent<UIDocument>().panelSettings.sortingOrder, Is.EqualTo(31000));
            Assert.That(Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None), Is.Empty);
            Submit(host.Card.Q<Button>());
            Submit(host.Card.Q<Button>());
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(count, Is.EqualTo(1));
            Assert.That(host == null, Is.True);
        }

        [UnityTest]
        public IEnumerator PolicyActionKeepsNoticeOpenAndThemeUpdates() {
            var count = 0;
            ConsentEditorDialog.Show(DialogLook.IOSAlert, "Privacy Policy", "Notice", new DialogChoice("Read", () => count++, stays: true));
            var host = Object.FindAnyObjectByType<ConsentEditorDialogHost>();
            yield return new WaitForSecondsRealtime(0.1f);
            Submit(host.Card.Q<Button>());
            Assert.That(count, Is.EqualTo(1));
            Assert.That(host.Closing, Is.False);
            var root = host.GetComponent<UIDocument>().rootVisualElement;
            root.EnableInClassList("riseon-dark", !ConsentTheme.IsDark);
            root.EnableInClassList("riseon-light", ConsentTheme.IsDark);
            // The public contract's theme is read from the Editor, not the build target.
            Assert.That(ConsentTheme.IsDark, Is.EqualTo(UnityEditor.EditorGUIUtility.isProSkin));
        }

        [UnityTest]
        public IEnumerator GdprChoiceAndUsOptOutAreDelivered() {
            var consent = false;
            ConsentEditorDialog.Gdpr(() => consent = true, () => Assert.Fail("Wrong GDPR choice"));
            var host = Object.FindAnyObjectByType<ConsentEditorDialogHost>();
            yield return new WaitForSecondsRealtime(0.1f);
            Submit(host.Card.Query<Button>().ToList().Single(button => button.text is "Consent"));
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(consent, Is.True);
            bool? optedOut = null;
            ConsentEditorDialog.UsStates(false, value => optedOut = value);
            host = Object.FindAnyObjectByType<ConsentEditorDialogHost>();
            yield return new WaitForSecondsRealtime(0.1f);
            host.Card.Q<Toggle>().value = true;
            Submit(host.Card.Q<Button>());
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(optedOut, Is.True);
        }

        [UnityTest]
        public IEnumerator NavigationWrapsAndDialogSurvivesSceneUnload() {
            ConsentEditorDialog.Show(DialogLook.AndroidAlert, "Notice", "Notice", new DialogChoice("First", () => { }, stays: true), new DialogChoice("Last", () => { }, stays: true));
            var host = Object.FindAnyObjectByType<ConsentEditorDialogHost>();
            yield return new WaitForSecondsRealtime(0.1f);
            var buttons = host.Card.Query<Button>().ToList();
            buttons[0].Focus();
            using (var move = NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Previous)) buttons[0].SendEvent(move);
            Assert.That(host.Card.focusController.focusedElement, Is.SameAs(buttons[1]));
            using (var move = NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Next)) buttons[1].SendEvent(move);
            Assert.That(host.Card.focusController.focusedElement, Is.SameAs(buttons[0]));
            var scene = SceneManager.CreateScene("Consent test scene");
            SceneManager.SetActiveScene(scene);
            yield return SceneManager.UnloadSceneAsync(scene);
            Assert.That(host != null, Is.True);
        }

        [UnityTest]
        public IEnumerator MixedInputDoesNotCreateOrChangeGameEventSystem() {
            var system = new GameObject("Game input", typeof(EventSystem), typeof(InputSystemUIInputModule));
            try {
                var module = system.GetComponent<InputSystemUIInputModule>();
                module.AssignDefaultActions();
                var actions = module.actionsAsset;
                ConsentEditorDialog.Show(DialogLook.AndroidAlert, "Notice", "Notice", new DialogChoice("Continue", () => { }));
                yield return new WaitForSecondsRealtime(0.1f);
                Assert.That(Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
                Assert.That(module.actionsAsset, Is.SameAs(actions));
            } finally {
                Object.Destroy(system);
            }
        }

        [UnityTest]
        public IEnumerator DialogFitsViewportAndShortContentIsCentered() {
            ConsentEditorDialog.UsStates(false, _ => { });
            var host = Object.FindAnyObjectByType<ConsentEditorDialogHost>();
            var panel = host.GetComponent<UIDocument>().panelSettings;
            var target = new RenderTexture(360, 800, 24);
            panel.targetTexture = target;
            yield return new WaitForSecondsRealtime(0.2f);
            var card = host.Card.worldBound;
            Assert.That(card.width, Is.GreaterThan(0));
            Assert.That(card.xMin, Is.GreaterThanOrEqualTo(15));
            Assert.That(card.xMax, Is.LessThanOrEqualTo(345));
            Assert.That(card.center.y, Is.EqualTo(400).Within(2));
            Object.Destroy(target);
        }

        [UnityTest]
        public IEnumerator CustomNoticeTracksLightAndDarkPlatformThemes() {
            var previous = ConsentPlatform.Installed;
            var platform = new ThemePlatform();
            var source = new GameObject("Theme notice prefab");
            source.SetActive(false);
            var panel = ScriptableObject.CreateInstance<PanelSettings>();
            source.AddComponent<UIDocument>().panelSettings = panel;
            var prefab = source.AddComponent<NoticeProbeView>();
            try {
                ConsentPlatform.Install(platform);
                var task = ConsentNoticeHost.ShowAsync(prefab, new ConsentNotice("Title", "Message", "Policy", "Continue", "https://example.com"), 31000);
                yield return null;
                var view = NoticeProbeView.instance;
                var root = view.GetComponent<UIDocument>().rootVisualElement;
                foreach (var dark in new[] { false, true, false }) {
                    platform.IsDark = dark;
                    view.RefreshTheme();
                    Assert.That(root.ClassListContains("riseon-dark"), Is.EqualTo(dark));
                    Assert.That(root.ClassListContains("riseon-light"), Is.EqualTo(!dark));
                }
                NoticeProbeView.done.TrySetResult();
                yield return null;
                Assert.DoesNotThrow(() => task.GetAwaiter().GetResult());
                Assert.That(view == null, Is.True);
            } finally {
                ConsentPlatform.Install(previous);
                if (NoticeProbeView.instance) Object.Destroy(NoticeProbeView.instance.gameObject);
                Object.Destroy(source);
                Object.Destroy(panel);
            }
        }

        private sealed class ThemePlatform : IConsentPlatform {
            public bool IsDark { get; set; }
            public bool CanRequestAds => throw new InvalidOperationException();
            public bool PrivacyOptionsRequired => throw new InvalidOperationException();
            public bool GdprApplies => throw new InvalidOperationException();
            public bool HasPurposeOneConsent => throw new InvalidOperationException();
            public string GppString => throw new InvalidOperationException();
            public string GppSectionIds => throw new InvalidOperationException();
            public TrackingStatus TrackingStatus => throw new InvalidOperationException();

            public void Request(bool underAge, ConsentDebugGeography region, string[] ids, Action<ConsentException> done) {
                throw new InvalidOperationException();
            }

            public void ShowPrivacyOptions(Action<ConsentException> done) {
                throw new InvalidOperationException();
            }

            public void RequestTracking(Action<TrackingStatus> done) {
                throw new InvalidOperationException();
            }

            public void ShowNotice(string title, string message, string policy, string proceed, string url, Action done) {
                throw new InvalidOperationException();
            }
        }

        [UnityTest]
        public IEnumerator CustomNoticeClonesPanelAndCancelsWithoutContinuing() {
            var source = new GameObject("Notice prefab");
            source.SetActive(false);
            var document = source.AddComponent<UIDocument>();
            var panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.sortingOrder = 17;
            document.panelSettings = panel;
            var prefab = source.AddComponent<NoticeProbeView>();
            var notice = new ConsentNotice("Title", "Message", "Policy", "Continue", "https://example.com");
            var task = ConsentNoticeHost.ShowAsync(prefab, notice, 12345);
            yield return null;
            Assert.That(NoticeProbeView.instance, Is.Not.Null);
            Assert.That(NoticeProbeView.notice, Is.EqualTo(notice));
            var clone = NoticeProbeView.instance.GetComponent<UIDocument>().panelSettings;
            Assert.That(clone, Is.Not.SameAs(panel));
            Assert.That(clone.sortingOrder, Is.EqualTo(12345));
            Assert.That(panel.sortingOrder, Is.EqualTo(17));
            Object.Destroy(NoticeProbeView.instance.gameObject);
            yield return null;
            Assert.That(NoticeProbeView.canceled.IsCancellationRequested, Is.True);
            Assert.Throws<OperationCanceledException>(() => task.GetAwaiter().GetResult());
            yield return null;
            Assert.That(clone == null, Is.True);
            task = ConsentNoticeHost.ShowAsync(prefab, notice, 12345);
            yield return null;
            var accepted = NoticeProbeView.instance;
            var root = accepted.GetComponent<UIDocument>().rootVisualElement;
            Assert.That(root.ClassListContains(ConsentTheme.IsDark ? "riseon-dark" : "riseon-light"), Is.True);
            System.Threading.Tasks.Task.Run(() => NoticeProbeView.done.TrySetResult());
            yield return new WaitForSecondsRealtime(0.1f);
            Assert.DoesNotThrow(() => task.GetAwaiter().GetResult());
            yield return null;
            Assert.That(accepted == null, Is.True);
            Object.Destroy(source);
            Object.Destroy(panel);
        }
    }
}