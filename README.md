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
    "com.riseon.consent": "7.0.21"
  }
}
```
<!-- /riseon:self-install -->

The source repository is `https://github.com/riseongamestudio/Consent.git`.

## Overview

`ConsentSdk.Boot` runs the consent step through RiseOn Bootstrap. On supported mobile platforms it requests the configured UMP consent and iOS tracking decision. Desktop and WebGL complete with `NotApplicable` without native calls.

## Quick start

```csharp
using RiseOn.Consent;

var result = await ConsentSdk.Boot.WhenReady();
if (result.Outcome is BootOutcome.Succeeded or BootOutcome.Degraded)
{
    var state = await ConsentFlow.WaitUntilCompleteAsync();
    if (state.PrivacyOptionsRequired)
        privacyButton.Show();
}
```

Use `ConsentFlow.ShowPrivacyOptionsAsync()` for the change-selection action and `ConsentFlow.OpenPrivacyPolicy()` for the policy action.

## Components

- `ConsentSdk.Boot` exposes the Bootstrap step.
- `ConsentFlow` exposes the current state, completion task, privacy options, policy action, and change notifications.
- `ConsentState` exposes consent and tracking decisions.
- `ConsentNoticeView` provides the optional UI Toolkit notice view.

## Change log

See [CHANGELOG.md](CHANGELOG.md).

## License

MIT. See [LICENSE.md](LICENSE.md).

## Git and local installation

Use https://github.com/riseongamestudio/Consent.git for a Git installation.

Use file:D:/path/to/Consent for a local package-folder installation.
