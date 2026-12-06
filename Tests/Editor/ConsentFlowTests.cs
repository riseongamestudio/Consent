using System;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RiseOn.Consent.Tests {
    internal sealed class ConsentFlowTests {
        private IConsentPlatform previous;
        private ConsentSettings settings;
        private Platform platform;

        [SetUp]
        public void Setup() {
            previous = ConsentPlatform.Installed;
            Reset();
            settings = ScriptableObject.CreateInstance<ConsentSettings>();
            typeof(ConsentFlow).GetField("settings", BindingFlags.Static | BindingFlags.NonPublic)!.SetValue(null, settings);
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
        public async System.Threading.Tasks.Task FailureUsesConfiguredPlayerTextAndKeepsDiagnostics(bool caughtException) {
            var step = ConsentSdk.Boot;
            var boot = step.Settings;
            var title = boot.FailureTitle;
            var message = boot.FailureMessage;
            try {
                boot.FailureTitle = "Localized title";
                boot.FailureMessage = "Localized player message";
                RiseOn.Bootstrapper.BootContext context = null;
                if (caughtException) {
                    // A context without a session makes Begin throw before the SDK runs.
                    context = (RiseOn.Bootstrapper.BootContext)Activator.CreateInstance(typeof(RiseOn.Bootstrapper.BootContext), System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic, null, new object[] { null, null }, null);
                } else {
                    platform.CanRequestAds = false;
                    platform.RequestError = new ConsentException(ConsentErrorKind.Network, "SDK diagnostic details");
                    LogAssert.Expect(LogType.Error, new Regex("ConsentFlow: UMP failed.*waiting for a retry"));
                }
                var result = await step.ExecuteAsync(context, default);
                Assert.That(result.Outcome, Is.EqualTo(RiseOn.Bootstrapper.BootOutcome.Failed));
                Assert.That(result.Failure.Title, Is.EqualTo(boot.FailureTitle));
                Assert.That(result.Failure.Message, Is.EqualTo(boot.FailureMessage));
                Assert.That(result.Failure.Domain, Is.EqualTo("RiseOn.Consent"));
                Assert.That(result.Failure.Phase, Is.EqualTo("Request"));
                Assert.That(result.Failure.Code, Is.EqualTo(caughtException ? nameof(NullReferenceException) : "Network"));
                Assert.That(result.Failure.Exception, Is.Not.Null);
                Assert.That(result.Failure.Exception.Message, Is.Not.EqualTo(boot.FailureMessage));
                Assert.That(result.Failure.Actions, Is.EqualTo(new[] { RiseOn.Bootstrapper.BootAction.Retry }));
            } finally {
                boot.FailureTitle = title;
                boot.FailureMessage = message;
            }
        }

        [Test]
        public void ConsumerBeforeBootFailsImmediately() {
            Assert.Throws<InvalidOperationException>(() => ConsentFlow.WaitUntilCompleteAsync());
            Assert.That(ConsentFlow.State, Is.Null);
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
                Assert.Throws<FormatException>(() => ConsentFlow.WaitUntilCompleteAsync().GetAwaiter().GetResult());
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
                LogAssert.Expect(LogType.Error, new Regex("ConsentFlow: UMP failed.*going on with the decision stored"));
            }
            LogAssert.Expect(LogType.Exception, new Regex("FormatException: GPP:"));
            var result = await ConsentSdk.Boot.ExecuteAsync(null, default);
            Assert.That(result.Outcome, Is.EqualTo(RiseOn.Bootstrapper.BootOutcome.Failed));
            Assert.That(result.Failure.Exception, Is.TypeOf<FormatException>());
            Assert.That(ConsentFlow.State, Is.Null);
        }

        [TestCase("!bad")]
        [TestCase("DBAB~")]
        public async System.Threading.Tasks.Task InvalidPrivacyOptionsKeepsLastValidState(string gpp) {
            var result = await ConsentSdk.Boot.ExecuteAsync(null, default);
            Assert.That(result.Outcome, Is.EqualTo(RiseOn.Bootstrapper.BootOutcome.Succeeded));
            var state = await ConsentFlow.WaitUntilCompleteAsync();
            platform.GppString = gpp;
            Assert.Throws<FormatException>(() => ConsentFlow.ShowPrivacyOptionsAsync().GetAwaiter().GetResult());
            Assert.That(ConsentFlow.State, Is.EqualTo(state));
        }

        [Test]
        public async System.Threading.Tasks.Task FreshFailureNeedsDecisionAndRetryCanSucceed() {
            platform.CanRequestAds = false;
            platform.RequestError = new ConsentException(ConsentErrorKind.Network, "offline");
            LogAssert.Expect(LogType.Error, new Regex("ConsentFlow: UMP failed.*waiting for a retry"));
            var failed = await ConsentSdk.Boot.ExecuteAsync(null, default);
            Assert.That(failed.Outcome, Is.EqualTo(RiseOn.Bootstrapper.BootOutcome.Failed));
            Assert.That(failed.Failure.Actions, Is.EqualTo(new[] { RiseOn.Bootstrapper.BootAction.Retry }));
            Assert.Throws<ConsentException>(() => ConsentFlow.WaitUntilCompleteAsync().GetAwaiter().GetResult());
            platform.RequestError = null;
            platform.CanRequestAds = true;
            var retry = await ConsentSdk.Boot.RecoverAsync(RiseOn.Bootstrapper.BootAction.Retry, null, default);
            Assert.That(retry.Outcome, Is.EqualTo(RiseOn.Bootstrapper.BootOutcome.Succeeded));
        }

        [Test]
        public async System.Threading.Tasks.Task StoredDecisionReportsDegradedWithSource() {
            platform.RequestError = new ConsentException(ConsentErrorKind.Network, "offline");
            LogAssert.Expect(LogType.Error, new Regex("ConsentFlow: UMP failed.*going on with the decision stored"));
            var result = await ConsentSdk.Boot.ExecuteAsync(null, default);
            Assert.That(result.Outcome, Is.EqualTo(RiseOn.Bootstrapper.BootOutcome.Degraded));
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
            LogAssert.Expect(LogType.Exception, new Regex("InvalidOperationException: ConsentFlow: no platform bootstrap installed"));
            var result = await ConsentSdk.Boot.ExecuteAsync(null, default);
            Assert.That(result.Outcome, Is.EqualTo(RiseOn.Bootstrapper.BootOutcome.Failed));
            Assert.That(ConsentFlow.State, Is.Null);
        }

        private static void Reset() {
            typeof(ConsentFlow).GetMethod("ResetStatics", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, null);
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

            public void ShowPrivacyOptions(Action<ConsentException> done) {
                done(null);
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