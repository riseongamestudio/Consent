using RiseOn.Core.Editor;
using UnityEditor;

namespace RiseOn.Consent.Editor {
    [InitializeOnLoad]
    internal static class ConsentAiRegistration {
        static ConsentAiRegistration() {
            Revision.RegisterContext("consent.authoring", ConsentSetupBackend.AuthoringState);
            ProviderRegistry.Register<ConsentSimulationInput>(new ConsentSimulationAction());
            ProviderRegistry.Register<EmptyActionInput>(new ConsentSetupAction(ConsentSetupAction.Create));
            ProviderRegistry.Register<EmptyActionInput>(new ConsentSetupAction(ConsentSetupAction.Validate));
        }
    }
}