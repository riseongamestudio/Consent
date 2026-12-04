namespace RiseOn.Consent {
    /// <summary>The pack's privacy notice, passed to the project's notice view; it does not grant UMP consent or tracking permission.</summary>
    public readonly struct ConsentNotice {
        public string Title { get; }
        public string Message { get; }
        public string PolicyButton { get; }
        public string ContinueButton { get; }
        public string PolicyUrl { get; }

        internal ConsentNotice(string title, string message, string policyButton, string continueButton, string policyUrl) {
            Title          = title;
            Message        = message;
            PolicyButton   = policyButton;
            ContinueButton = continueButton;
            PolicyUrl      = policyUrl;
        }
    }
}