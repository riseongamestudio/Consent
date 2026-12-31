# RiseOn Consent

Privacy consent flow for Unity 6000.7, including UMP and iOS tracking decisions.

## Contents

- [Requirements](#requirements)
- [Installation](#installation)
- [Overview](#overview)
- [The form](#the-form)
- [Quick start](#quick-start)
- [Components](#components)
- [Change log](#change-log)
- [License](#license)

## Requirements

| Dependency | Installation | Purpose |
|---|---|---|
| Unity 6000.7.0f1 or newer | Unity Hub | Editor and builds |
| [Odin Inspector](https://odininspector.com) 4.1 | By hand from the Asset Store, before this package | Editor controls; every RiseOn package requires it |
| `com.cysharp.unitask` | Automatic, OpenUPM registry | Async API |
| `com.riseon.core` | Automatic, RiseOn registry | Editor controls |
| `com.riseon.platform` | Automatic, RiseOn registry | Opens the privacy policy over the game |
| `com.google.external-dependency-manager` | Automatic, OpenUPM registry | Resolves the native UMP dependencies |
| `com.unity.modules.androidjni` | Automatic, built into Unity | Android bridge |
| `com.unity.modules.uielements` | Automatic, built into Unity | Privacy notice view |
| `com.riseon.bootstrap` | Automatic, RiseOn registry | Boot step |

The `ODIN_INSPECTOR_4_1` scripting symbol must be defined.

## Installation

Install Odin Inspector first. Then add this to `Packages/manifest.json`. Keep the registries and packages the project already has.

<!-- riseon:self-install -->
```json
{
  "scopedRegistries": [
    { "name": "RiseOn", "url": "https://upm.riseongamestudio.com", "scopes": ["com.riseon"] },
    { "name": "OpenUPM", "url": "https://package.openupm.com", "scopes": ["com.google", "com.cysharp", "com.annulusgames"] }
  ],
  "dependencies": {
    "com.riseon.consent": "10.3.2"
  }
}
```
<!-- /riseon:self-install -->

Git: in Package Manager, choose **Add package from git URL** and enter `https://github.com/riseongamestudio/Consent.git`. Keep the registries above: the dependencies come from them.

Local: set the dependency to a `file:` path, `"com.riseon.consent": "file:D:/path/to/Consent"`. Keep the registries above: the dependencies come from them.

## Headless Core actions

The package registers offline typed actions for project-owned Consent configuration. They never open UMP/native consent UI, call `ConsentSdk.ShowPrivacyOptionsAsync`, access a device, use network services or invent app IDs/secrets:

- `consent.settings.create` creates the Resources settings asset when absent and refuses occupied paths.
- `consent.settings.validate` validates the current settings and installed adapter configuration without writing.

Consent settings are direct authoring assets; there is no separate apply operation. Adapter synchronization and native build post-processing remain explicit Editor/build workflows.

## Overview

`ConsentSdk.Boot` runs the consent step through RiseOn Bootstrap. On supported mobile platforms it requests the configured UMP consent and iOS tracking decision. Desktop and WebGL complete with `NotApplicable` without native calls.

## The form

[UMP](https://developers.google.com/admob/unity/privacy) is Google's certified consent form service. It needs an approved AdMob account, your app registered there for its AdMob app ID, and a published [European regulations message](https://support.google.com/admob/answer/10114014) for that app. If no published message applies, UMP can return NotRequired without an error, so the packs treat the player as allowed; an invalid app ID can instead fail the request.

A game without ads uses the same form. You can [edit its text](https://support.google.com/admob/answer/10114015) and [request consent for the app's own use of data](https://support.google.com/admob/answer/10305345), which is off by default. To try it, choose a region under **Testing the form** in Project Settings > RiseOn > Consent and add your test device. This applies to Development Builds on those devices; the Editor uses its stand-in.

## Quick start

```csharp
using RiseOn.Consent;
using UnityEngine;
using UnityEngine.UI;

public sealed class PrivacyButton : MonoBehaviour {
    [SerializeField] private Button privacyButton;

    private async void Start() {
        await ConsentSdk.Boot.WhenReady();
        privacyButton.gameObject.SetActive(ConsentSdk.IsReady && ConsentSdk.State.Value.PrivacyOptionsRequired);
        privacyButton.onClick.AddListener(OpenPrivacyOptions);
    }

    private async void OpenPrivacyOptions() {
        var shown = await ConsentSdk.ShowPrivacyOptionsAsync();
        if (!shown.IsSuccess) Debug.LogWarning(shown);
    }
}
```

Use `ConsentSdk.ShowPrivacyOptionsAsync()` for the change-selection action and `ConsentSdk.OpenPrivacyPolicyAsync()` for the policy action.

## Privacy notice

The title, message and both buttons are English by default. Write your own under **Notice appearance** on the settings page, or assign `ConsentSdk.NoticeTitle`, `NoticeMessage`, `NoticePolicyText` and `NoticeContinueText` before Boot to follow the game's language. `{0}` in the message is the product name. To draw the notice yourself, set **Custom Notice View**; empty uses the device's own dialog.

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
- `ConsentState` exposes consent and tracking decisions. `AdUserData` requires TCF purposes 1 and 7; `AdPersonalization` requires purposes 3 and 4. Both are true outside GDPR regions and false for child-directed games. Android and iOS read `IABTCF_PurposeConsents`; the Editor applies its Accept all or Refuse answer to both. These fields update with privacy choices, independently of storage consent and ATT. See [Google's purpose mapping](https://developers.google.com/tag-platform/security/guides/implement-TCF-strings).
- `ConsentNoticeView` provides the optional UI Toolkit notice view.

## Change log

See [CHANGELOG.md](CHANGELOG.md).

## License

MIT. See [LICENSE.md](LICENSE.md).

The Editor UMP form uses the white Google card from [the published message structure](https://support.google.com/admob/answer/10114014), with the existing consent, refusal and details expansion. It does not reproduce publisher-specific vendor settings. ATT uses the shared iOS 26 permission card.
