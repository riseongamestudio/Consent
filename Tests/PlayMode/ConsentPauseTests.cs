using System;
using System.Collections;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using RiseOn.Consent.Platforms.Editor;
using RiseOn.Utils.Pause;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace RiseOn.Consent.Tests {
    [PrebuildSetup("RiseOn.Bootstrapper.Testing.BootTestSetup")]
    internal sealed class ConsentPauseTests {
        private float timeScale;
        private bool audioPaused;
        private bool hadTracking;
        private int tracking;

        [SetUp]
        public void Setup() {
            timeScale = Time.timeScale;
            audioPaused = AudioListener.pause;
            hadTracking = PlayerPrefs.HasKey(ConsentPlatform.EditorTrackingKey);
            tracking = PlayerPrefs.GetInt(ConsentPlatform.EditorTrackingKey);
            Assert.That(IGameplayPauseHandler.IsPaused, Is.False);
            Assert.That(IAudioPauseHandler.IsPaused, Is.False);
            Time.timeScale = 0.6f;
            AudioListener.pause = false;
        }

        [UnityTearDown]
        public IEnumerator Cleanup() {
            foreach (var host in Object.FindObjectsByType<ConsentEditorDialogHost>(FindObjectsSortMode.None)) Object.Destroy(host.gameObject);
            yield return null;
            Assert.That(IGameplayPauseHandler.IsPaused, Is.False, "A popup leaked its gameplay handle.");
            Assert.That(IAudioPauseHandler.IsPaused, Is.False, "A popup leaked its audio handle.");
            Time.timeScale = timeScale;
            AudioListener.pause = audioPaused;
            if (hadTracking) PlayerPrefs.SetInt(ConsentPlatform.EditorTrackingKey, tracking);
            else PlayerPrefs.DeleteKey(ConsentPlatform.EditorTrackingKey);
            PlayerPrefs.Save();
        }

        [UnityTest]
        public IEnumerator TrackingPausesBothSeamsThroughCloseFadeAndRestoresPreviousValues() {
            var calls = 0;
            ConsentPlatformEditor.ShowTracking(status => {
                Assert.That(status, Is.EqualTo(TrackingStatus.Authorized));
                calls++;
            });
            var host = Object.FindAnyObjectByType<ConsentEditorDialogHost>();
            AssertPaused();
            yield return new WaitForSecondsRealtime(0.1f);
            Submit(host.Card.Query<Button>().ToList().Single(button => button.text is "Allow"));
            Submit(host.Card.Q<Button>());
            Assert.That(host.Closing, Is.True);
            AssertPaused();
            yield return new WaitForSecondsRealtime(0.05f);
            AssertPaused();
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(host == null, Is.True);
            Assert.That(calls, Is.EqualTo(1));
            Assert.That(PlayerPrefs.GetInt(ConsentPlatform.EditorTrackingKey), Is.EqualTo((int) TrackingStatus.Authorized));
            AssertResumed();
        }

        [UnityTest]
        public IEnumerator DenyingTrackingReleasesBothHandles() {
            TrackingStatus? result = null;
            ConsentPlatformEditor.ShowTracking(status => result = status);
            var host = Object.FindAnyObjectByType<ConsentEditorDialogHost>();
            yield return new WaitForSecondsRealtime(0.1f);
            Submit(host.Card.Q<Button>());
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(result, Is.EqualTo(TrackingStatus.Denied));
            AssertResumed();
        }

        [UnityTest]
        public IEnumerator DestroyingAnUnansweredTrackingPopupReleasesBothHandles() {
            var calls = 0;
            ConsentPlatformEditor.ShowTracking(_ => calls++);
            AssertPaused();
            Object.Destroy(Object.FindAnyObjectByType<ConsentEditorDialogHost>().gameObject);
            yield return null;
            Assert.That(calls, Is.Zero);
            AssertResumed();
        }

        [UnityTest]
        public IEnumerator ThrowingTrackingCallbackStillReleasesBothHandles() {
            ConsentPlatformEditor.ShowTracking(_ => throw new InvalidOperationException("Consent pause callback probe"));
            var host = Object.FindAnyObjectByType<ConsentEditorDialogHost>();
            yield return new WaitForSecondsRealtime(0.1f);
            LogAssert.Expect(LogType.Exception, new Regex("InvalidOperationException: Consent pause callback probe"));
            Submit(host.Card.Q<Button>());
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(host == null, Is.True);
            AssertResumed();
        }

        [UnityTest]
        public IEnumerator TrackingDoesNotReleaseAnOuterGameplayRequest() {
            using (IGameplayPauseHandler.Pause()) {
                ConsentPlatformEditor.ShowTracking(_ => { });
                AssertPaused();
                Object.Destroy(Object.FindAnyObjectByType<ConsentEditorDialogHost>().gameObject);
                yield return null;
                Assert.That(IGameplayPauseHandler.IsPaused, Is.True);
                Assert.That(Time.timeScale, Is.Zero);
                Assert.That(IAudioPauseHandler.IsPaused, Is.False);
                Assert.That(AudioListener.pause, Is.False);
            }
            AssertResumed();
        }

        [UnityTest]
        public IEnumerator TrackingDoesNotReleaseAnOuterAudioRequest() {
            using (IAudioPauseHandler.Pause()) {
                ConsentPlatformEditor.ShowTracking(_ => { });
                AssertPaused();
                Object.Destroy(Object.FindAnyObjectByType<ConsentEditorDialogHost>().gameObject);
                yield return null;
                Assert.That(IGameplayPauseHandler.IsPaused, Is.False);
                Assert.That(Time.timeScale, Is.EqualTo(0.6f));
                Assert.That(IAudioPauseHandler.IsPaused, Is.True);
                Assert.That(AudioListener.pause, Is.True);
            }
            AssertResumed();
        }

        [UnityTest]
        public IEnumerator OverlappingTrackingPopupsOnlyResumeAfterTheLastPopupCloses() {
            ConsentPlatformEditor.ShowTracking(_ => { });
            var first = Object.FindAnyObjectByType<ConsentEditorDialogHost>();
            ConsentPlatformEditor.ShowTracking(_ => { });
            Assert.That(Object.FindObjectsByType<ConsentEditorDialogHost>(FindObjectsSortMode.None).Length, Is.EqualTo(2));
            Object.Destroy(first.gameObject);
            yield return null;
            AssertPaused();
            Object.Destroy(Object.FindAnyObjectByType<ConsentEditorDialogHost>().gameObject);
            yield return null;
            AssertResumed();
        }

        [UnityTest]
        public IEnumerator FailingPopupSetupReleasesBothHandlesBeforeRethrowing() {
            Assert.Throws<NullReferenceException>(() => ConsentEditorDialog.Show(DialogLook.IOSAlert, "Title", "Message", true, (DialogChoice[]) null));
            AssertResumed();
            yield return null;
            Assert.That(Object.FindObjectsByType<ConsentEditorDialogHost>(FindObjectsSortMode.None), Is.Empty);
        }

        [UnityTest]
        public IEnumerator OtherSimulatedDialogsDoNotPause() {
            ConsentEditorDialog.Gdpr(() => { }, () => { });
            ConsentEditorDialog.UsStates(false, _ => { });
            ConsentEditorDialog.Show(DialogLook.AndroidAlert, "Notice", "Message", new DialogChoice("Continue", () => { }));
            yield return null;
            AssertResumed();
        }

        [UnityTest]
        public IEnumerator TrackingRestoresAnAlreadyPausedListener() {
            AudioListener.pause = true;
            ConsentPlatformEditor.ShowTracking(_ => { });
            AssertPaused();
            Object.Destroy(Object.FindAnyObjectByType<ConsentEditorDialogHost>().gameObject);
            yield return null;
            Assert.That(IGameplayPauseHandler.IsPaused, Is.False);
            Assert.That(IAudioPauseHandler.IsPaused, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(0.6f));
            Assert.That(AudioListener.pause, Is.True);
        }

        private static void Submit(Button button) {
            button.Focus();
            using var submit = NavigationSubmitEvent.GetPooled();
            button.SendEvent(submit);
        }

        private static void AssertPaused() {
            Assert.That(IGameplayPauseHandler.IsPaused, Is.True);
            Assert.That(IAudioPauseHandler.IsPaused, Is.True);
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(AudioListener.pause, Is.True);
        }

        private static void AssertResumed() {
            Assert.That(IGameplayPauseHandler.IsPaused, Is.False);
            Assert.That(IAudioPauseHandler.IsPaused, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(0.6f));
            Assert.That(AudioListener.pause, Is.False);
        }
    }
}