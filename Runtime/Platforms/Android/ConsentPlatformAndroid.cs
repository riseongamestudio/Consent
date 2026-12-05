using System;
using UnityEngine;

namespace RiseOn.Consent.Platforms.Android {
    internal sealed class ConsentPlatformAndroid : IConsentPlatform {
        private const string BridgeClass = "com.riseon.consent.Ump";
        private const string NoticeClass = "com.riseon.consent.Notice";

        private static AndroidJavaObject Activity {
            get {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                return player.GetStatic<AndroidJavaObject>("currentActivity");
            }
        }

        public void Request(bool tagForUnderAgeOfConsent, ConsentDebugGeography debugGeography, string[] testDeviceHashedIds, Action<ConsentException> onDone) {
            using var bridge   = new AndroidJavaClass(BridgeClass);
            using var activity = Activity;
            bridge.CallStatic("request", activity, tagForUnderAgeOfConsent, (int)debugGeography, testDeviceHashedIds, new Listener(onDone));
        }

        public bool IsDark {
            get {
                using var activity = Activity;
                using var resources = activity.Call<AndroidJavaObject>("getResources");
                using var configuration = resources.Call<AndroidJavaObject>("getConfiguration");
                return (configuration.Get<int>("uiMode") & 0x30) is 0x20;
            }
        }

        public bool CanRequestAds => Call<bool>("canRequestAds");
        public bool PrivacyOptionsRequired => Call<bool>("isPrivacyOptionsRequired");
        public bool GdprApplies => Call<bool>("gdprApplies");
        public bool HasPurposeOneConsent => Call<bool>("hasPurposeOneConsent");
        public string GppString => Call<string>("gppString");
        public string GppSectionIds => Call<string>("gppSectionIds");

        public void ShowPrivacyOptions(Action<ConsentException> onClosed) {
            using var bridge   = new AndroidJavaClass(BridgeClass);
            using var activity = Activity;
            bridge.CallStatic("showPrivacyOptions", activity, new Listener(onClosed));
        }

        // App Tracking Transparency is iOS only.
        public TrackingStatus TrackingStatus => TrackingStatus.Authorized;

        public void RequestTracking(Action<TrackingStatus> onDone) {
            onDone(TrackingStatus.Authorized);
        }

        public void ShowNotice(string title, string message, string policyButton, string continueButton, string url, Action onContinued) {
            using var notice   = new AndroidJavaClass(NoticeClass);
            using var activity = Activity;
            notice.CallStatic("show", activity, title, message, policyButton, continueButton, url, new NoticeListener(onContinued));
        }

        private static T Call<T>(string method) {
            using var bridge   = new AndroidJavaClass(BridgeClass);
            using var activity = Activity;
            return bridge.CallStatic<T>(method, activity);
        }

        [UnityEngine.Scripting.Preserve]
        private sealed class NoticeListener : AndroidJavaProxy {
            private readonly Action callback;

            public NoticeListener(Action callback) : base(NoticeClass + "$Listener") {
                this.callback = callback;
            }

            // Called by name from Java.
            public void onContinued() {
                callback?.Invoke();
            }
        }

        [UnityEngine.Scripting.Preserve]
        private sealed class Listener : AndroidJavaProxy {
            private readonly Action<ConsentException> callback;

            public Listener(Action<ConsentException> callback) : base(BridgeClass + "$Listener") {
                this.callback = callback;
            }

            // Called by name from Java.
            public void onDone(int errorKind, string message) {
                callback?.Invoke(ConsentPlatform.Error(errorKind, message));
            }
        }
    }
}