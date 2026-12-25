using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Bootstrap;
using UnityEngine;

namespace RiseOn.Consent {
    internal enum ConsentBootStage { Request }

    internal sealed class ConsentBootStep : BootStep {
        public override BootStepSettings CreateDefaults() {
            var result = new BootStepSettings {
                Options = new BootFailureOptions {
                    OnFailure           = BootFailureAction.AskPlayer,
                    Title               = "Can't connect",
                    Message             = "The game needs to load your privacy choices. Check your internet connection and try again.",
                    ContinueFromAttempt = 3
                }
            };
            result.Stages.Add(new("Request", "Reviewing privacy choices"));

            return result;
        }
        public override string Name => "Consent";
        public override bool CanRetry => true;
        public override void Declare(BootDeclaration declaration) {
            declaration.Stages<ConsentBootStage>();
        }
        public override async UniTask<BootResult> ExecuteAsync(BootContext context, CancellationToken token) {
            try {
                context?.Begin(ConsentBootStage.Request);
                context?.Indeterminate();

                var result = await ConsentSdk.StartAsync(token, context == null ? null : context.WaitForPlayer);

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
        private static BootResult Failure(Exception error) {
            return BootResult.Failed(new BootFailure("RiseOn.Consent", error is ConsentException consent ? consent.Kind.ToString() : error.GetType().Name, "Request", "Consent could not start", string.IsNullOrWhiteSpace(error.Message) ? error.GetType().Name : error.Message, exception: error, offline: error is ConsentException { Kind: ConsentErrorKind.Network }));
        }
    }
}