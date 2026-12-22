# RiseOn Consent

Privacy consent flow for Unity 6000.7, including UMP and iOS tracking decisions.

## Contents

- [Requirements](#requirements)
- [Installation](#installation)
- [Overview](#overview)
- [Quick start](#quick-start)
- [Components](#components)
- [Change log](#change-log)
- [License](#license)

## Requirements

- Unity 6000.7.0f1.
- Odin Inspector 4.1.0.0 with the `ODIN_INSPECTOR_4_1` symbol.
- `com.riseon.core` 8.0.19.
- `com.riseon.core.pause` 3.0.2.
- `com.riseon.bootstrap` 6.0.11.
- `com.cysharp.unitask` 2.5.11.
- `com.google.external-dependency-manager` 1.2.189.

## Installation

Add the RiseOn registry to `Packages/manifest.json`, then add this package. For a local checkout, use the package folder path in the dependency entry.

<!-- riseon:self-install -->
```json
{
  "scopedRegistries": [
    { "name": "RiseOn", "url": "https://upm.riseongamestudio.com", "scopes": ["com.riseon"] }
  ],
  "dependencies": {
    "com.riseon.consent": "7.0.22"
  }
}
```
<!-- /riseon:self-install -->

The source repository is `https://github.com/riseongamestudio/Consent.git`.

## Headless Core actions

The package registers offline typed actions for project-owned Consent configuration. They never open UMP/native consent UI, call `ConsentSdk.ShowPrivacyOptionsAsync`, access a device, use network services or invent app IDs/secrets:

- `consent.settings.create` creates the Resources settings asset when absent and refuses occupied paths.
- `consent.settings.validate` validates the current settings and installed adapter configuration without writing.

Consent settings are direct authoring assets; there is no separate apply operation. Adapter synchronization and native build post-processing remain explicit Editor/build workflows.

## Overview

`ConsentSdk.Boot` runs the consent step through RiseOn Bootstrap. On supported mobile platforms it requests the configured UMP consent and iOS tracking decision. Desktop and WebGL complete with `NotApplicable` without native calls.

## Quick start

```csharp
using RiseOn.Consent;

await ConsentSdk.Boot.WhenReady();
if (ConsentSdk.IsReady && ConsentSdk.State.Value.PrivacyOptionsRequired)
    privacyButton.Show();

// The button's click:
var shown = await ConsentSdk.ShowPrivacyOptionsAsync();
if (!shown.IsSuccess)
    Debug.LogWarning(shown);
```

Use `ConsentSdk.ShowPrivacyOptionsAsync()` for the change-selection action and `ConsentSdk.OpenPrivacyPolicy()` for the policy action.

## Privacy notice

The title, message and both buttons are English by default. Write your own under **Notice appearance** on the settings page, or assign `ConsentSdk.NoticeTitle`, `NoticeMessage`, `NoticePolicyText` and `NoticeContinueText` before Boot to follow the game's language. `{0}` in the message is the product name. To draw the notice yourself, set **Custom Notice View**; empty uses the native device dialog.

## Errors

| Code | Meaning | What to do |
|---|---|---|
| Changed, Unchanged | The form closed; both are successes | Read `ConsentSdk.State`, or listen to `StateChanged` |
| NotReady | Consent has not completed | Add `ConsentSdk.Boot` to the boot profile and check its result |
| Unsupported | Not Android or iOS | Show the button only while `PrivacyOptionsRequired` is true |
| Busy | The form is already open | Wait for the first call to finish |
| Failed | The form failed or the stored choices cannot be read | Try again; check `Error.Exception` and the AdMob Privacy & messaging setup |

## Components

- `ConsentSdk` exposes the Bootstrap step, readiness, the current state, privacy options, the policy action, and change notifications.
- `ConsentState` exposes consent and tracking decisions.
- `ConsentNoticeView` provides the optional UI Toolkit notice view.

## Change log

See [CHANGELOG.md](CHANGELOG.md).

## License

MIT. See [LICENSE.md](LICENSE.md).

## Git and local installation

Use https://github.com/riseongamestudio/Consent.git for a Git installation.

Use file:D:/path/to/Consent for a local package-folder installation.
