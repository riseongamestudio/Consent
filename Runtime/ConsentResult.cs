using System;

namespace RiseOn.Consent {
    /// <summary>The outcome of <see cref="ConsentSdk.ShowPrivacyOptionsAsync"/>. Changed and Unchanged are successes.</summary>
    public enum ConsentCode { Changed, Unchanged, NotReady, Unsupported, Busy, Failed }

    internal abstract class ConsentResult {
        private protected ConsentResult() { }
    }

    internal sealed class ConsentSucceeded : ConsentResult {
        public ConsentState State { get; }

        internal ConsentSucceeded(ConsentState state) {
            State = state;
        }
    }

    internal sealed class ConsentDegraded : ConsentResult {
        internal ConsentState State { get; }
        internal ConsentException Error { get; }
        internal ConsentDegraded(ConsentState state, ConsentException error) { State = state; Error = error; }
    }

    internal sealed class ConsentUnsupported : ConsentResult {
        public ConsentState State { get; }

        internal ConsentUnsupported(ConsentState state) {
            State = state;
        }
    }

    internal sealed class ConsentFailed : ConsentResult {
        internal ConsentException Error { get; }
        internal ConsentFailed(ConsentException error) { Error = error; }
    }

    public enum ConsentErrorKind {
        Network
      , /// <summary>The AdMob app id or the Privacy &amp; messaging setup is wrong; only the developer can fix it.</summary>
        Misconfiguration
      , /// <summary>UMP failed on its own; trying again may help.</summary>
        Internal
    }

    public sealed class ConsentException : Exception {
        public ConsentErrorKind Kind { get; }

        internal ConsentException(ConsentErrorKind kind, string message) : base(message) {
            Kind = kind;
        }
    }
}