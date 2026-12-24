using System;
using Newtonsoft.Json;
using RiseOn.Core.Editor;
using UnityEngine;

namespace RiseOn.Consent.Editor {
    [Serializable]
    internal sealed class ConsentSimulationInput { [JsonProperty(Required = Required.Always)] public TrackingStatus tracking; }

    /// <summary>The settings page's Editor tracking, for the CLI.</summary>
    internal sealed class ConsentSimulationAction : ICoreAction {
        internal const string Id = "consent.simulation.set";

        public ActionDescriptor Descriptor { get; } = new() {
            id = Id, headless = true, kind = ActionKind.Mutation,
            description = "Change the tracking permission in the Editor, as the player does in iOS Settings",
            sideEffects = "Changes only this user's Editor simulation"
        };

        internal static TrackingStatus Tracking {
            get => (TrackingStatus) PlayerPrefs.GetInt(ConsentPlatform.EditorTrackingKey);
            set {
                PlayerPrefs.SetInt(ConsentPlatform.EditorTrackingKey, (int) value);
                PlayerPrefs.Save();
            }
        }

        public ActionPlan Preview(string inputJson) {
            ActionInput.Parse<ConsentSimulationInput>(inputJson);
            return new ActionPlan { actionId = Id, inputJson = inputJson, revision = Revision.Current() };
        }

        public ActionResult Apply(ActionPlan plan, string expectedRevision) {
            if (plan == null || plan.actionId != Id || plan.revision != expectedRevision || plan.revision != Revision.Current()) return new ActionResult { status = "stalePlan", errorCode = "stalePlan" };
            var picked = ActionInput.Parse<ConsentSimulationInput>(plan.inputJson).tracking;
            if (Tracking == picked) return new ActionResult { status = "noOp" };
            Tracking = picked;
            return new ActionResult { status = "applied", changed = true };
        }
    }
}