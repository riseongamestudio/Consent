using System;
using Cysharp.Threading.Tasks;
using RiseOn.Core;
using RiseOn.Platform.Platforms.Editor;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Consent.Platforms.Editor {
    /// <summary>
    /// The Editor's stand-in for UMP, App Tracking Transparency and the privacy notice: dialogs drawn in the Game view in the look of the forms, for the region of the settings page's Testing section, with the choices kept across Play sessions as a device keeps them, until the page's Reset.<br/>
    /// As on a device, only the ATT prompt pauses the game, and it asks only while the build target is iOS. The page can make the request fail, to try the game's handling of a failed flow.<br/>
    /// Batch mode has nobody to answer: each dialog takes its second button at once, and the notice continues.
    /// </summary>
    internal sealed class ConsentPlatformEditor : IConsentPlatform {
        private const string DecidedKey  = ConsentPlatform.EditorDecidedKey;
        private const string ConsentKey  = ConsentPlatform.EditorConsentKey;
        private const string OptOutKey   = ConsentPlatform.EditorOptOutKey;
        private const string TrackingKey = ConsentPlatform.EditorTrackingKey;

        // A GPP string with one US national section (id 7) whose sale, sharing and targeted advertising opt-outs are set:
        // all that GppUSOptOut reads of one.
        private const string OptedOutGpp = "DBABL~AAAV";

        private ConsentDebugGeography region = ConsentDebugGeography.Other;

        public bool FormReady { get; private set; }

        public void Request(bool tagForUnderAgeOfConsent, ConsentDebugGeography debugGeography, string[] testDeviceHashedIds, Action<ConsentException> onDone) {
            FormReady = false;
            region = debugGeography is ConsentDebugGeography.EEA or ConsentDebugGeography.RegulatedUSState ? debugGeography : ConsentDebugGeography.Other;

            var failure = EditorDevice.GetInt(ConsentPlatform.EditorFailureKey);
            if (failure != 0) {
                onDone(ConsentPlatform.Error(failure, "the Editor's stand-in fails as Project Settings > RiseOn > Consent > Testing asks"));
                return;
            }

            if (region is not ConsentDebugGeography.EEA) {
                EditorDevice.SetInt(DecidedKey, 1);
            } else if (EditorDevice.GetInt(DecidedKey) != 2) {
                // Under the age of consent, UMP asks nothing and consent stays withheld.
                if (tagForUnderAgeOfConsent) Decide(false);
                else FormReady = true;
            }

            onDone(null);
        }

        public void ShowForm(Action<ConsentException> onClosed) {
            FormReady = false;
            AskConsent(() => onClosed(null));
        }

        public bool IsDark => EditorGUIUtility.isProSkin;
        public bool CanRequestAds => EditorDevice.GetInt(DecidedKey) != 0;
        public bool PrivacyOptionsRequired => CanRequestAds && region is ConsentDebugGeography.EEA or ConsentDebugGeography.RegulatedUSState;
        public bool GdprApplies => region is ConsentDebugGeography.EEA && EditorDevice.GetInt(DecidedKey) == 2;
        public bool HasPurposeOneConsent => EditorDevice.GetInt(ConsentKey) == 1;
        public string PurposeConsents => HasPurposeOneConsent ? "1111111" : "0000000";
        public string GppString => OptedOut ? OptedOutGpp : "";
        public string GppSectionIds => OptedOut ? "7" : "";

        private bool OptedOut => region is ConsentDebugGeography.RegulatedUSState && EditorDevice.GetInt(OptOutKey) == 1;

        public void ShowPrivacyOptions(Action<ConsentException> onClosed) {
            switch (region) {
                case ConsentDebugGeography.EEA:
                    AskConsent(() => onClosed(null));
                    break;
                case ConsentDebugGeography.RegulatedUSState:
                    AskOptOut(() => onClosed(null));
                    break;
                default:
                    Debug.Log($"{nameof(ConsentPlatformEditor)}: outside the regulated regions UMP has no privacy options form; pick a region in Project Settings > RiseOn > Consent > Testing");
                    onClosed(null);
                    break;
            }

            // Batch mode does not opt out.
            static void AskOptOut(Action done) {
                if (Application.isBatchMode) {
                    OptOut(false);
                    done();
                    return;
                }

                ConsentEditorDialog.UsStates(EditorDevice.GetInt(OptOutKey) == 1, optOut => {
                    OptOut(optOut);
                    done();
                });

                static void OptOut(bool optOut) {
                    EditorDevice.SetInt(OptOutKey, optOut ? 1 : 0);
                }
            }
        }

        public TrackingStatus TrackingStatus => ConsentPlatform.EditorAsIOS ? (TrackingStatus) EditorDevice.GetInt(TrackingKey) : TrackingStatus.Authorized;

        public void RequestTracking(Action<TrackingStatus> onDone) {
            if (!ConsentPlatform.EditorAsIOS) {
                onDone(TrackingStatus.Authorized);
                return;
            }

            if (Application.isBatchMode) AnswerTracking(false, onDone);
            else ShowTracking(onDone).Forget();
        }

        private static async UniTaskVoid ShowTracking(Action<TrackingStatus> onDone) {
            var allowed = await PermissionStandIn.AskAsync(new PermissionQuestion {
                ShowsGameIcon = true,
                IOSTitle      = $"Allow “{Application.productName}” to track your activity across other companies’ apps and websites?",
                IOSMessage    = ConsentSettings.Load().TrackingPrompt,
                IOSDeny       = "Ask App Not to Track"
            });
            AnswerTracking(allowed is true, onDone);
        }

        private static void AnswerTracking(bool allowed, Action<TrackingStatus> onDone) {
            var status = allowed ? TrackingStatus.Authorized : TrackingStatus.Denied;
            EditorDevice.SetInt(TrackingKey, (int) status);
            onDone(status);
        }

        // Batch mode does not consent.
        private static void AskConsent(Action done) {
            if (Application.isBatchMode) {
                Decide(false);
                done();
                return;
            }

            ConsentEditorDialog.Gdpr(() => {
                Decide(true);
                done();
            }, () => {
                Decide(false);
                done();
            });
        }

        private static void Decide(bool consent) {
            EditorDevice.SetInt(ConsentKey, consent ? 1 : 0);
            EditorDevice.SetInt(DecidedKey, 2);
        }
    }
}