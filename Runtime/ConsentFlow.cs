using System;
using System.Threading;
using RiseOn.Bootstrap;
using RiseOn.Core;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace RiseOn.Consent {
    /// <summary>Consumer state for the pack startup owned by its Bootstrap step.</summary>
    public static class ConsentFlow {
        // PlayerPrefs; the settings page's Reset deletes it in the Editor.
        internal const string NoticeShownKey = "RiseOn.Consent.NoticeShown";

        private static UniTaskCompletionSource<ConsentState> completion = new();
        private static Attempt                               current    = new();
        private static ConsentSettings                       settings;

        private static bool started;

        private static ConsentSettings Settings => settings ? settings : settings = ConsentSettings.Load();

        /// <summary>What the flow learned; null until it completes.</summary>
        public static ConsentState? State { get; private set; }

        /// <summary>Unity's thread. The player changed their choices in the privacy options form; the argument is the new <see cref="State"/>.</summary>
        public static event Action<ConsentState> StateChanged;

        /// <summary>The privacy policy page of Project Settings > RiseOn > Consent for the running platform; in the Editor, the build target's.</summary>
        public static string PrivacyPolicyUrl => Settings.PrivacyPolicyUrl(IsIOS);

        /// <summary>Opens <see cref="PrivacyPolicyUrl"/> in the browser: for the game's settings button, which the stores ask every app to have.</summary>
        public static void OpenPrivacyPolicy() {
            Application.OpenURL(PrivacyPolicyUrl);
        }

        private static bool IsIOS => Application.platform is RuntimePlatform.IPhonePlayer || Application.isEditor && ConsentPlatform.EditorAsIOS;

        /// <summary>Completes on Unity's thread with the state once the flow completes, at once if it has.</summary>
        public static UniTask<ConsentState> WaitUntilCompleteAsync() {
            if (!started) throw new InvalidOperationException("Run ConsentSdk.Boot first.");
            return ReadCompletionAsync(current, completion);

            static async UniTask<ConsentState> ReadCompletionAsync(Attempt attempt, UniTaskCompletionSource<ConsentState> completed) {
                var result = await attempt.Result.Task;
                if (result is ConsentFailed failed) throw failed.Error;
                return await completed.Task;
            }
        }

        /// <summary>
        /// Opens the form again for the player to change their choices; raises <see cref="StateChanged"/> when they did.<br/>
        /// Throws before the flow completes, on a platform the flow does not run on, and throws the <see cref="ConsentException"/> when the form fails.<br/>
        /// Concurrent calls throw InvalidOperationException; a superseded attempt throws OperationCanceledException.
        /// Invalid GPP data throws <see cref="FormatException"/> and leaves the previous state unchanged.
        /// </summary>
        public static async UniTask ShowPrivacyOptionsAsync() {
            if (State == null) throw new InvalidOperationException($"{nameof(ConsentFlow)}: the privacy options form needs the flow to complete first");

            var attempt = current;
            EnsureCurrent(attempt);
            if (attempt.PrivacyOptionsOpen) throw new InvalidOperationException("A privacy options form is already open.");
            var platform = ConsentPlatform.Installed ?? throw new PlatformNotSupportedException($"{nameof(ConsentFlow)}: no privacy options form on {Application.platform}");
            attempt.PrivacyOptionsOpen = true;
            using var leave = PlannedLeave.Begin();
            try {
                var closed = new UniTaskCompletionSource<ConsentException>();
                platform.ShowPrivacyOptions(error => closed.TrySetResult(error));

                var error = await closed.Task;
                await UniTask.SwitchToMainThread();
                EnsureCurrent(attempt);
                if (error != null) throw error;

                var state = Read(platform);
                if (state.Equals(State.Value)) return;

                State = state;
                StateChanged?.Invoke(state);
            } finally {
                attempt.PrivacyOptionsOpen = false;
            }
        }

        internal static async UniTask<ConsentResult> StartAsync(CancellationToken token) {
            token.ThrowIfCancellationRequested();
            started = true;
            State = null;
            current = new Attempt { Token = token };
            completion = new();
            var attempt = current;
            try {
                Run();
                return await attempt.Result.Task.AttachExternalCancellation(token);
            } catch (Exception error) { attempt.Result.TrySetException(error); throw; }
        }

        // Static state outlives a play session when the Editor skips the domain reload.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetStatics() {
            started = false;
            completion   = new UniTaskCompletionSource<ConsentState>();
            current      = new Attempt();
            settings     = null;
            State        = null;
            StateChanged = null;
        }

        private static void Run() {
            started = true;
            var platform = ConsentPlatform.Installed;
            if (platform == null && (Application.isEditor || Application.platform is RuntimePlatform.Android or RuntimePlatform.IPhonePlayer)) {
                var error = new InvalidOperationException($"{nameof(ConsentFlow)}: no platform bootstrap installed for {Application.platform}");
                current.Result.TrySetException(error);
                Debug.LogException(error);
                return;
            }

            if (platform == null) {
                // Nobody can be asked, so nothing is allowed; the privacy button stays hidden, as there is no form behind it.
                Debug.LogError($"{nameof(ConsentFlow)}: the consent flow does not run on {Application.platform}, only on Android and iOS; it completes with nothing allowed");
                var state = new ConsentState(gdprApplies: false, canRequestAds: false, hasUserConsent: false, trackingStatus: TrackingStatus.Denied, doNotSell: true
                                           , childDirected: Settings.ChildDirected, privacyOptionsRequired: false);
                State = state;
                completion.TrySetResult(state);
                current.Result.TrySetResult(new ConsentUnsupported(state));
                return;
            }

            RunAsync(platform, current).Forget();
        }

        private static async UniTaskVoid RunAsync(IConsentPlatform platform, Attempt attempt) {
            try {
                // The prompts wait for the player to return to the app.
                if (!Application.isEditor) await UniTask.WaitUntil(() => Application.isFocused);
                EnsureCurrent(attempt);
                using var leave = PlannedLeave.Begin();
                attempt.Result.TrySetResult(await AttemptAsync(platform, attempt));
            } catch (Exception error) {
                attempt.Result.TrySetException(error);
                if (error is not OperationCanceledException) Debug.LogException(error);
            }

            static async UniTask<ConsentResult> AttemptAsync(IConsentPlatform platform, Attempt attempt) {
                var error = await RequestAsync(platform, attempt);
                if (error == null) return new ConsentSucceeded(await CompleteAsync(platform, attempt));

                // UMP keeps the last launch's status: with a decision there, Google says to go on and request ads.
                if (platform.CanRequestAds) {
                    Debug.LogError($"{nameof(ConsentFlow)}: UMP failed ({error.Kind}: {error.Message}); going on with the decision stored by an earlier launch");
                    return new ConsentDegraded(await CompleteAsync(platform, attempt), error);
                }

                Debug.LogError($"{nameof(ConsentFlow)}: UMP failed ({error.Kind}: {error.Message}) and no decision is stored; waiting for a retry");
                return new ConsentFailed(error);

                static async UniTask<ConsentException> RequestAsync(IConsentPlatform platform, Attempt attempt) {
                    await UniTask.SwitchToMainThread();
                    EnsureCurrent(attempt);

                    var debugGeography = Debug.isDebugBuild ? Settings.DebugGeography : ConsentDebugGeography.Disabled;
                    var requested      = new UniTaskCompletionSource<ConsentException>();
                    platform.Request(
                        tagForUnderAgeOfConsent: Settings.ChildDirected
                      , debugGeography: debugGeography
                      , testDeviceHashedIds: Settings.TestDeviceHashedIds ?? Array.Empty<string>()
                      , onDone: error => requested.TrySetResult(error));

                    var error = await requested.Task.AttachExternalCancellation(attempt.Token);
                    await UniTask.SwitchToMainThread();
                    EnsureCurrent(attempt);
                    return error;
                }

                static async UniTask<ConsentState> CompleteAsync(IConsentPlatform platform, Attempt attempt) {
                    EnsureCurrent(attempt);
                    // In the GDPR regions UMP's form is the notice; elsewhere UMP shows none at launch.
                    if (!platform.GdprApplies && PlayerPrefs.GetInt(NoticeShownKey) == 0) {
                        await ShowNoticeAsync(platform).AttachExternalCancellation(attempt.Token);
                        EnsureCurrent(attempt);
                        PlayerPrefs.SetInt(NoticeShownKey, 1);
                        PlayerPrefs.Save();
                    }

                    if (platform.TrackingStatus is TrackingStatus.NotDetermined && !Settings.ChildDirected) {
                        var tracked = new UniTaskCompletionSource<TrackingStatus>();
                        platform.RequestTracking(status => tracked.TrySetResult(status));
                        await tracked.Task.AttachExternalCancellation(attempt.Token);
                        await UniTask.SwitchToMainThread();
                    }

                    EnsureCurrent(attempt);
                    var state = Read(platform);

                    State = state;
                    Debug.Log($"{nameof(ConsentFlow)}: {state}");
                    completion.TrySetResult(state);
                    return state;

                    static async UniTask ShowNoticeAsync(IConsentPlatform platform) {
                        var notice = new ConsentNotice("Privacy Policy", $"To play {Application.productName}, please confirm that you have read our Privacy Policy. It explains how the game and its ad partners collect and use your data.", "Read Privacy Policy", "Continue", PrivacyPolicyUrl);
                        if (Settings.noticeViewPrefab) {
                            await ConsentNoticeHost.ShowAsync(Settings.noticeViewPrefab, notice, Settings.sortingOrder);
                            return;
                        }

                        var continued = new UniTaskCompletionSource();
                        platform.ShowNotice(
                            title: notice.Title
                          , message: notice.Message
                          , policyButton: notice.PolicyButton
                          , continueButton: notice.ContinueButton
                          , url: notice.PolicyUrl
                          , onContinued: () => continued.TrySetResult());

                        await continued.Task;
                        await UniTask.SwitchToMainThread();
                    }
                }
            }
        }

        private static ConsentState Read(IConsentPlatform platform) {
            var gdprApplies = platform.GdprApplies;
            return new ConsentState(
                gdprApplies: gdprApplies
              , canRequestAds: platform.CanRequestAds
              , hasUserConsent: !gdprApplies || platform.HasPurposeOneConsent
              , trackingStatus: platform.TrackingStatus
              , doNotSell: GppUSOptOut.Read(platform.GppString, platform.GppSectionIds)
              , childDirected: Settings.ChildDirected
              , privacyOptionsRequired: platform.PrivacyOptionsRequired);
        }

        private static void EnsureCurrent(Attempt attempt) {
            attempt.Token.ThrowIfCancellationRequested();
            if (!ReferenceEquals(current, attempt)) throw new OperationCanceledException("Consent attempt superseded");
        }

        private sealed class Attempt {
            public CancellationToken Token;
            public bool PrivacyOptionsOpen;
            public readonly UniTaskCompletionSource<ConsentResult> Result = new();
        }
    }
}