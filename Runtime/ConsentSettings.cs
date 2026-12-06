using System;
using RiseOn.Utils;
using Sirenix.OdinInspector;
using UnityEngine;
using RiseOn.Bootstrapper;

namespace RiseOn.Consent {
    internal enum ConsentDebugGeography {
        Disabled
      , EEA
      , RegulatedUSState
      , Other
    }

    /// <summary>
    /// The project's consent settings, edited in Project Settings > RiseOn > Consent and kept in a Resources asset: the flow reads it in the build, the build steps read the AdMob app ids and the tracking prompt.
    /// </summary>
    internal sealed class ConsentSettings : ScriptableObject {

        private static ConsentSettings current;
        internal static ConsentSettings Current => current ? current : current = Load();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() { current = null; }

        [SerializeField, HideInInspector]
        internal BootStepSettings boot = CreateBoot();
        private static BootStepSettings CreateBoot() {
            var result = new BootStepSettings { FailureTitle = "Privacy choices unavailable", FailureMessage = "We could not finish loading your privacy choices. Please check your connection and try again." };
            result.Stages.Add(new("Request", "Reviewing privacy choices"));

            return result;
        }

        public const string ResourceName = "RiseOnConsentSettings";

        /// <summary>The privacy policy a project gets until it writes its own: RiseOn's, as the packs are RiseOn's.</summary>
        public const string DefaultPrivacyPolicyUrl = "https://www.riseongamestudio.com/privacy-policy/";

        /// <summary>The tracking prompt a project gets until it writes its own.</summary>
        public const string DefaultTrackingPrompt = "This lets the game show ads that suit you better, which keeps it free.";

        [SerializeField]
        internal string adMobAppIdAndroid;

        [SerializeField]
        internal string adMobAppIdIOS;

        [SerializeField]
        internal bool adMobAppIdAndroidTest;

        [SerializeField]
        internal bool adMobAppIdIOSTest;

        [SerializeField, Tooltip("The game is for children: UMP treats every player as under the age of consent and iOS never asks for tracking.")]
        internal bool childDirected;

        [SerializeField]
        internal string trackingPrompt;

        // Both platforms' page, or Android's alone while split.
        [SerializeField]
        internal string privacyPolicyUrl = DefaultPrivacyPolicyUrl;

        [SerializeField]
        internal bool privacyPolicyUrlSplit;

        [SerializeField]
        internal string privacyPolicyUrlIOS;

        [SerializeField, AssetsOnly, LabelText("View prefab")]
        [Tooltip("Optional UI Toolkit notice shown on Android, iOS and in the Editor. Empty uses the native device dialog. This never replaces UMP or ATT.")]
        internal ConsentNoticeView noticeViewPrefab;

        [SerializeField, LabelText("Sorting order")]
        [Tooltip("The UI Toolkit panel order for the notice prefab and Editor simulation. Native dialogs use the platform's own window order.")]
        internal int sortingOrder = 31000;

        [SerializeField, LabelText("Region")]
        internal ConsentDebugGeography debugGeography;

        [SerializeField, SectionList(Item = "device", Foldable = true), LabelText("Test devices")]
        [Tooltip("The devices the testing region applies to. A device prints its id the first time the game starts on it: search logcat for addTestDeviceHashedId, or the Xcode console for testDeviceIdentifiers.")]
        internal string[] testDeviceHashedIds = Array.Empty<string>();

        // Google's sample app ids, from the Google Mobile Ads quick-start pages.
        private const string SampleAppIdAndroid = "ca-app-pub-3940256099942544~3347511713";
        private const string SampleAppIdIOS     = "ca-app-pub-3940256099942544~1458002511";

        /// <summary>The Android app id a build uses: Google's sample app's while <see cref="AdMobAppIdAndroidTest"/> is on, else the one written.</summary>
        public string AdMobAppIdAndroid => adMobAppIdAndroidTest ? SampleAppIdAndroid : adMobAppIdAndroid?.Trim() ?? "";

        /// <summary>The iOS app id a build uses: Google's sample app's while <see cref="AdMobAppIdIOSTest"/> is on, else the one written.</summary>
        public string AdMobAppIdIOS => adMobAppIdIOSTest ? SampleAppIdIOS : adMobAppIdIOS?.Trim() ?? "";

        public bool AdMobAppIdAndroidTest => adMobAppIdAndroidTest;
        public bool AdMobAppIdIOSTest => adMobAppIdIOSTest;
        public bool ChildDirected => childDirected;

        /// <summary>The tracking prompt in Info.plist: the project's, or <see cref="DefaultTrackingPrompt"/>.</summary>
        public string TrackingPrompt => string.IsNullOrWhiteSpace(trackingPrompt) ? DefaultTrackingPrompt : trackingPrompt.Trim();

        /// <summary>The privacy policy page for a platform: iOS's own while split, else the one for both.</summary>
        public string PrivacyPolicyUrl(bool ios) => ((ios && privacyPolicyUrlSplit ? privacyPolicyUrlIOS : privacyPolicyUrl) ?? "").Trim();

        public bool PrivacyPolicyUrlSplit => privacyPolicyUrlSplit;

        public ConsentDebugGeography DebugGeography => debugGeography;
        public string[] TestDeviceHashedIds => testDeviceHashedIds;

        /// <summary>The project's asset, or the defaults when the project never saved one.</summary>
        public static ConsentSettings Load() {
            var asset = Resources.Load<ConsentSettings>(ResourceName);
            return asset ? asset : CreateInstance<ConsentSettings>();
        }
    }
}