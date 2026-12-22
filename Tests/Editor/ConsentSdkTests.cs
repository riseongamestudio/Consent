using System;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using RiseOn.Bootstrap;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RiseOn.Consent.Tests {
    internal sealed class ConsentSdkTests {
        private IConsentPlatform previous;
        private ConsentSettings settings;
        private Platform platform;

        [SetUp]
        public void Setup() {
            previous = ConsentPlatform.Installed;
            Reset();
            settings = ScriptableObject.CreateInstance<ConsentSettings>();
            typeof(ConsentSdk).GetField("settings", BindingFlags.Static | BindingFlags.NonPublic)!.SetValue(null, settings);
            platform = new Platform();
            ConsentPlatform.Install(platform);
        }

        [TearDown]
        public void Cleanup() {
            Reset();
            ConsentPlatform.Install(previous);
            UnityEngine.Object.DestroyImmediate(settings);
        }

        [TestCase(false)]
        [TestCase(true)]
        public async System.Threading.Tasks.Task FailureKeepsDefaultPlayerTextAndSdkDiagnostics(bool caughtException) {
            var step = ConsentSdk.Boot;
            var boot = step.CreateDefaults();
            RiseOn.Bootstrap.BootContext context = null;
            if (caughtException) {
                // A context without a session makes Begin throw before the SDK runs.
                context = (RiseOn.Bootstrap.BootContext)Activator.CreateInstance(typeof(RiseOn.Bootstrap.BootContext), System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic, null, new object[] { null, null }, null);
            } else {
                platform.CanRequestAds = false;
                platform.RequestError = new ConsentException(ConsentErrorKind.Network, "SDK diagnostic details");
                LogAssert.Expect(LogType.Error, new Regex("ConsentSdk: UMP failed.*waiting for a retry"));
            }
            var result = await step.ExecuteAsync(context, default);
            Assert.That(result.Outcome, Is.EqualTo(RiseOn.Bootstrap.BootOutcome.Failed));
            Assert.That(result.Failure.Title, Is.EqualTo(boot.FailureTitle));
            Assert.That(result.Failure.Message, Is.EqualTo(boot.FailureMessage));
            Assert.That(result.Failure.Domain, Is.EqualTo("RiseOn.Consent"));
            Assert.That(result.Failure.Phase, Is.EqualTo("Request"));
            Assert.That(result.Failure.Code, Is.EqualTo(caughtException ? nameof(NullReferenceException) : "Network"));
            Assert.That(result.Failure.Exception, Is.Not.Null);
            Assert.That(result.Failure.Exception.Message, Is.Not.EqualTo(boot.FailureMessage));
            Assert.That(result.Failure.Actions, Is.EqualTo(new[] { RiseOn.Bootstrap.BootAction.Retry }));


        }

        [Test]
        public async Task CallBeforeReadyWaitsForBootAndCancelingEndsOnlyTheWait() {
            using var source = new CancellationTokenSource();
            var waiting = ConsentSdk.ShowPrivacyOptionsAsync(source.Token).AsTask();
            Assert.That(waiting.IsCompleted, Is.False);
            source.Cancel();
            Exception error = null;
            try { await waiting; } catch (Exception caught) { error = caught; }
            Assert.That(error, Is.InstanceOf<OperationCanceledException>());
            Assert.That(ConsentSdk.IsReady, Is.False);
            Assert.That(platform.FormsShown, Is.Zero);
        }

        [Test]
        public async Task CallBeforeReadyReturnsNotReadyWhenBootDoesNotSucceed() {
            var waiting = ConsentSdk.ShowPrivacyOptionsAsync().AsTask();
            FinishBoot(BootResult.Canceled("test"));
            var result = await waiting;
            Assert.That(result.Code, Is.EqualTo(ConsentCode.NotReady));
            Assert.That(result.Error.Message, Does.Contain("ConsentSdk.Boot"));
        }

        [Test]
        public async Task SecondFormIsBusyAndACanceledWaitLeavesTheFirstFormOpen() {
            await ConsentSdk.Boot.ExecuteAsync(null, default);
            platform.HoldForm = true;
            var changes = 0;
            ConsentSdk.StateChanged += _ => changes++;
            using var source = new CancellationTokenSource();
            var first = ConsentSdk.ShowPrivacyOptionsAsync(source.Token).AsTask();
            Assert.That((await ConsentSdk.ShowPrivacyOptionsAsync()).Code, Is.EqualTo(ConsentCode.Busy));
            source.Cancel();
            Exception error = null;
            try { await first; } catch (Exception caught) { error = caught; }
            Assert.That(error, Is.InstanceOf<OperationCanceledException>());
            Assert.That((await ConsentSdk.ShowPrivacyOptionsAsync()).Code, Is.EqualTo(ConsentCode.Busy));
            platform.CanRequestAds = false;
            platform.Close(null);
            Assert.That(changes, Is.EqualTo(1));
            platform.HoldForm = false;
            Assert.That((await ConsentSdk.ShowPrivacyOptionsAsync()).Code, Is.EqualTo(ConsentCode.Unchanged));
            Assert.That(platform.FormsShown, Is.EqualTo(2));
        }

        [Test]
        public async Task FormOutcomesAreCodes() {
            await ConsentSdk.Boot.ExecuteAsync(null, default);
            platform.CanRequestAds = false;
            Assert.That((await ConsentSdk.ShowPrivacyOptionsAsync()).Code, Is.EqualTo(ConsentCode.Changed));
            platform.FormError = new ConsentException(ConsentErrorKind.Internal, "form");
            var failed = await ConsentSdk.ShowPrivacyOptionsAsync();
            Assert.That(failed.Code, Is.EqualTo(ConsentCode.Failed));
            Assert.That(failed.Error.Exception, Is.SameAs(platform.FormError));
            ConsentPlatform.Install(null);
            Assert.That((await ConsentSdk.ShowPrivacyOptionsAsync()).Code, Is.EqualTo(ConsentCode.Unsupported));
        }

        [UnityTest]
        public System.Collections.IEnumerator InvalidGppDoesNotLeaveAnUnobservedCompletionError() {
            platform.GppString = "!bad";
            var unobserved = 0;
            Action<Exception> observe = _ => System.Threading.Interlocked.Increment(ref unobserved);
            Cysharp.Threading.Tasks.UniTaskScheduler.UnobservedTaskException += observe;
            try {
                LogAssert.Expect(LogType.Exception, new Regex("FormatException: GPP:"));
                var result = ConsentSdk.Boot.ExecuteAsync(null, default).GetAwaiter().GetResult();
                Assert.That(result.Failure.Exception, Is.TypeOf<FormatException>());
                Assert.That(ConsentSdk.IsReady, Is.False);
                Reset();
                GC.Collect();
                GC.WaitForPendingFinalizers();
                yield return null;
                Assert.That(unobserved, Is.Zero);
            } finally {
                Cysharp.Threading.Tasks.UniTaskScheduler.UnobservedTaskException -= observe;
            }
        }

        [TestCase("!bad", false)]
        [TestCase("DBAB~", false)]
        [TestCase("!bad", true)]
        public async System.Threading.Tasks.Task InvalidGppFailsBootWithoutPublishingState(string gpp, bool storedDecision) {
            platform.GppString = gpp;
            if (storedDecision) {
                platform.RequestError = new ConsentException(ConsentErrorKind.Network, "Test UMP failure");
                LogAssert.Expect(LogType.Error, new Regex("ConsentSdk: UMP failed.*going on with the decision stored"));
            }
            LogAssert.Expect(LogType.Exception, new Regex("FormatException: GPP:"));
            var result = await ConsentSdk.Boot.ExecuteAsync(null, default);
            Assert.That(result.Outcome, Is.EqualTo(RiseOn.Bootstrap.BootOutcome.Failed));
            Assert.That(result.Failure.Exception, Is.TypeOf<FormatException>());
            Assert.That(ConsentSdk.State, Is.Null);
        }

        [TestCase("!bad")]
        [TestCase("DBAB~")]
        public async System.Threading.Tasks.Task InvalidPrivacyOptionsKeepsLastValidState(string gpp) {
            var result = await ConsentSdk.Boot.ExecuteAsync(null, default);
            Assert.That(result.Outcome, Is.EqualTo(RiseOn.Bootstrap.BootOutcome.Succeeded));
            var state = ConsentSdk.State;
            platform.GppString = gpp;
            var shown = await ConsentSdk.ShowPrivacyOptionsAsync();
            Assert.That(shown.Code, Is.EqualTo(ConsentCode.Failed));
            Assert.That(shown.Error.Exception, Is.TypeOf<FormatException>());
            Assert.That(ConsentSdk.State, Is.EqualTo(state));
        }

        [Test]
        public async System.Threading.Tasks.Task FreshFailureNeedsDecisionAndRetryCanSucceed() {
            platform.CanRequestAds = false;
            platform.RequestError = new ConsentException(ConsentErrorKind.Network, "offline");
            LogAssert.Expect(LogType.Error, new Regex("ConsentSdk: UMP failed.*waiting for a retry"));
            var failed = await ConsentSdk.Boot.ExecuteAsync(null, default);
            Assert.That(failed.Outcome, Is.EqualTo(RiseOn.Bootstrap.BootOutcome.Failed));
            Assert.That(failed.Failure.Actions, Is.EqualTo(new[] { RiseOn.Bootstrap.BootAction.Retry }));
            Assert.That(ConsentSdk.IsReady, Is.False);
            platform.RequestError = null;
            platform.CanRequestAds = true;
            var retry = await ConsentSdk.Boot.RecoverAsync(RiseOn.Bootstrap.BootAction.Retry, null, default);
            Assert.That(retry.Outcome, Is.EqualTo(RiseOn.Bootstrap.BootOutcome.Succeeded));
        }

        [Test]
        public async System.Threading.Tasks.Task StoredDecisionReportsDegradedWithSource() {
            platform.RequestError = new ConsentException(ConsentErrorKind.Network, "offline");
            LogAssert.Expect(LogType.Error, new Regex("ConsentSdk: UMP failed.*going on with the decision stored"));
            var result = await ConsentSdk.Boot.ExecuteAsync(null, default);
            Assert.That(result.Outcome, Is.EqualTo(RiseOn.Bootstrap.BootOutcome.Degraded));
            Assert.That(result.Source, Does.Contain("stored decision"));
            Assert.That(result.AllowsDependents, Is.True);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ThemeReadsInstalledPlatform(bool dark) {
            platform.IsDark = dark;
            Assert.That(ConsentTheme.IsDark, Is.EqualTo(dark));
            platform.IsDark = !dark;
            Assert.That(ConsentTheme.IsDark, Is.EqualTo(!dark));
        }

        [Test]
        public void MissingThemeBootstrapFailsExplicitly() {
            ConsentPlatform.Install(null);
            Assert.Throws<InvalidOperationException>(() => _ = ConsentTheme.IsDark);
        }

        [Test]
        public async System.Threading.Tasks.Task MissingSupportedBootstrapFailsBoot() {
            ConsentPlatform.Install(null);
            LogAssert.Expect(LogType.Exception, new Regex("InvalidOperationException: ConsentSdk: no platform bootstrap installed"));
            var result = await ConsentSdk.Boot.ExecuteAsync(null, default);
            Assert.That(result.Outcome, Is.EqualTo(RiseOn.Bootstrap.BootOutcome.Failed));
            Assert.That(ConsentSdk.State, Is.Null);
        }

        private static void Reset() {
            typeof(ConsentSdk).GetMethod("ResetStatics", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, null);
            typeof(BootStep).GetMethod("ResetSession", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(ConsentSdk.Boot, null);
        }

        // What a boot session does when the step ends; ExecuteAsync alone publishes nothing.
        private static void FinishBoot(BootResult result) {
            typeof(BootStep).GetMethod("SetReady", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(ConsentSdk.Boot, new object[] { result });
        }

        private sealed class Platform : IConsentPlatform {
            public bool IsDark { get; set; }
            public bool CanRequestAds { get; set; } = true;
            public bool PrivacyOptionsRequired => true;
            public bool GdprApplies => true;
            public bool HasPurposeOneConsent => true;
            public string GppString { get; set; } = "";
            public string GppSectionIds => "7";
            public TrackingStatus TrackingStatus => TrackingStatus.Authorized;
            public ConsentException RequestError { get; set; }

            public void Request(bool underAge, ConsentDebugGeography region, string[] ids, Action<ConsentException> done) {
                done(RequestError);
            }

            public bool HoldForm { get; set; }
            public int FormsShown { get; private set; }
            public ConsentException FormError { get; set; }
            public Action<ConsentException> Close { get; private set; }

            public void ShowPrivacyOptions(Action<ConsentException> done) {
                FormsShown++;
                Close = done;
                if (!HoldForm) done(FormError);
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