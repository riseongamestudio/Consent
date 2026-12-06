using System;
using System.Threading;
using System.Threading.Tasks;
using RiseOn.Bootstrapper;
using UnityEngine;

namespace RiseOn.Consent {
    public static class ConsentSdk {
        internal static readonly ConsentBootStep boot = new();
        public static BootStep Boot => boot;
    }

    internal enum ConsentBootStage { Request }

    internal sealed class ConsentBootStep : BootStep {
        public override BootStepSettings Settings => ConsentSettings.Current.boot;
        public override UnityEngine.Object SettingsOwner => ConsentSettings.Current;
        public override string Name => "Consent";
        public override bool CanRetry => true;
        public override void Declare(BootDeclaration declaration) {
            declaration.Stages<ConsentBootStage>();
        }
        public override async Task<BootResult> ExecuteAsync(BootContext context, CancellationToken token) {
            try {
                context?.Begin(ConsentBootStage.Request);
                context?.Indeterminate();

                var result = await ConsentFlow.StartAsync(token);

                return result switch {
                    ConsentUnsupported => BootResult.NotApplicable("Consent supports Android and iOS only", postcondition: true),
                    ConsentDegraded stored => BootResult.Degraded($"UMP stored decision after {stored.Error.Kind}: {stored.Error.Message}", postcondition: true),
                    ConsentFailed failed => Failure(failed.Error),
                    ConsentSucceeded => BootResult.Succeeded("Consent platform"),
                    _ => throw new InvalidOperationException("Unknown Consent result")
                };
            } catch (OperationCanceledException) { return BootResult.Canceled("Consent startup canceled"); }
            catch (Exception error) { return Failure(error); }
        }
        public override async Task<BootResult> RecoverAsync(BootAction action, BootContext context, CancellationToken token) {
            if (action is not BootAction.Retry) throw new InvalidOperationException("This step only supports Retry.");
            return await ExecuteAsync(context, token);
        }
        private BootResult Failure(Exception error) {
            return BootResult.Failed(new BootFailure("RiseOn.Consent", error is ConsentException consent ? consent.Kind.ToString() : error.GetType().Name, "Request", Settings.FailureTitle, Settings.FailureMessage,
                new[] { BootAction.Retry }, exception: error));
        }
    }
}