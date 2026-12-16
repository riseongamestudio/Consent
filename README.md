# RiseOn Consent

Configure privacy choices in **Project Settings > RiseOn > Consent**. Opening the page reads existing assets; use **Create settings** to create them. The **Bootstrap** foldout at the top opens startup configuration with **Open Bootstrap**.

## Contents

- [Requirements](#requirements)
- [Installation](#installation)
- [Overview](#overview)
- [Quick start](#quick-start)
- [When UMP fails](#when-ump-fails)
- [Other platforms](#other-platforms)
- [Project settings](#project-settings)
- [Try form](#try-form)
- [Components](#components)
- [Platform notes](#platform-notes)
- [Change log](#change-log)
- [Startup profile](#startup-profile)
- [License](#license)

## Requirements

| Dependency | Minimum version | Installation | Purpose |
|---|---|---|---|
| Unity | 6000.3 | Unity Hub | Editor and player builds |
| Odin Inspector | A release supporting Unity 6000.3 | Install the licensed Asset Store package first | Settings controls; a missing installation produces the Requirements assembly error |
| `com.cysharp.unitask` | 2.5.11 | OpenUPM | Awaitable runtime API |
| `com.riseon.core` | 7.0.0 | RiseOn registry | Shared settings controls and editor infrastructure |
| `com.riseon.core.pause` | 2.0.0 | RiseOn registry | Pause while the player reviews consent |
| `com.riseon.bootstrap` | 5.0.0 | RiseOn registry | Startup order, progress and recovery |
| `com.google.external-dependency-manager` | 1.2.189 | OpenUPM | Resolve native UMP libraries |
| `com.unity.modules.androidjni` | 1.0.0 | Unity registry | Android bridge |
| `com.unity.ugui` | 2.0.0 | Unity registry | Validate notice prefabs for EventSystem components |
| `com.unity.modules.uielements` | 1.0.0 | Unity registry | UI Toolkit notice and Editor simulation |

The native resolver declaration selects Android `com.google.android.ump:user-messaging-platform:4.0.0` and iOS `GoogleUserMessagingPlatform ~> 3.1`. The Android library compiles against SDK 34 with minimum SDK 24 and Java 8 compatibility. Its `compileOnly` UMP dependency must stay aligned with the resolver XML; EDM supplies the packaged library.

## Installation

Install licensed Odin Inspector, then add any missing scoped registries to `Packages/manifest.json`. A more specific existing scope such as `com.google.firebase` takes precedence over `com.google`.

<!-- riseon:self-install -->
```json
{
  "scopedRegistries": [
    { "name": "RiseOn", "url": "https://upm.riseongamestudio.com", "scopes": ["com.riseon"] },
    { "name": "OpenUPM", "url": "https://package.openupm.com", "scopes": ["com.cysharp", "com.google", "com.annulusgames"] }
  ],
  "dependencies": { "com.riseon.consent": "7.0.0" }
}
```
<!-- /riseon:self-install -->

For local development, use `"com.riseon.consent": "file:D:/path/to/Consent"`. A Git installation from `https://github.com/riseongamestudio/Consent.git` still needs the registries for its declared dependencies. Resolve native libraries through EDM before building Android or the generated iOS project.

## Overview

Bootstrap discovers `ConsentSdk.Boot`; its default settings block gameplay until consent completes. Ad and analytics adapters declare `Requires(ConsentSdk.Boot)` before reading the decision. Configure the actual GDPR and US-state messages in AdMob's Privacy & messaging console.

Outside GDPR regions, players see the privacy notice on first use. On iOS, the flow then requests ATT only when its status is NotDetermined and the game is not child directed. Android and iOS use native notices by default; the Editor uses a themed UI Toolkit simulation without creating an EventSystem. Refusing tracking is a valid completed decision.

## Quick start

Check the boot outcome before reading consent state. Retry creates a new attempt, so obtain its new readiness task.

```csharp
using RiseOn.Bootstrap;
using RiseOn.Consent;

var result = await ConsentSdk.Boot.WhenReady();
if (result.Outcome is BootOutcome.Succeeded or BootOutcome.Degraded) {
    var state = await ConsentFlow.WaitUntilCompleteAsync();
    if (state.PrivacyOptionsRequired) privacyButton.Show();
}
```

Use `ConsentFlow.ShowPrivacyOptionsAsync()` for a privacy choices button and `ConsentFlow.OpenPrivacyPolicy()` for the policy link. Subscribe to `StateChanged` to update ad and analytics policy after a changed decision. `State` is null until completion. Calling `WaitUntilCompleteAsync()` before boot throws `InvalidOperationException`; a failed attempt forwards its error to waiting callers.

Only one privacy options form may be open per attempt. An overlapping request throws `InvalidOperationException`. Reset, restart or cancellation supersedes the old attempt; its eventual callback cannot publish state or release the new attempt's form lock. Superseded requests throw `OperationCanceledException`. Duplicate callbacks are absorbed, and a completed or failed request releases its own form lock for a later retry.

## When UMP fails

| Outcome | Consumer behavior |
|---|---|
| Succeeded | Use the current decision, including a refusal |
| Degraded | Inspect the error and the valid decision retained from a previous UMP request |
| Failed | Inspect Failure.Domain/Code/Phase/Exception; fix configuration or offer Retry through Bootstrap |
| NotApplicable | Keep the unsupported-platform deny policy; do not treat it as consent to ads or tracking |
| Skipped | Read Bootstrap's reason; a disabled step is not a ready consent decision |

Consent offers Retry when no decision is available; it does not offer Continue or Skip to bypass the required decision. Misconfiguration errors require checking the AdMob app ID and published message. Network and Internal errors retain their cause. Malformed GPP throws `FormatException`; during privacy options it preserves the previous valid state.

## Other platforms

Desktop and WebGL builds do not require mobile app IDs and are not blocked by the mobile validator. Boot returns NotApplicable with a reason and logs an unsupported-platform error. It calls no UMP, ATT or native notice. The resulting state denies ads and tracking, opts out of sale, and exposes no privacy options.

## Project settings

**Create settings** creates `Assets/RiseOn/Consent/Resources/RiseOnConsentSettings.asset`. Edits save immediately with Undo; there is no pending Apply transaction. Use the Bootstrap foldout at the top of the Consent page to configure startup separately.

Enter each platform's AdMob app ID, the privacy policy URL and the iOS tracking prompt. **Test** selects Google's sample app ID and must be reviewed before a store build. The explicit edit buttons synchronize app IDs with installed ad SDKs; collecting diagnostics does not synchronize settings. Disable AppLovin MAX's separate consent flow and remove Google Mobile Ads' separate tracking prompt to avoid duplicate questions. **Child directed** prevents ATT and prevents other plugins from leaving a tracking prompt in Info.plist.

## Try form

Expand **Testing the form**, choose **Region** and **Editor failure**, then enter Play Mode and start `ConsentSdk.Boot`. **Reset** clears this device's simulation and notice choice. Test device IDs affect Development Builds only. Exercise EEA, RegulatedUSState and Other, including refusal and failure recovery.

Under **Notice appearance**, **View Custom** accepts a prefab root with an enabled `ConsentNoticeView`, `UIDocument` and `PanelSettings`. Leave it empty for native device notices. It changes the notice only; UMP and ATT retain platform UI. The default sorting order is 31000. The prefab must not contain an EventSystem.

## Components

| API | Purpose |
|---|---|
| `ConsentSdk.Boot` | Read readiness or declare an adapter prerequisite |
| `ConsentFlow` | Await the attempt, read State, open privacy options or policy, observe StateChanged |
| `ConsentState` | Read CanRequestAds, HasUserConsent, TrackingStatus, DoNotSell, ChildDirected and PrivacyOptionsRequired |
| `ConsentNoticeView` | Implement a custom UI Toolkit notice prefab |

The shared AI issue provider exposes read-only Consent setup diagnostics with stable identities. It uses the existing build conditions and does not execute fixes, request consent or initialize an ad SDK.

## Platform notes

Android builds write `com.google.android.gms.ads.APPLICATION_ID` after checking the generated project's manifests for conflicting IDs. iOS builds own `GADApplicationIdentifier` and `NSUserTrackingUsageDescription`, reject conflicting plugin values, and weak-link `AppTrackingTransparency.framework`. Child-directed builds remove the tracking prompt. Consent does not replace the vendor UMP forms.

The current new-wave preparation has not verified native consent or ATT on an iOS device. No iOS-device acceptance is claimed. Native vendor delivery, actual forms, device lifecycle and rendered UI require their separate release checks; offline compilation does not establish those behaviors.

## Change log

See [CHANGELOG.md](CHANGELOG.md) and follow the migration in the 7.0.0 entry.

## Startup profile

Configure Enabled, Background, predecessors, weights, text, recovery and slow thresholds per profile in **Project Settings > RiseOn > Bootstrap**. Consent declares defaults and its stages; its business settings remain on the Consent page.

Bootstrap's Auto mode starts once from the first scene; unassigned scenes use Default. For explicit startup, disable Auto, apply profile keys and call `BootstrapSdk.Start(BootProfiles.Gameplay)`. Repeating Start for the active profile returns the same BootRun. Await `BootstrapSdk.Completed` for blocking steps or a pack's `WhenReady()` for that step's outcome. Waiting before activation or on a disabled step fails explicitly. Another profile cannot replace an active run; use Snapshot/Report to inspect background steps.

## License

See the MIT license in [LICENSE.md](LICENSE.md).
