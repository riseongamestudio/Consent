## [7.0.18] - 2026-12-19  - Publish the Odin Inspector 4.1 gate with Unity 6000.7.
## [7.0.17] - 2026-12-19  - Publish the Odin Inspector 4.1 gate with Unity 6000.7.
## [7.0.16] - 2026-12-19

- Publish the Odin Inspector 4.1 gate with the Unity 6000.7 dependency closure.

## [7.0.13] - 2026-12-19

- Publish the Odin Inspector 4.1 gate with Unity 6000.7.
# Change log

Any significant changes to `com.riseon.consent` are noted here. Formatted according to [Keep a Changelog ](https://keepachangelog.com/en/1.1.0/) , numbered according to [Semantic Versioning ](https://semver.org/) .

## [7.0.10] - 2026-12-19

- Publish the Odin Inspector 4.1 gate with the Unity 6000.7 dependency closure.

- Publish the Odin Inspector 4.1 gate with the Unity 6000.7 dependency closure.

- Update Bootstrap to 6.0.2 after removing its built-in uGUI registry dependency.

## [7.0.1] - 2026-12-18

- Remove the direct uGUI registry dependency; Consent uses UI Toolkit and Unity built-in UI references in its test/editor assemblies.

## [7.0.0] - 2026-12-18

- **Breaking:** Unity 6000.7.0f1 is now the minimum supported Editor version.

### Changed

- Migration for `com.riseon.consent@7.0.0`: the package ID remains `com.riseon.consent`. Use namespace `RiseOn.Consent` and `ConsentSdk`. Update assembly references and singular RiseOn settings/resource paths together. No compatibility aliases are provided.


## [6.0.1] - 2026-12-09

- Dev uses an Editor emulator with a theme that covers all scroll bars, checkboxes and interactive states in the dialog.

## [6.0.0] - 2026-12-08


### Change

- Dev configures boot schedule according to Bootstrapper 4.0.0 profile; pack declares by default via `CreateDefaults()` and keeps its own business configuration.
- The consumer receives a clear error when waiting before activating or when the profile turns off the step; RiseOn dependency matches the versions checked in the local sandbox.

## [5.0.1] - 2026-12-07

### Change

- Dev installs Bootstrapper at least 3.0.1 from RiseOn registry to use valid prefab loading when importing new projects.

## [5.0.0] - 2026-12-06

- Dev configures Error title / Error message in Bootstrapper for Consent errors; reports still keep SDK error. Dev opens shared App ID field without creating assets; When settings are missing, the Open Consent button leads to a page with Create settings.
- Dev receives GPP error through Boot and waiter of attempt; Consent does not raise an exception since completion is not awaited.
- Dev integrates using `ConsentSdk.Boot` via Bootstrapper; step is enabled by default, blocking gameplay and reporting the outcome according to the BootResult contract.
- Dev removes PopResultAsync call and result Retry/Continue callbacks; dev handles recovery through Bootstrapper and gets a new WhenReady task after Retry.
- Dev installs minimum Bootstrapper 3.0.0 and minimum Utils 5.1.1; The dev calls the API before Boot to receive an explicit error instead of waiting implicitly.
- Dev creates settings at `Assets/RiseOn/Consent/Resources/` ; Dev moves old assets from `Assets/RiseOn/Resources/` using Project window, keeping `.meta` , before building mobile.
- Dev uses Utils Pause at least 1.0.2; The adapter author declares Requires(ConsentSdk.Boot) instead of RegisterPreRequestGate. Dev keeps the adapter's prerequisites in the step adapter itself.
- Dev sees Degraded having resources when UMP uses saved decisions; When there is no decision, the player just Retry. Desktop/WebGL receives NotApplicable with a state prohibiting ads/tracking and an error at Boot.
- Dev edits settings to save immediately with Undo; Dev does not need to Apply or Discard on the Consent page.


## [4.0.1] - 2026-12-05

### Fix

- Dev opens RiseOn > Consent when there are no settings on desktop/WebGL and sees the **Create settings** button to configure mobile or Editor emulation. Pack only creates assets when the developer presses a button; build desktop/WebGL still doesn't require settings.

- Devs using notice prefab UI Toolkit on Android IL2CPP no longer pull iOS theme binding into Core. Pack reads theme via corresponding Android, iOS or Editor implementation; iOS keeps native binding and a one-byte bool return type.
- Dev builds desktop/WebGL without Consent's settings or mobile ID. Player returns `ConsentUnsupported` , logs an initialization error and does not call UMP, ATT or notice; Wrong configuration on Android/iOS still blocks build.

### Upgrade

- Dev upgrade from 4.0.0 keeps API, prefab and consent data intact. Game build desktop/WebGL handles `ConsentUnsupported` and state does not allow ad requests; Editor still runs the emulator.

## [4.0.0] - 2026-12-05

### Dependency

- Dev installs Utils Core 4.2.0 and Pause 1.0.0 from RiseOn registry; Core uses the version released in the same batch.

### Change

- Dev tried popup ATT emulator to see gameplay and sound with pause via `IGameplayPauseHandler.EditorPause()` and `IAudioPauseHandler.EditorPause()` of `com.riseon.utils.pause` 1.0.0. Two handles hold until the popup is canceled, including close fade; Error callbacks, popups destroyed out of line, or failed view creation all release the handle. Closing a popup does not release another pause request from the game.

### Fix

- Dev build Android/iOS only checks SDK settings; The empty App ID SDK box blocks the build and there is a **Fill empty IDs** button on the Consent page. The button explains copying to empty cells of that SDK and supports Undo. The information box on the App ID clearly states whether editing the App ID or Test is written to the settings of the installed SDKs.
- Caller receives `FormatException` when GPP data is corrupted via task launch or privacy options; pack does not make a DoNotSell choice on the player's behalf. Privacy options error keeps previous valid State and does not broadcast StateChanged.

### Upgrade

- **Breaking with custom game pause Editor:** dev moved Utils Core's old pause implementation to `IGameplayPauseHandler` for gameplay and `IAudioPauseHandler` for sound (namespace `RiseOn.Core.Pause` ), explicitly implementing `OnPause()` / `OnResume()` for each seam. If using RiseOn Audio, let Audio provide the audio reality, do not register a second reality.
- Dev calls pause in game code using `Pause()` (all platforms) or `EditorPause()` (only works in Editor), keeping each `IDisposable` equal to `using` / `Dispose` for lifetime; The pause menu for both gameplay and sound needs two handles. Pack calls two `EditorPause()` directly, without checking the platform itself.
- Dev keeps the RiseOn registry scope `com.riseon` so that Package Manager can automatically install dependency `com.riseon.utils.pause` 1.0.0. The game uses pause by default without needing to change the Consent code or consent data; By default, pause gameplay is equal to `Time.timeScale` , sound is equal to `AudioListener.pause` .

## [3.2.0] - 2026-12-04

### Added

- Dev selects prefab notice with `ConsentNoticeView` and `UIDocument` at **Notice appearance > View prefab**; Pack transmits `ConsentNotice` with cancellation, keeps view through scene change and only marks read notice after Continue successfully.
- Dev changed **Sorting order** for prefab panels and all Editor simulations; default `31000` . The dev's PanelSettings asset remains the same when the pack creates a temporary panel.

### Fix

- Dev tried US privacy options in narrow viewport and found enough checkboxes in both states; line break label and hold the click area. GDPR's **Learn more** content opens/retracts by fading and changing height continuously, even when reversing in the middle of the animation.
- Android players see notifications according to the operating system morning/night, updating even when open. Alert iOS keeps native appearance; prefab according to the runtime theme class.
- Dev tested GDPR, US privacy options, ATT and notice in Editor using UI Toolkit under Editor skin, with fade and focus navigation; pack does not create an EventSystem or replace game modules/actions.

### Upgrade

- Dev installs Utils 4.1.0 from the RiseOn registry according to the dependency released in the same batch.
- Dev updates the dependency so that Package Manager installs `com.unity.modules.uielements` `1.0.0` . Games that use UI Toolkit exclusively do not need EventSystem for emulation; The game mixes the uGUI that configures the game's own input modules/actions.
- Dev customize notice to create UI Toolkit prefab according to `ConsentNoticeView` ; Leave the View prefab blank and keep the native notice. Consent data and stream API remain the same; No data migration or API required.

## [3.1.3] - 2026-12-04

### Fix

- Dev running Play mode sees every Consent dialog box using sorting order `31000` in the system overlay strip `30000Ã¢â‚¬â€œ32767` , instead of `short.MaxValue` .

### Upgrade

- Dev upgraded the package using `com.riseon.utils` from `4.0.0` ; Projects that install Utils separately need to raise dependencies according to this minimum and see instructions for upgrading major of Utils.
- Dev sets the sorting order of the game canvas to less than `31000` if he wants the Consent dialog box to be above in the Editor; Consent data and API remain the same.

## [3.1.2] - 2026-12-04

### Fix

- The maintainer uses the PascalCase local constant `Segments` in the preview Editor's circle and disk drawing functions; The number of paragraphs and drawings remains the same.

## [3.1.1] - 2026-12-03

### Fix

- Dev opens Project Settings to see the label `Tracking prompt (iOS)` with an ellipsis and reads the full name and instructions through the tooltip.

## [3.1.0] - 2026-12-03

### Fix

- The maintainer reads the summary of `ConsentEditorDialog` in one complete sentence, describing the dialog in Play mode.
- The maintainer uses `Palette.Gray` and references to the same name in US spelling in the Editor dialog.
- Dev reads summary `ConsentErrorKind.Misconfiguration` with item name `Privacy & messaging` displayed correctly thanks to valid XML escape.

### Added

- Dev writes Editor/build configuration test for another pack reading `ConsentBuildSettings.ChildDirected` without starting consent flow or editing assets. When there are no assets, the API defaults to ChildDirected being off; Check if existing Consent still blocks builds that lack settings.

## [3.0.0] - 2026-12-03

### Fix

- Maintainers use the same revision tooling for launcher, lint and release; The validator checks the meta/GUID at the plugin root `.androidlib` .

### General synchronization

- Maintainers use the launcher, checklist and lint/release workflow along with UPM revisions with SHA/digest checks. Dev runs `python tools/riseon.py check` according to CONTRIBUTING; The source repo holds tooling outside the archive package.

- Dev running Editor with Input System still receives correct input module; The default branch is behind compile guard so maintainers don't have to read branch `#else` .

### General synchronization

- The user looks up the source repository from the metadata package and installs the correct version of the manifest in the README example. Maintainers check C# bytes in worktree, Git blob and archive before release; version remains the same until release.

### Added

- Dev writes an SDK adapter using `ConsentFlow.RegisterPreRequestGate(Func<UniTask>)` at `BeforeSceneLoad` to wait for the SDK to initialize before each UMP request. Gate error passes the original exception to the two resulting tasks and does not call UMP; Projects without gate registration still run immediately.
- Android encapsulates consumer rules that preserve the bridge name UMP, notice, and the JNI callback when minifying.

### Change

- Dev only builds Android or iOS; pack blocks other targets before build. Editor still has preview.
- The game only reads `ConsentState` returned by the stream; constructor changed from public to internal. When upgrading, remove the `new ConsentState(...)` calls and get the status from `ConsentFlow` .
- Devs need `com.riseon.utils` to be at least 3.0.0 to use the section's new Alt+click callback.
- The Android and iOS implementations are compiled in the Editor, with runtime guards keeping native calls platform correct.

### Fix

- The GPP data lacks a header, Fibonacci, range, or payload saying `FormatException` has context, so that the thread keeps the opt-out policy when the selection cannot be read.
- The Dev edits the App ID and then Undo/Redo will simultaneously restore the Consent and the GMA/MAX/LevelPlay copy in one step, then save via DeferredSave. Build only fills in empty copies, keeping mismatch errors.
- Missing bootstrap on platforms that support error reporting via task instead of successful completion.
- The settings page places the tracking prompt just below Child Directed and indented one level; Alt+click Testing applies to child fields. Pack fields use `nameof` .
- The developer maintaining the package finds its own helper right at the end of the owner function; helpers are static local functions and receive context via parameters when needed.

## [2.1.0] - 2026-11-28

### Added

- WebGL and desktop builds: the game can be built without uninstalling the package. At build time, pack logs a warning instead of stopping the build; At runtime the thread writes an error and then completes immediately, allowing nothing, `PopResultAsync()` returns `ConsentUnsupported` , and `ShowPrivacyOptionsAsync()` throws `PlatformNotSupportedException` . See the Other Platforms section of the README.

## [2.0.0] - 2026-11-26

Large version because two changes to games using the pack are immediately visible upon upgrade: a new notification dialog when opening the game for the first time, and a list of tracking requests by language has been removed.

### Added

- The **Privacy Policy URL** section on the settings page, pre-filled with RiseOn's page, can be separated into separate pages for Android and iOS; `ConsentFlow.PrivacyPolicyUrl` and `ConsentFlow.OpenPrivacyPolicy()` for the in-game policy button.
- In the Editor, when playing, the drawing dialog box in Game view replaces the UMP form, ATT popup and notification dialog box, according to the shape of the real version and according to the Region of the Testing section; like on the computer, only the ATT popup stops the game through the pause editor mechanism of Utils. Option to keep across Plays; **Editor failure** gives UMP fake error, **Reset** forgets options. In batchmode, the notification dialog box is treated as a continue click, other dialog boxes receive a second button.
- Depends on `com.unity.ugui` , for dialogs in the Editor.

### Change

- Outside of the GDPR area, the first time you open the game, a dialog box notifies the operating system's privacy policy, with a button to open the **Privacy Policy URL** page; Players who opened the old version of the game also encountered it once after the update.
- RiseOn depends on the same release: `com.riseon.utils` 2.0.0.

### Cancel

- List of tracking questions by language and files created by the `InfoPlist.strings` pack: Tracking questions now have only one sentence in `Info.plist` . If the project has a list, build iOS with Replace once to remove the created `.lproj` pack folders.

## [1.0.2] - 2026-11-20

### Change

- Need Unity 6000.3, the version being used for development, instead of 6000.0, which has never been tried: `package.json` records `unity` , so Package Manager does not install the package into the older Unity project.
- RiseOn depends on the same release: `com.riseon.utils` 1.0.18.

## [1.0.1] - 2026-11-20

### Fix

- The project does not yet have an Odin Inspector: all assemblies of packs that use Odin are ignored, and there is only one error that says the pack needs Odin; Previously, the project reported a series of confusing compile errors.

## [1.0.0] - 2026-11-20

First version.
