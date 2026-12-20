using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RiseOn.Consent.Editor;
using RiseOn.Core.Editor;

namespace RiseOn.Consent.Tests {
    public sealed class ConsentSetupActionTests {
        sealed class Backend : IConsentSetupBackend {
            internal string revision = "before", state = "state";
            internal int writes;
            internal Exception failure;
            internal List<FileChange> changes = new() { new FileChange("Assets/RiseOn/Consent/Resources/RiseOnConsentSettings.asset", "old", "new", "create") };
            public string Revision => revision;
            public string State => state;
            public List<FileChange> Preview(string id) => changes.Select(change => new FileChange(change.path, change.beforeHash, change.afterHash, change.operation)).ToList();
            public void Apply(string id) {
                writes++;
                if (failure != null)
                    throw failure;
            }
            public List<FileChange> Readback(List<FileChange> entries) => entries;
        }

        [TestCase(ConsentSetupAction.Create)]
        [TestCase(ConsentSetupAction.Validate)]
        public void DiscoveryRegistersTypedHeadlessActions(string id) {
            Assert.That(ProviderRegistry.TryGetAction(id, out var action), Is.True);
            Assert.That(action, Is.InstanceOf<ITypedCoreAction>());
            Assert.That(action.Descriptor.headless, Is.True);
        }
        [Test]
        public void ValidateIsReadOnlyAndCreateAppliesOnce() {
            var backend = new Backend();
            var validate = new ConsentSetupAction(ConsentSetupAction.Validate, backend);
            var result = validate.Apply(validate.Preview("{}"), backend.revision);
            Assert.That(result.status, Is.EqualTo("validated"));
            Assert.That(backend.writes, Is.Zero);
            var create = new ConsentSetupAction(ConsentSetupAction.Create, backend);
            result = create.Apply(create.Preview("{}"), backend.revision);
            Assert.That(result.status, Is.EqualTo("applied"));
            Assert.That(backend.writes, Is.EqualTo(1));
        }
        [Test]
        public void StalePlanCannotWrite() {
            var backend = new Backend();
            var action = new ConsentSetupAction(ConsentSetupAction.Create, backend);
            var plan = action.Preview("{}");
            backend.state = "changed";
            Assert.That(action.Apply(plan, plan.revision).status, Is.EqualTo("stalePlan"));
            Assert.That(backend.writes, Is.Zero);
        }
        [Test]
        public void CurrentOutputIsNoOpAndFailuresAreSanitized() {
            var backend = new Backend { changes = new List<FileChange>() };
            var action = new ConsentSetupAction(ConsentSetupAction.Create, backend);
            var plan = action.Preview("{}");
            Assert.That(action.Apply(plan, plan.revision).status, Is.EqualTo("noOp"));
            backend.changes.Add(new FileChange("x", "", "x", "create"));
            backend.failure = new InvalidOperationException("PRIVATE");
            var result = action.Apply(action.Preview("{}"), backend.revision);
            Assert.That(result.status, Is.EqualTo("needsInput"));
            StringAssert.DoesNotContain("PRIVATE", result.message);
        }
    }
}