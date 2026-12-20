using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RiseOn.Core.Editor;

namespace RiseOn.Consent.Editor {
    /// <summary>Headless Consent authoring actions. Validation is offline and never opens UMP, native prompts or network calls.</summary>
    internal sealed class ConsentSetupAction : ICoreAction {
        internal const string Create = "consent.settings.create";
        internal const string Validate = "consent.settings.validate";
        readonly IConsentSetupBackend backend;
        public ActionDescriptor Descriptor {
            get;
        }

        internal ConsentSetupAction(string id) : this(id, new ConsentSetupBackend()) { }
        internal ConsentSetupAction(string id, IConsentSetupBackend backend) {
            if (id is not (Create or Validate))
                throw new ArgumentException("Unknown Consent setup action.", nameof(id));
            this.backend = backend ?? throw new ArgumentNullException(nameof(backend));
            Descriptor = new ActionDescriptor {
                id = id,
                kind = id == Validate ? ActionKind.Edit : ActionKind.Mutation,
                headless = true,
                requiresRequestId = id == Create,
                requiresRecompile = false,
                description = id == Create ? "Create Consent settings without replacing an existing asset" : "Validate Consent settings offline without opening a consent flow",
                sideEffects = id == Create ? "Creates the project-owned Consent Resources asset and Unity metadata; no UMP/native/network calls" : "None"
            };
        }

        public ActionPlan Preview(string inputJson) {
            ActionInput.Parse<EmptyActionInput>(inputJson);
            var revision = backend.Revision;
            var state = backend.State;
            var changes = backend.Preview(Descriptor.id);
            if (revision != backend.Revision || state != backend.State)
                throw new InvalidOperationException("Consent authoring changed during preview. Preview again.");
            return new ActionPlan {
                actionId = Descriptor.id,
                inputJson = inputJson ?? "{}",
                revision = revision,
                preparationJson = state,
                changes = changes,
                warnings = changes.Any(change => string.IsNullOrEmpty(change.afterHash)) ? new[] { "Unity serializes Consent settings and metadata on execution; paths with no predicted after-hash are included for review." } : Array.Empty<string>()
            };
        }

        public ActionResult Apply(ActionPlan plan, string expectedRevision) {
            if (plan == null || string.IsNullOrEmpty(expectedRevision) || plan.revision != expectedRevision || expectedRevision != backend.Revision)
                return Error("stalePlan", "Consent project revision changed. Preview again.");
            if (plan.actionId != Descriptor.id)
                return Error("invalidInput", "The plan belongs to another action.");
            try {
                ActionInput.Parse<EmptyActionInput>(plan.inputJson);
            } catch (ArgumentException) {
                return Error("invalidInput", "Consent setup requires an empty JSON object.");
            }
            try {
                if (string.IsNullOrEmpty(plan.preparationJson) || plan.preparationJson != backend.State)
                    return Error("stalePlan", "Consent authoring changed. Preview again.");
                var changes = backend.Preview(Descriptor.id);
                if (expectedRevision != backend.Revision || plan.preparationJson != backend.State || !SameChanges(plan.changes, changes))
                    return Error("stalePlan", "Consent outputs changed after preview. Preview again.");
                if (Descriptor.id == Validate)
                    return new ActionResult { status = "validated", changes = changes };
                if (changes.Count == 0)
                    return new ActionResult { status = "noOp" };
                if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode)
                    return Error("unsupportedMode", "Create settings outside Play mode.");
                backend.Apply(Descriptor.id);
                return new ActionResult { status = "applied", changed = true, changes = backend.Readback(changes) };
            } catch (InvalidOperationException) {
                return Error("needsInput", "Consent settings need valid offline authoring. Review settings and preview again.");
            } catch (IOException) {
                return Error("writeFailed", "Consent settings could not be written. Check file access and preview again.");
            } catch (UnauthorizedAccessException) {
                return Error("writeFailed", "Consent settings are not writable. Check file access and preview again.");
            }
        }

        static bool SameChanges(List<FileChange> first, List<FileChange> second) => first != null && second != null && first.Count == second.Count && first.Zip(second, (a, b) => a != null && b != null && a.path == b.path && a.beforeHash == b.beforeHash && a.afterHash == b.afterHash && a.operation == b.operation).All(equal => equal);
        static ActionResult Error(string code, string message) => new() { status = code, errorCode = code, message = message };
    }

    internal interface IConsentSetupBackend {
        string Revision {
            get;
        }
        string State {
            get;
        }
        List<FileChange> Preview(string id);
        void Apply(string id);
        List<FileChange> Readback(List<FileChange> changes);
    }
}