using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;

namespace RiseOn.Consent.Tests {
    internal sealed class ConsentPrivacyLifecycleTests {
        private IConsentPlatform previous;
        private ConsentSettings settings;
        private Platform platform;

        [SetUp]
        public void Setup() {
            previous = ConsentPlatform.Installed;
            ConsentFlow.ResetStatics();
            settings = ScriptableObject.CreateInstance<ConsentSettings>();
            InstallSettings();
            platform = new Platform();
            ConsentPlatform.Install(platform);
        }

        [TearDown]
        public void Cleanup() {
            ConsentFlow.ResetStatics();
            ConsentPlatform.Install(previous);
            UnityEngine.Object.DestroyImmediate(settings);
        }

        [Test]
        public void OverlappingCallsOpenOneFormAndRepeatedCallbackPublishesOnce() {
            Start();
            var events = 0;
            ConsentFlow.StateChanged += _ => events++;
            var first = ConsentFlow.ShowPrivacyOptionsAsync().AsTask();
            var second = ConsentFlow.ShowPrivacyOptionsAsync().AsTask();
            var dispatched = platform.Forms.Count;
            platform.Consent = false;
            platform.CloseAll();
            first.GetAwaiter().GetResult();
            var error = Observe(second);
            var reads = platform.Reads;
            platform.Consent = true;
            platform.CloseAll();

            Assert.That(dispatched, Is.EqualTo(1));
            Assert.That(error, Is.TypeOf<InvalidOperationException>());
            Assert.That(events, Is.EqualTo(1));
            Assert.That(platform.Reads, Is.EqualTo(reads));
            Assert.That(ConsentFlow.State.Value.HasUserConsent, Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SupersededCallbackCannotReadPublishOrUnlockTheNewAttempt(bool resetStatics) {
            Start();
            var old = platform;
            var stale = ConsentFlow.ShowPrivacyOptionsAsync().AsTask();
            if (resetStatics) {
                ConsentFlow.ResetStatics();
                InstallSettings();
            }
            platform = new Platform();
            ConsentPlatform.Install(platform);
            Start();
            var state = ConsentFlow.State;
            var events = 0;
            ConsentFlow.StateChanged += _ => events++;
            var active = ConsentFlow.ShowPrivacyOptionsAsync().AsTask();
            var reads = old.Reads;
            old.Consent = false;
            old.CloseAll();
            var staleError = Observe(stale);
            var preserved = ConsentFlow.State.Equals(state);
            var staleEvents = events;
            var overlap = ConsentFlow.ShowPrivacyOptionsAsync().AsTask();
            var dispatched = platform.Forms.Count;
            platform.CloseAll();
            active.GetAwaiter().GetResult();
            var overlapError = Observe(overlap);

            Assert.That(staleError, Is.InstanceOf<OperationCanceledException>());
            Assert.That(old.Reads, Is.EqualTo(reads));
            Assert.That(preserved, Is.True);
            Assert.That(staleEvents, Is.Zero);
            Assert.That(dispatched, Is.EqualTo(1));
            Assert.That(overlapError, Is.TypeOf<InvalidOperationException>());
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CanceledAttemptRejectsNewFormsAndCannotPublishItsRetainedCallback(bool formError) {
            using var source = new CancellationTokenSource();
            ConsentFlow.StartAsync(source.Token).GetAwaiter().GetResult();
            var state = ConsentFlow.State;
            var events = 0;
            ConsentFlow.StateChanged += _ => events++;
            var pending = ConsentFlow.ShowPrivacyOptionsAsync().AsTask();
            source.Cancel();
            var next = ConsentFlow.ShowPrivacyOptionsAsync().AsTask();
            var dispatched = platform.Forms.Count;
            var reads = platform.Reads;
            platform.Consent = false;
            platform.CloseAll(formError ? new ConsentException(ConsentErrorKind.Network, "Test form failure") : null);
            var pendingError = Observe(pending);
            var nextError = Observe(next);

            Assert.That(pendingError, Is.InstanceOf<OperationCanceledException>());
            Assert.That(nextError, Is.InstanceOf<OperationCanceledException>());
            Assert.That(dispatched, Is.EqualTo(1));
            Assert.That(platform.Reads, Is.EqualTo(reads));
            Assert.That(ConsentFlow.State, Is.EqualTo(state));
            Assert.That(events, Is.Zero);
        }

        [TestCase("dispatch")]
        [TestCase("form")]
        [TestCase("gpp")]
        [TestCase("unchanged")]
        public void EveryTerminalPathReleasesTheFormForRetry(string terminal) {
            Start();
            var state = ConsentFlow.State;
            var events = 0;
            ConsentFlow.StateChanged += _ => events++;
            var dispatchError = new InvalidOperationException("Test dispatch failure");
            platform.DispatchError = terminal == "dispatch" ? dispatchError : null;
            var first = ConsentFlow.ShowPrivacyOptionsAsync().AsTask();
            platform.GppString = terminal == "gpp" ? "!bad" : "";
            var formError = new ConsentException(ConsentErrorKind.Network, "Test form failure");
            platform.CloseAll(terminal == "form" ? formError : null);
            var error = Observe(first);
            var preserved = ConsentFlow.State.Equals(state);
            var firstEvents = events;
            platform.DispatchError = null;
            platform.GppString = "";
            platform.Consent = false;
            var retry = ConsentFlow.ShowPrivacyOptionsAsync().AsTask();
            platform.CloseAll();
            var retryError = Observe(retry);

            if (terminal == "dispatch") Assert.That(error, Is.SameAs(dispatchError));
            else if (terminal == "form") Assert.That(error, Is.SameAs(formError));
            else if (terminal == "gpp") Assert.That(error, Is.TypeOf<FormatException>());
            else Assert.That(error, Is.Null);
            Assert.That(preserved, Is.True);
            Assert.That(firstEvents, Is.Zero);
            Assert.That(retryError, Is.Null);
            Assert.That(platform.Forms.Count, Is.EqualTo(2));
            Assert.That(events, Is.EqualTo(1));
            Assert.That(ConsentFlow.State.Value.HasUserConsent, Is.False);
        }

        [Test]
        public void RepeatedStartupCallbackCompletesAndReadsStateOnce() {
            platform.HoldRequest = true;
            var boot = ConsentFlow.StartAsync(default).AsTask();
            var consumer = ConsentFlow.WaitUntilCompleteAsync().AsTask();
            platform.RequestDone(null);
            platform.RequestDone(null);

            Assert.That(boot.GetAwaiter().GetResult(), Is.TypeOf<ConsentSucceeded>());
            Assert.That(consumer.GetAwaiter().GetResult(), Is.EqualTo(ConsentFlow.State.Value));
            Assert.That(platform.Requests, Is.EqualTo(1));
            Assert.That(platform.Reads, Is.EqualTo(1));
        }

        private static Exception Observe(Task task) {
            Assert.That(task.IsCompleted, Is.True, "The controlled callback must settle the operation.");
            try { task.GetAwaiter().GetResult(); return null; }
            catch (Exception error) { return error; }
        }

        private static void Start() {
            Assert.That(ConsentFlow.StartAsync(default).GetAwaiter().GetResult(), Is.TypeOf<ConsentSucceeded>());
        }

        private void InstallSettings() {
            typeof(ConsentFlow).GetField("settings", BindingFlags.Static | BindingFlags.NonPublic)!.SetValue(null, settings);
        }

        private sealed class Platform : IConsentPlatform {
            public readonly List<Action<ConsentException>> Forms = new();
            public Action<ConsentException> RequestDone;
            public Exception DispatchError;
            public bool HoldRequest;
            public bool Consent = true;
            public int Requests;
            public int Reads;
            public bool IsDark => false;
            public bool CanRequestAds => true;
            public bool PrivacyOptionsRequired => true;
            public bool GdprApplies => true;
            public bool HasPurposeOneConsent { get { Reads++; return Consent; } }
            public string GppString { get; set; } = "";
            public string GppSectionIds => "7";
            public TrackingStatus TrackingStatus => TrackingStatus.Authorized;

            public void Request(bool underAge, ConsentDebugGeography region, string[] ids, Action<ConsentException> done) {
                Requests++;
                RequestDone = done;
                if (!HoldRequest) done(null);
            }

            public void ShowPrivacyOptions(Action<ConsentException> done) {
                Forms.Add(done);
                if (DispatchError != null) throw DispatchError;
            }

            public void CloseAll(ConsentException error = null) {
                foreach (var done in Forms.ToArray()) done(error);
            }

            public void RequestTracking(Action<TrackingStatus> done) {
                throw new InvalidOperationException("Tracking was already authorized");
            }

            public void ShowNotice(string title, string message, string policy, string proceed, string url, Action done) {
                throw new InvalidOperationException("GDPR already supplied the notice");
            }
        }
    }
}