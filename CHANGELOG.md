# Change log

## [10.3.2] - 2026-12-31

- The Editor UMP forms use the shared Platform host and Google's published consent-card shape, with the existing choices and details expansion. ATT uses the shared iOS system card.

## [10.3.1] - 2026-12-31

- Explain the AdMob account, app and published-message setup for UMP, including games without ads and testing the form.

## [10.3.0] - 2026-12-31

- Add advertising user-data and personalization choices to ConsentState, from TCF purposes on Android/iOS and the Editor's simulated answer. Preserve the existing storage-consent and tracking decisions.
- Publish consent changes when only an advertising choice changes; children never grant either choice.

## [10.2.0] - 2026-12-28

- In the Editor, the tracking question looks as it does on iOS, light or dark as the Editor's theme is.
- The Editor's tracking permission, consent and simulated failure are kept for you and this project, in `UserSettings/RiseOn`. Clearing the game's data keeps them, and a simulated failure no longer changes other projects. **Reset** on the settings page starts over.
- The package no longer needs `com.riseon.core.pause`. A game that uses it directly now adds it itself.

## [10.1.0] - 2026-12-25

- A new player without internet no longer gets the Continue button from the third failure: the popup offers only Retry until the internet is back. A failure with another cause still offers it.

## [10.0.0] - 2026-12-24

- **Breaking:** `ConsentSdk.OpenPrivacyPolicy()` is now `OpenPrivacyPolicyAsync(token)`. The policy opens over the game instead of in the browser app, and the call completes when the player is back.
- The privacy notice opens the policy the same way and stays on the screen behind it.
- **Editor tracking** on the settings page changes the tracking permission in the Editor, as the player does in iOS Settings. `consent.simulation.set` does the same from the CLI.

## [9.0.1] - 2026-12-23

- While Google's consent form is open, Bootstrap counts the step as waiting for the player, so a time limit on it does not run out. Loading the form still counts.
- Android: the pack now asks for `androidx.core` 1.5.0 or newer, which Google's consent SDK needs but does not declare. A game without an ad SDK could get an older one and crash when the form opened.
- iOS: the consent form and the privacy options form open over another popup that is already on screen. Before, Google's SDK refused and the step failed.
- A startup attempt that was canceled or timed out while the form was loading no longer shows it afterwards.

## [9.0.0] - 2026-12-23

- **Breaking:** needs RiseOn.Bootstrap 9. What happens when the step fails is now chosen in the step's own settings on the Bootstrap page. By default the player is asked to try again, and may go on from the third failure.
- The privacy notice uses RiseOn.Core.PlatformKit's dialog, with the policy button on the left on both platforms.
- While the privacy notice or the iOS tracking prompt is open, Bootstrap counts the step as waiting for the player, so a time limit on it does not run out.

## [8.0.0] - 2026-12-23

- **Breaking:** the settings field "View Custom" is now "Custom Notice View" (`customNoticeView`); assign it again.
- The notice's title, message and buttons can be changed: on the settings page, or with `ConsentSdk.NoticeTitle`, `NoticeMessage`, `NoticePolicyText` and `NoticeContinueText`.
- **Breaking:** needs RiseOn.Bootstrap 7, whose boot steps return `UniTask`.
- **Breaking:** `ConsentFlow` is gone; everything it had is on `ConsentSdk`, with `IsReady` for a completed flow.
- **Breaking:** `WaitUntilCompleteAsync` is removed: `await ConsentSdk.Boot.WhenReady(token)` and check `ConsentSdk.IsReady`.
- **Breaking:** `ShowPrivacyOptionsAsync` returns `Result<ConsentCode>` and takes a `CancellationToken`; it waits for Boot instead of throwing, and a failed or unreadable form is `Failed`.
- No App Open ad follows the consent form, the notice or the tracking prompt.
- The link to Bootstrap is the shared one, in the same place on every settings page.
- The Android library compiles with the game's own SDK version, so a fresh Unity install needs no extra Android platform.

## [7.0.22] - 2026-12-20

- Add offline typed Core actions for Consent settings creation and validation. They never open consent UI, call native APIs, access devices, use network services or invent app IDs/secrets.

## [7.0.21] - 2026-12-19

- Publish the Unity 6000.7 and Odin Inspector 4.1 package contract.

## [7.0.0] - 2026-12-18

- Breaking release. Unity 6000.7.0f1 is the minimum supported Editor version.
- The package uses `ODIN_INSPECTOR_4_1` for its Odin gate.
- No compatibility aliases or old package APIs are retained.