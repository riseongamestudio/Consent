using System;
using System.Threading;
using RiseOn.Bootstrap;
using RiseOn.Core;
using RiseOn.Platform;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace RiseOn.Consent {
    /// <summary>Everything a game calls: the consent its Bootstrap step collected, and the ways to change and explain it.</summary>
    public static class ConsentSdk {
        internal static readonly ConsentBootStep boot = new();
        public static BootStep Boot => boot;

        // PlayerPrefs; the settings page's Reset deletes it in the Editor.
        internal const string NoticeShownKey = "RiseOn.Consent.NoticeShown";

        private static Attempt         current = new();
        private static ConsentSettings settings;

        private static ConsentSettings Settings => settings ? settings : settings = ConsentSettings.Load();

        /// <summary>Whether the flow completed and <see cref="State"/> can be read.</summary>
        public static bool IsReady => State != null;

        /// <summary>What the flow learned; null until it completes.</summary>
        public static ConsentState? State { get; private set; }

        /// <summary>Unity's thread. The player changed their choices in the privacy options form; the argument is the new <see cref="State"/>.</summary>
        public static event Action<ConsentState> StateChanged;

        private static string noticeTitle, noticeMessage, noticePolicyText, noticeContinueText;

        /// <summary>The words of the privacy notice. A game in another language assigns them before Boot; null goes back to Project Settings > RiseOn > Consent.</summary>
        public static string NoticeTitle { get => noticeTitle ?? Settings.NoticeTitle; set => noticeTitle = value; }
        /// <summary><c>{0}</c> is the product name.</summary>
        public static string NoticeMessage { get => noticeMessage ?? Settings.NoticeMessage; set => noticeMessage = value; }
        public static string NoticePolicyText { get => noticePolicyText ?? Settings.NoticePolicyText; set => noticePolicyText = value; }
        public static string NoticeContinueText { get => noticeContinueText ?? Settings.NoticeContinueText; set => noticeContinueText = value; }

        /// <summary>The privacy policy page of Project Settings > RiseOn > Consent for the running platform; in the Editor, the build target's.</summary>
        public static string PrivacyPolicyUrl => Settings.PrivacyPolicyUrl(IsIOS);

        /// <summary>Shows <see cref="PrivacyPolicyUrl"/> over the game and completes when the player is back: for the game's settings button, which the stores ask every app to have.</summary>
        public static UniTask<Result<PlatformCode>> OpenPrivacyPolicyAsync(CancellationToken token = default) => PlatformSdk.OpenWebPageAsync(PrivacyPolicyUrl, token);

        private static bool IsIOS => Application.platform is RuntimePlatform.IPhonePlayer || Application.isEditor && ConsentPlatform.EditorAsIOS;

        /// <summary>
        /// Opens the form again for the player to change their choices, after waiting for Boot; <see cref="StateChanged"/> is raised when they did.<br/>
        /// <see cref="ConsentCode.Changed"/> and <see cref="ConsentCode.Unchanged"/> are successes. A failed form, or choices that cannot be read, are
        /// <see cref="ConsentCode.Failed"/> and leave the previous state.<br/>
        /// Canceling ends only this wait: an open form stays. A superseded Boot attempt throws <see cref="OperationCanceledException"/>.
        /// </summary>
        public static async UniTask<Result<ConsentCode>> ShowPrivacyOptionsAsync(CancellationToken token = default) {
            token.ThrowIfCancellationRequested();
            if (!IsReady) {
                // Boot throws when it is not part of the running startup; that is reported like any boot that did not succeed.
                try { await Boot.WhenReady(token); } catch (InvalidOperationException) { }
                if (!IsReady) return Failure(ConsentCode.NotReady, "Consent has not completed, so there is no form to show. Add ConsentSdk.Boot to the boot profile and check its result.");
            }

            var attempt = current;
            EnsureCurrent(attempt);
            var platform = ConsentPlatform.Installed;
            if (platform == null) return Failure(ConsentCode.Unsupported, "The privacy options form runs on Android and iOS only. Show the button only while ConsentSdk.State.PrivacyOptionsRequired is true.");
            if (attempt.PrivacyOptionsOpen) return Failure(ConsentCode.Busy, "The privacy options form is already open. Wait for the first call to finish.");

            attempt.PrivacyOptionsOpen = true;
            return await ShowFormAsync(platform, attempt).AttachExternalCancellation(token);

            // Runs to the end even when the caller stops waiting, as the form stays open.
            static async UniTask<Result<ConsentCode>> ShowFormAsync(IConsentPlatform platform, Attempt attempt) {
                using var leave = PlannedLeave.Begin();
                try {
                    ConsentState state;
                    try {
                        var closed = new UniTaskCompletionSource<ConsentException>();
                        platform.ShowPrivacyOptions(error => closed.TrySetResult(error));

                        var error = await closed.Task;
                        await UniTask.SwitchToMainThread();
                        EnsureCurrent(attempt);
                        if (error != null) return Failed(error);

                        state = Read(platform);
                    } catch (Exception error) when (error is not OperationCanceledException) {
                        return Failed(error);
                    }

                    if (state.Equals(State.Value)) return Result<ConsentCode>.Success(ConsentCode.Unchanged);

                    State = state;
                    StateChanged?.Invoke(state);
                    return Result<ConsentCode>.Success(ConsentCode.Changed);
                } finally {
                    attempt.PrivacyOptionsOpen = false;
                }

                static Result<ConsentCode> Failed(Exception error) =>
                    Failure(ConsentCode.Failed, $"The privacy options form failed: {error.Message}. Try again; if it repeats, check Error.Exception and the AdMob Privacy & messaging setup.", error);
            }

            static Result<ConsentCode> Failure(ConsentCode code, string message, Exception exception = null) =>
                Result<ConsentCode>.Failure(code, new ResultError(nameof(ShowPrivacyOptionsAsync), message, exception: exception));
        }

        internal static async UniTask<ConsentResult> StartAsync(CancellationToken token, Func<IDisposable> waitForPlayer = null) {
            token.ThrowIfCancellationRequested();
            State = null;
            current = new Attempt { Token = token, WaitForPlayer = waitForPlayer };
            var attempt = current;
            try {
                Run();
                return await attempt.Result.Task.AttachExternalCancellation(token);
            } catch (Exception error) { attempt.Result.TrySetException(error); throw; }
        }

        // Static state outlives a play session when the Editor skips the domain reload.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetStatics() {
            current      = new Attempt();
            settings     = null;
            State        = null;
            StateChanged = null;
            noticeTitle  = noticeMessage = noticePolicyText = noticeContinueText = null;
        }

        private static void Run() {
            var platform = ConsentPlatform.Installed;
            if (platform == null && (Application.isEditor || Application.platform is RuntimePlatform.Android or RuntimePlatform.IPhonePlayer)) {
                var error = new InvalidOperationException($"{nameof(ConsentSdk)}: no platform bootstrap installed for {Application.platform}");
                current.Result.TrySetException(error);
                Debug.LogException(error);
                return;
            }

            if (platform == null) {
                // Nobody can be asked, so nothing is allowed; the privacy button stays hidden, as there is no form behind it.
                Debug.LogError($"{nameof(ConsentSdk)}: the consent flow does not run on {Application.platform}, only on Android and iOS; it completes with nothing allowed");
                var state = new ConsentState(gdprApplies: false, canRequestAds: false, hasUserConsent: false, trackingStatus: TrackingStatus.Denied, doNotSell: true
                                           , childDirected: Settings.ChildDirected, privacyOptionsRequired: false);
                State = state;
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
                    Debug.LogError($"{nameof(ConsentSdk)}: UMP failed ({error.Kind}: {error.Message}); going on with the decision stored by an earlier launch");
                    return new ConsentDegraded(await CompleteAsync(platform, attempt), error);
                }

                Debug.LogError($"{nameof(ConsentSdk)}: UMP failed ({error.Kind}: {error.Message}) and no decision is stored; waiting for a retry");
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
                    if (error != null || !platform.FormReady) return error;

                    var closed = new UniTaskCompletionSource<ConsentException>();
                    using (attempt.WaitForPlayer?.Invoke()) {
                        platform.ShowForm(error => closed.TrySetResult(error));
                        error = await closed.Task.AttachExternalCancellation(attempt.Token);
                    }
                    await UniTask.SwitchToMainThread();
                    EnsureCurrent(attempt);
                    return error;
                }

                static async UniTask<ConsentState> CompleteAsync(IConsentPlatform platform, Attempt attempt) {
                    EnsureCurrent(attempt);
                    // In the GDPR regions UMP's form is the notice; elsewhere UMP shows none at launch.
                    if (!platform.GdprApplies && PlayerPrefs.GetInt(NoticeShownKey) == 0) {
                        using (attempt.WaitForPlayer?.Invoke()) await ShowNoticeAsync(attempt.Token).AttachExternalCancellation(attempt.Token);
                        EnsureCurrent(attempt);
                        PlayerPrefs.SetInt(NoticeShownKey, 1);
                        PlayerPrefs.Save();
                    }

                    if (platform.TrackingStatus is TrackingStatus.NotDetermined && !Settings.ChildDirected) {
                        var tracked = new UniTaskCompletionSource<TrackingStatus>();
                        platform.RequestTracking(status => tracked.TrySetResult(status));
                        using (attempt.WaitForPlayer?.Invoke()) await tracked.Task.AttachExternalCancellation(attempt.Token);
                        await UniTask.SwitchToMainThread();
                    }

                    EnsureCurrent(attempt);
                    var state = Read(platform);

                    State = state;
                    Debug.Log($"{nameof(ConsentSdk)}: {state}");
                    return state;

                    static async UniTask ShowNoticeAsync(CancellationToken token) {
                        var notice = new ConsentNotice(NoticeTitle, NoticeMessage.Replace("{0}", Application.productName), NoticePolicyText, NoticeContinueText, PrivacyPolicyUrl);
                        if (Settings.customNoticeView) {
                            await ConsentNoticeHost.ShowAsync(Settings.customNoticeView, notice, Settings.sortingOrder);
                            return;
                        }

                        // Nobody can answer in batch mode.
                        if (Application.isBatchMode) return;

                        var request = new PlatformAlert(notice.Title, notice.Message, new[] {
                            new PlatformAlertAction(notice.PolicyButton, PlatformAlertActionStyle.Cancel)
                          , new PlatformAlertAction(notice.ContinueButton)
                        });
                        // Any button closes the dialog, so it comes back after the policy until the player continues.
                        while (await PlatformSdk.ShowAlertAsync(request, token) is 0) {
                            var page = await PlatformSdk.OpenWebPageAsync(notice.PolicyUrl, token);
                            if (!page.IsSuccess) Debug.LogWarning($"{nameof(ConsentSdk)}: the privacy policy did not open: {page.Error.Message}");
                        }
                    }
                }
            }
        }

        private static ConsentState Read(IConsentPlatform platform) {
            var gdprApplies = platform.GdprApplies;
            var purposes = platform.PurposeConsents;
            return new ConsentState(
                gdprApplies: gdprApplies
              , canRequestAds: platform.CanRequestAds
              , hasUserConsent: !gdprApplies || platform.HasPurposeOneConsent
              , trackingStatus: platform.TrackingStatus
              , doNotSell: GppUSOptOut.Read(platform.GppString, platform.GppSectionIds)
              , childDirected: Settings.ChildDirected
              , privacyOptionsRequired: platform.PrivacyOptionsRequired
              , adUserData: !gdprApplies || HasPurpose(purposes, 1) && HasPurpose(purposes, 7)
              , adPersonalization: !gdprApplies || HasPurpose(purposes, 3) && HasPurpose(purposes, 4));

            static bool HasPurpose(string consents, int purpose) {
                return consents != null && consents.Length >= purpose && consents[purpose - 1] == '1';
            }
        }

        private static void EnsureCurrent(Attempt attempt) {
            attempt.Token.ThrowIfCancellationRequested();
            if (!ReferenceEquals(current, attempt)) throw new OperationCanceledException("Consent attempt superseded");
        }

        private sealed class Attempt {
            public CancellationToken Token;
            public Func<IDisposable> WaitForPlayer;
            public bool PrivacyOptionsOpen;
            public readonly UniTaskCompletionSource<ConsentResult> Result = new();
        }
    }
}