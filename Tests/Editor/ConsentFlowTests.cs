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

        [TestCase("!bad", false)]
        [TestCase("DBAB~", false)]
        [TestCase("!bad", true)]
        public void InvalidGppFaultsBothLaunchTasksWithoutPublishingState(string gpp, bool storedDecision) {
            platform.GppString = gpp;
            if (storedDecision) {
                platform.RequestError = new ConsentException(ConsentErrorKind.Network, "Test UMP failure");
                LogAssert.Expect(LogType.Error, new Regex("ConsentFlow: UMP failed.*going on with the decision stored"));
            }

            var completed = ConsentFlow.WaitUntilCompleteAsync();
            var result = ConsentFlow.PopResultAsync();
            var changed = 0;
            ConsentFlow.StateChanged += _ => changed++;
            LogAssert.Expect(LogType.Exception, new Regex("FormatException: GPP:"));
            Run();
            Assert.Throws<FormatException>(() => completed.GetAwaiter().GetResult());
            Assert.Throws<FormatException>(() => result.GetAwaiter().GetResult());
            Assert.That(ConsentFlow.State, Is.Null);
            Assert.That(changed, Is.Zero);
        }

        [TestCase("!bad")]
        [TestCase("DBAB~")]
        public void InvalidGppInPrivacyOptionsKeepsLastValidState(string gpp) {
            Run();
            var state = ConsentFlow.WaitUntilCompleteAsync().GetAwaiter().GetResult();
            Assert.That(ConsentFlow.PopResultAsync().GetAwaiter().GetResult(), Is.TypeOf<ConsentSucceeded>());
            Assert.That(state.CanRequestAds, Is.True);
            Assert.That(state.DoNotSell, Is.False);
            var changed = 0;
            ConsentFlow.StateChanged += _ => changed++;
            platform.GppString = gpp;
            Assert.Throws<FormatException>(() => ConsentFlow.ShowPrivacyOptionsAsync().GetAwaiter().GetResult());
            Assert.That(ConsentFlow.State, Is.EqualTo(state));
            Assert.That(changed, Is.Zero);
        }

        [Test]
        public void InvalidGppWhenCallerContinuesAlsoFaultsLaunchWaiters() {
            platform.CanRequestAds = false;
            platform.RequestError = new ConsentException(ConsentErrorKind.Network, "Test UMP failure");
            LogAssert.Expect(LogType.Error, new Regex("ConsentFlow: UMP failed.*waiting for a retry or continue"));
            Run();
            var failed = (ConsentFailed) ConsentFlow.PopResultAsync().GetAwaiter().GetResult();
            var completed = ConsentFlow.WaitUntilCompleteAsync();
            platform.GppString = "!bad";
            Assert.Throws<FormatException>(() => failed.ContinueAsync().GetAwaiter().GetResult());
            Assert.Throws<FormatException>(() => completed.GetAwaiter().GetResult());
            Assert.That(ConsentFlow.State, Is.Null);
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
        public void MissingSupportedBootstrapFaultsBothLaunchTasks() {
            ConsentPlatform.Install(null);
            var completed = ConsentFlow.WaitUntilCompleteAsync();
            var result = ConsentFlow.PopResultAsync();
            LogAssert.Expect(LogType.Exception, new Regex("InvalidOperationException: ConsentFlow: no platform bootstrap installed"));
            Run();
            Assert.Throws<InvalidOperationException>(() => completed.GetAwaiter().GetResult());
            Assert.Throws<InvalidOperationException>(() => result.GetAwaiter().GetResult());
            Assert.That(ConsentFlow.State, Is.Null);
        }

        private static void Run() {
            typeof(ConsentFlow).GetMethod("Run", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, null);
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