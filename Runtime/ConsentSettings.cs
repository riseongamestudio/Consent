using System;
using RiseOn.Core;
using Sirenix.OdinInspector;
using UnityEngine;
using RiseOn.Bootstrap;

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



        public const string ResourceName = "RiseOnConsentSettings";

        /// <summary>The privacy policy a project gets until it writes its own: RiseOn's, as the packs are RiseOn's.</summary>
        public const string DefaultPrivacyPolicyUrl = "https://www.riseongamestudio.com/privacy-policy/";

        /// <summary>The tracking prompt a project gets until it writes its own.</summary>
        public const string DefaultTrackingPrompt = "This lets the game show ads that suit you better, which keeps it free.";

        /// <summary>The privacy notice's words until the project writes its own; <c>{0}</c> in the message is the product name.</summary>
        public const string DefaultNoticeTitle = "Privacy Policy";
        public const string DefaultNoticeMessage = "To play {0}, please confirm that you have read our Privacy Policy. It explains how the game and its ad partners collect and use your data.";
        public const string DefaultNoticePolicyText = "Read Privacy Policy";
        public const string DefaultNoticeContinueText = "Continue";

        [SerializeField]
        internal string noticeTitle;

        [SerializeField]
        internal string noticeMessage;

        [SerializeField]
        internal string noticePolicyText;

        [SerializeField]
        internal string noticeContinueText;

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

        [SerializeField, AssetsOnly, LabelText("Custom Notice View")]
        [Tooltip("Optional UI Toolkit notice shown on Android, iOS and in the Editor. This never replaces UMP or ATT.")]
        [InfoBox("Empty uses the built-in notice, the native device dialog.", InfoMessageType.None, nameof(UsesBuiltInNotice))]
        internal ConsentNoticeView customNoticeView;

        private bool UsesBuiltInNotice => !customNoticeView;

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

        public string NoticeTitle => string.IsNullOrWhiteSpace(noticeTitle) ? DefaultNoticeTitle : noticeTitle;
        public string NoticeMessage => string.IsNullOrWhiteSpace(noticeMessage) ? DefaultNoticeMessage : noticeMessage;
        public string NoticePolicyText => string.IsNullOrWhiteSpace(noticePolicyText) ? DefaultNoticePolicyText : noticePolicyText;
        public string NoticeContinueText => string.IsNullOrWhiteSpace(noticeContinueText) ? DefaultNoticeContinueText : noticeContinueText;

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