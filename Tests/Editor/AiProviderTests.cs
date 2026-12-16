using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RiseOn.Consent.Editor;
using RiseOn.Core.Editor;
using UnityEditor;

namespace RiseOn.Consent.Tests.Editor {
    public sealed class AiProviderTests {
        static SettingsIssue Issue(BuildTarget target, string privateText = "private-id-key-url-profile") =>
            new SettingsIssue(target, true, privateText, "private-fix", () => { throw new Exception("must not run"); })
                .WithIdentity("setup.test", "settings", "Review Consent settings.");

        [Test] public void StableProviderIdentity() { Assert.AreEqual("consent", new ConsentIssueProvider().Id); }
        [Test] public void AllTargetsEvaluatesOnceAndMergesRepeatedGlobalIssues() {
            int calls = 0;
            var issues = ConsentIssueProvider.Collect(new IssueCollectContext(BuildTarget.NoTarget), target => {
                calls++; Assert.AreEqual(BuildTarget.Android, target);
                return new[] { Issue(BuildTarget.NoTarget), Issue(BuildTarget.NoTarget), Issue(BuildTarget.Android), Issue(BuildTarget.iOS) };
            });
            Assert.AreEqual(1, calls); Assert.AreEqual(3, issues.Length);
            Assert.AreEqual(3, issues.Select(x => x.id).Distinct().Count());
        }
        [TestCase(BuildTarget.Android)] [TestCase(BuildTarget.iOS)]
        public void SpecificMobileTargetDoesNotBleed(BuildTarget target) {
            var issues = ConsentIssueProvider.Collect(new IssueCollectContext(target), _ => new[] { Issue(BuildTarget.NoTarget), Issue(BuildTarget.Android), Issue(BuildTarget.iOS) });
            Assert.AreEqual(2, issues.Length);
            Assert.IsTrue(issues.All(x => x.target == "all" || x.target == target.ToString()));
        }
        [Test] public void UnsupportedTargetDoesNotReadSettings() {
            Assert.IsEmpty(ConsentIssueProvider.Collect(new IssueCollectContext(BuildTarget.StandaloneWindows64), _ => throw new Exception("must not read")));
        }
        [Test] public void ProjectionPreservesUiAndOmitsPrivateDataAndCallbacks() {
            var source = Issue(BuildTarget.Android); var fix = source.Fix;
            var issue = ConsentIssueProvider.Collect(new IssueCollectContext(BuildTarget.Android), _ => new[] { source }).Single();
            Assert.AreEqual("private-id-key-url-profile", source.Message); Assert.AreSame(fix, source.Fix);
            Assert.AreEqual("private-fix", source.FixLabel); Assert.AreEqual("Review Consent settings.", issue.message);
            Assert.IsTrue(issue.blocking); Assert.AreEqual(IssueSeverity.Error, issue.severity);
            Assert.IsNull(issue.edit); Assert.IsEmpty(issue.fixes);
            StringAssert.DoesNotContain("private", issue.id + issue.subject + issue.message);
        }
        [Test] public void ExceptionsAreSanitizedAndNotReportedAsPolicyIssues() {
            var error = Assert.Throws<InvalidOperationException>(() => ConsentIssueProvider.Collect(new IssueCollectContext(BuildTarget.Android), _ => throw new Exception("private-id-key-profile")));
            Assert.AreEqual("Consent setup diagnostics could not be collected.", error.Message); Assert.IsNull(error.InnerException);
        }
        [Test] public void ValidSetupProducesNoInventedIssues() {
            Assert.IsEmpty(ConsentIssueProvider.Collect(new IssueCollectContext(BuildTarget.NoTarget), _ => Array.Empty<SettingsIssue>()));
        }
        [Test] public void WarningSeverityRemainsWarning() {
            var source = new SettingsIssue(BuildTarget.iOS, false, "private").WithIdentity("sample", "app-id", "Review test mode.");
            var issue = ConsentIssueProvider.Collect(new IssueCollectContext(BuildTarget.iOS), _ => new[] { source }).Single();
            Assert.IsFalse(issue.blocking); Assert.AreEqual(IssueSeverity.Warning, issue.severity);
        }
        [Test, Category("UnityRequired")] public void ActualValidatorIssuesAllHaveSafeIdentities() {
            // Reads current project only. No settings creation, UI callback, consent flow or ad call.
            foreach (var issue in ConsentChecks.Issues(BuildTarget.Android)) {
                Assert.IsNotNull(issue.Identity);
                var descriptor = SettingsIssueProjection.Describe("consent", issue);
                Assert.IsEmpty(descriptor.fixes); Assert.IsNull(descriptor.edit);
                Assert.AreEqual(issue.Blocking, descriptor.blocking);
            }
        }
    }
}