using System;
using System.Collections.Generic;
using System.Linq;
using RiseOn.Core.Editor;
using UnityEditor;

namespace RiseOn.Consent.Editor {
    [InitializeOnLoad]
    internal static class ConsentIssueProviderRegistration {
        static ConsentIssueProviderRegistration() { ProviderRegistry.Register(new ConsentIssueProvider()); }
    }
    internal sealed class ConsentIssueProvider : IIssueProvider {
        public string Id => "consent";
        public string DisplayName => "RiseOn Consent";
        public IEnumerable<IssueDescriptor> Collect(IssueCollectContext context) => Collect(context, ConsentChecks.Issues);

        internal static IssueDescriptor[] Collect(IssueCollectContext context, Func<BuildTarget, IEnumerable<SettingsIssue>> validate) {
            if (context.Target is not (BuildTarget.NoTarget or BuildTarget.Android or BuildTarget.iOS)) return Array.Empty<IssueDescriptor>();
            try {
                // The existing validator returns both mobile targets. Evaluate once, even for all targets;
                // do not let its NoTarget default depend on the Editor's active platform.
                return SettingsIssueProjection.Merge(validate(context.Target == BuildTarget.NoTarget ? BuildTarget.Android : context.Target)
                    .Where(issue => context.Target == BuildTarget.NoTarget || issue.Concerns(context.Target))
                    .Select(issue => SettingsIssueProjection.Describe("consent", issue)));
            } catch {
                // Core exposes provider error messages. Never forward project data or an inner exception.
                throw new InvalidOperationException("Consent setup diagnostics could not be collected.");
            }
        }
    }
}