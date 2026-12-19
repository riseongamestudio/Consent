# RiseOn Consent

Dev configures the pack at **Project Settings > RiseOn > Consent** and configures the boot step at **RiseOn > Bootstrap**. Dev clicks **Create settings** to create assets; Opening a page only reads the status, does not create assets.

## Contents

- [Requirements](#requirements)
- [Installation](#installation)
- [Overview](#overview)
- [Quick start](#quick-start)
- [Components](#components)
- [Change log](#change-log)
- [License](#license)

<a id="requirements"></a>
## Requirements

| Dependency | Minimum version | Installation | Purpose |
|---|---|---|---|
| Unity | 6000.7.0f1 | Developer installs through Unity Hub | Dev opens and builds project |
| Odin Inspector | Unity 6000.7.0f1 support release | Dev installed from Asset Store | Dev uses the settings page; Odin missing only assembly Requirements error |
| `com.cysharp.unitask` | 2.5.11 | Package Manager comes from OpenUPM itself | Dev awaits the package's runtime API |
| `com.riseon.core` | 8.0.19 | Package Manager retrieves itself from the RiseOn registry | Editor controls and refactoring |
| `com.riseon.core.pause` | 3.0.2 | Package Manager retrieves itself from the RiseOn registry | Dev holds pause when consent is asking the player |
| `com.google.external-dependency-manager` | 1.2.189 | Package Manager comes from OpenUPM itself | Dev resolves the UMP native library |
| `com.unity.modules.androidjni` | 1.0.0 | Package Manager pulls itself from the Unity Registry | Dev calls bridge Android |
| Unity UGUI module | Built into Unity 6000.7 | No package registry dependency | Dev checks that prefab has EventSystem |
| `com.unity.modules.uielements` | 1.0.0 | Package Manager pulls itself from the Unity Registry | Dev runs dialog UI Toolkit |
| `com.riseon.bootstrap` | 6.0.11 | Package Manager retrieves itself from the RiseOn registry | Dev coordinates Boot and recovery |

<a id="installation"></a>
## Installation

Dev installs Odin first, then adds the missing registry to `Packages/manifest.json` . Dev uses a wide scope; The more specific scope `com.google.firebase` takes precedence over `com.google` .

<!-- riseon:self-install -->
```json
{
  "scopedRegistries": [
    { "name": "RiseOn", "url": "https://upm.riseongamestudio.com", "scopes": ["com.riseon"] },
    { "name": "OpenUPM", "url": "https://package.openupm.com", "scopes": ["com.cysharp", "com.google", "com.annulusgames"] }
  ],
  "dependencies": { "com.riseon.consent": "7.0.10" }
}
```
<!-- /riseon:self-install -->

Dev uses local source with `"com.riseon.consent": "file:D:/path/to/Consent"` . Dev installed via Git URL still declares enough registry for Package Manager to resolve dependency:

```text
https://github.com/riseongamestudio/Consent.git
```

<a id="overview"></a>
## Overview

Dev let `ConsentSdk.Boot` be detected by the Bootstrap catalog; step is enabled by default and blocks gameplay. The adapter author declares `Requires(ConsentSdk.Boot)` before using the consent decision. Dev configures UMP in AdMob > Privacy & messaging; form GDPR and US-state under UMP. Players outside the GDPR area read the notice the first time, then on iOS respond with ATT if the status is NotDetermined and the game is not intended for children. Dev uses native default notice on Android/iOS; Editor uses UI Toolkit according to skin, no need for EventSystem.

<a id="quick-start"></a>
## Quick start

Dev checks the outcome before reading the state; The Boot task returns the outcome of the current attempt, after Retry the dev retrieves the new task.

```csharp
using RiseOn.Bootstrap;
using RiseOn.Consent;

var result = await ConsentSdk.Boot.WhenReady();
if (result.Outcome is BootOutcome.Succeeded or BootOutcome.Degraded) {
    var state = await ConsentFlow.WaitUntilCompleteAsync();
    if (state.PrivacyOptionsRequired) privacyButton.Show();
}
```

Dev calls `ShowPrivacyOptionsAsync()` for the change selection button and `OpenPrivacyPolicy()` for the open policy button. Dev registers `StateChanged` to update new options; `State` is null when not completed. Dev calls `WaitUntilCompleteAsync()` before Boot and receives InvalidOperationException; attempt error passes the exception immediately to the waiting party.

<a id="when-ump-fails"></a>
## Khi UMP thất bại

| Outcome | Dev handled |
|---|---|
| Succeeded | Dev uses new decisions, including players who refuse tracking |
| Degraded | Dev checks Source: UMP for error but the save decision from the previous opening is still valid |
| Failed | Dev reads Failure.Domain/Code/Phase/Exception in report and corrects configuration or lets player Retry via Bootstrap |
| NotApplicable | Dev keeps ads/tracking and opt-out from selling data on desktop/WebGL |
| Skipped | Dev sees the reason from Bootstrap when turning off step; Don't consider Consent ready |

Dev uses Retry when UMP has not made a decision; step does not provide Continue or Skip to bypass the required decision. Dev fixes AdMob app ID/message when Failure.Code is Misconfiguration; Network and Internal still keep the actual error in the report. Dev fixes GPP data if Failure.Exception is FormatException; state has not been announced yet. Dev opens privacy options and encounters incorrect GPP, receives FormatException and keeps previous valid state.

<a id="other-platforms"></a>
## Nền tảng khác

Dev builds for desktop/WebGL are not blocked by the mobile validator and do not require a mobile app ID. Dev runs Boot on that player and receives NotApplicable with reason and a Consent error log; pack does not call UMP, ATT or native notice. Dev uses `ConsentFlow.State` after this outcome to read the state, no ads/tracking allowed, no privacy options.

<a id="project-settings"></a>
## Installation của project

Dev click Create settings to save `Assets/RiseOn/Consent/Resources/RiseOnConsentSettings.asset` . Dev edits fields on the page to save immediately with Undo; The page has no changes waiting for Apply so leave the page without asking. Dev click **Open Bootstrap** to edit Enabled, Background, progress and recovery at Bootstrap; Default Consent blocks gameplay. Dev fills in AdMob app Android/iOS ID, policy URL and iOS tracking sentence; Turn on Test just to use Google's sample app ID when testing. Developers use the edit buttons at the top of the page to synchronize the app ID with the ad SDK; validator does not synchronize itself. Dev turns off AppLovin MAX's separate Consent Flow and deletes Google Mobile Ads' separate tracking prompt to avoid duplicate questions; Edit button page. Dev turns on Child directed for children's games; pack does not ask for ATT and does not allow other plugins to write tracking prompts to Info.plist.

<a id="try-form"></a>
## Thử form

Dev opens Testing the form, selects Region and Editor failure, then goes to Play to run ConsentSdk.Boot correctly. Dev uses Reset to clear the simulation/notice option on this device and tries the first launch; test device IDs only apply to Development Build. Dev tries EEA, RegulatedUSState and Other; The player's refusal is still a valid decision. Dev select Notice appearance > View prefab if you need a separate notice that inherits ConsentNoticeView with UIDocument and PanelSettings. Dev leaves View prefab empty to use native dialog on device; setting only changes notice, not UMP or ATT. Dev keeps default sorting order 31000 for simulation/notice or adjust in settings; pack does not create an EventSystem.

<a id="components"></a>
## Thành phần

| API | Purpose |
|---|---|
| ConsentSdk.Boot | Dev await outcome or package author declares Requires |
| ConsentFlow | Dev reads State, await attempt, opens privacy options/policy and listens for StateChanged |
| ConsentState | Dev reads CanRequestAds, HasUserConsent, TrackingStatus, DoNotSell, ChildDirected and PrivacyOptionsRequired |
| ConsentNoticeView | Dev makes prefab notice UI Toolkit customized |

<a id="change-log"></a>
## Lịch sử thay đổi

Upgrade developers see [CHANGELOG.md ](CHANGELOG.md) and follow the steps in the Unreleased section.

<a id="startup-profile"></a>
## Profile khởi động

Dev configures on/off, blocking/background, predecessor, weight, text, error action and slow threshold in **Project Settings > RiseOn > Bootstrap**, per profile. Pack only declares `CreateDefaults()` and required dependencies; Business settings still belong to this pack.

Auto defaults to triggering a one-time boot from the first scene (unassigned scene uses Default). Dev wants to proactively turn off Auto and call `BootstrapSdk.Start(BootProfiles.Gameplay)` after Apply profile keys; The function returns the same `BootRun` when called back with the profile. Dev `await BootstrapSdk.Completed` to wait for the blocking step or call `WhenReady()` on the pack's corresponding BootStep to read the step results. Wait before activation or disabled step gives clear error; Other profiles after activation are rejected. Dev reads Snapshot/Report to see background steps.

<a id="license"></a>
## Giấy phép

Dev distribution see MIT license in [LICENSE.md ](LICENSE.md) .




## Components

## Change log

## License


## Components
The package exposes ConsentSdk, ConsentFlow and the editor settings provider.
## Change log
See CHANGELOG.md for released changes.
## License
MIT license for RiseOn Game Studio.
