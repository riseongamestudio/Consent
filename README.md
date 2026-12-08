# RiseOn Consent

Dev cấu hình pack tại **Project Settings > RiseOn > Consent** và cấu hình bước khởi động tại **RiseOn > Bootstrapper**.
Dev bấm **Create settings** để tạo asset; mở trang chỉ đọc trạng thái, không tạo asset.

## Mục lục

- [Yêu cầu](#yêu-cầu)
- [Cài đặt](#cài-đặt)
- [Tổng quan](#tổng-quan)
- [Hướng dẫn nhanh](#hướng-dẫn-nhanh)
- [Cài đặt của project](#cài-đặt-của-project)
- [Thành phần](#thành-phần)
- [Lịch sử thay đổi](#lịch-sử-thay-đổi)
- [Giấy phép](#giấy-phép)

## Yêu cầu

| Phụ thuộc | Version tối thiểu | Cách có | Dev dùng cho |
|---|---|---|---|
| Unity | 6000.3 | Dev cài qua Unity Hub | Dev mở và build project |
| Odin Inspector | Bản hỗ trợ Unity 6000.3 | Dev cài từ Asset Store | Dev dùng trang settings; thiếu Odin chỉ assembly Requirements báo lỗi |
| `com.cysharp.unitask` | 2.5.11 | Package Manager tự lấy từ OpenUPM | Dev await API runtime của pack |
| `com.riseon.utils` | 6.0.0 | Package Manager tự lấy từ registry RiseOn | Dev dùng controls và refactor trong Editor |
| `com.riseon.utils.pause` | 1.0.2 | Package Manager tự lấy từ registry RiseOn | Dev giữ pause khi consent đang hỏi người chơi |
| `com.google.external-dependency-manager` | 1.2.189 | Package Manager tự lấy từ OpenUPM | Dev resolve thư viện UMP native |
| `com.unity.modules.androidjni` | 1.0.0 | Package Manager tự lấy từ Unity Registry | Dev gọi bridge Android |
| `com.unity.ugui` | 2.0.0 | Package Manager tự lấy từ Unity Registry | Dev kiểm prefab có EventSystem |
| `com.unity.modules.uielements` | 1.0.0 | Package Manager tự lấy từ Unity Registry | Dev chạy dialog UI Toolkit |
| `com.riseon.bootstrapper` | 4.0.0 | Package Manager tự lấy từ registry RiseOn | Dev điều phối Boot và recovery |

## Cài đặt

Dev cài Odin trước, rồi thêm các registry còn thiếu vào `Packages/manifest.json`.
Dev dùng scope rộng; scope `com.google.firebase` cụ thể hơn sẽ được ưu tiên so với `com.google`.

<!-- riseon:self-install -->
```json
{
  "scopedRegistries": [
    { "name": "RiseOn", "url": "https://upm.riseongamestudio.com", "scopes": ["com.riseon"] },
    { "name": "OpenUPM", "url": "https://package.openupm.com", "scopes": ["com.cysharp", "com.google", "com.annulusgames"] }
  ],
  "dependencies": { "com.riseon.consent": "6.0.0" }
}
```
<!-- /riseon:self-install -->

Dev dùng source local bằng `"com.riseon.consent": "file:D:/path/to/Consent"`.
Dev cài qua Git URL vẫn khai đủ registry để Package Manager resolve dependency:

```text
https://github.com/riseongamestudio/Consent.git
```

## Tổng quan

Dev để `ConsentSdk.Boot` được catalog Bootstrapper phát hiện; step mặc định bật và chặn gameplay.
Tác giả adapter khai `Requires(ConsentSdk.Boot)` trước khi dùng quyết định consent.
Dev cấu hình UMP trong AdMob > Privacy & messaging; form GDPR và US-state thuộc UMP.
Người chơi ngoài vùng GDPR đọc notice ở lần đầu, rồi trên iOS trả lời ATT nếu trạng thái còn NotDetermined và game không dành cho trẻ em.
Dev dùng notice mặc định native trên Android/iOS; Editor dùng UI Toolkit theo skin, không cần EventSystem.

## Hướng dẫn nhanh

Dev kiểm outcome trước khi đọc state; task Boot trả outcome của attempt hiện tại, sau Retry dev lấy lại task mới.

```csharp
using RiseOn.Bootstrapper;
using RiseOn.Consent;

var result = await ConsentSdk.Boot.WhenReady();
if (result.Outcome is BootOutcome.Succeeded or BootOutcome.Degraded) {
    var state = await ConsentFlow.WaitUntilCompleteAsync();
    if (state.PrivacyOptionsRequired) privacyButton.Show();
}
```

Dev gọi `ShowPrivacyOptionsAsync()` cho nút đổi lựa chọn và `OpenPrivacyPolicy()` cho nút mở chính sách.
Dev đăng ký `StateChanged` để cập nhật lựa chọn mới; `State` là null khi chưa hoàn thành.
Dev gọi `WaitUntilCompleteAsync()` trước Boot nhận InvalidOperationException; attempt lỗi truyền exception ngay cho bên đang chờ.

## Khi UMP lỗi

| Outcome | Dev xử lý |
|---|---|
| Succeeded | Dev dùng quyết định mới, kể cả người chơi từ chối tracking |
| Degraded | Dev kiểm Source: UMP lỗi nhưng quyết định lưu từ lần mở trước vẫn hợp lệ |
| Failed | Dev đọc Failure.Domain/Code/Phase/Exception trong report và sửa cấu hình hoặc cho người chơi Retry qua Bootstrapper |
| NotApplicable | Dev giữ trạng thái cấm ads/tracking và opt-out bán dữ liệu trên desktop/WebGL |
| Skipped | Dev thấy lý do từ Bootstrapper khi tắt step; không coi Consent là ready |

Dev dùng Retry khi UMP chưa có quyết định; step không cung cấp Continue hoặc Skip để vượt qua quyết định bắt buộc.
Dev sửa AdMob app ID/message khi Failure.Code là Misconfiguration; Network và Internal vẫn giữ lỗi thật trong report.
Dev sửa dữ liệu GPP nếu Failure.Exception là FormatException; state chưa được công bố.
Dev mở privacy options gặp GPP sai nhận FormatException và giữ state hợp lệ trước đó.

## Nền tảng khác

Dev build desktop/WebGL không bị validator mobile chặn và không cần app ID mobile.
Dev chạy Boot trên player đó nhận NotApplicable kèm lý do và đúng một log lỗi Consent; pack không gọi UMP, ATT hoặc notice native.
Dev dùng `ConsentFlow.State` sau outcome này để đọc state không cho phép ads/tracking, không có privacy options.

## Cài đặt của project

Dev bấm Create settings để lưu `Assets/RiseOn/Consent/Resources/RiseOnConsentSettings.asset`.
Dev sửa các field trên trang để lưu ngay với Undo; trang không có thay đổi chờ Apply nên rời trang không cần hỏi.
Dev bấm Configure startup để sửa Enabled, Background, progress và recovery tại Bootstrapper; mặc định Consent chặn gameplay.
Dev điền AdMob app ID Android/iOS, URL chính sách và câu tracking iOS; bật Test chỉ để dùng app ID mẫu của Google khi thử.
Dev dùng các nút sửa ở đầu trang để đồng bộ app ID với SDK quảng cáo; validator không tự đồng bộ.
Dev tắt Consent Flow riêng của AppLovin MAX và xóa tracking prompt riêng của Google Mobile Ads để tránh hỏi trùng; trang báo nút sửa.
Dev bật Child directed cho game trẻ em; pack không hỏi ATT và không cho plugin khác ghi tracking prompt vào Info.plist.

## Thử form

Dev mở Testing the form, chọn Region và Editor failure, rồi vào Play để chạy đúng ConsentSdk.Boot.
Dev dùng Reset để xóa lựa chọn mô phỏng/notice trên máy này và thử lần mở đầu; test device IDs chỉ áp dụng Development Build.
Dev thử EEA, RegulatedUSState và Other; người chơi từ chối vẫn là quyết định hợp lệ.
Dev chọn Notice appearance > View prefab nếu cần notice riêng kế thừa ConsentNoticeView với UIDocument và PanelSettings.
Dev để View prefab trống để dùng dialog native trên thiết bị; setting chỉ thay notice, không thay UMP hoặc ATT.
Dev giữ sorting order mặc định 31000 cho mô phỏng/notice hoặc chỉnh trong settings; pack không tạo EventSystem.

## Thành phần

| API | Dev dùng cho |
|---|---|
| ConsentSdk.Boot | Dev await outcome hoặc tác giả pack khai Requires |
| ConsentFlow | Dev đọc State, await attempt, mở privacy options/chính sách và nghe StateChanged |
| ConsentState | Dev đọc CanRequestAds, HasUserConsent, TrackingStatus, DoNotSell, ChildDirected và PrivacyOptionsRequired |
| ConsentNoticeView | Dev làm prefab notice UI Toolkit tùy biến |

## Lịch sử thay đổi

Dev nâng cấp xem [CHANGELOG.md](CHANGELOG.md) và thực hiện các bước trong mục Unreleased.

## Profile khởi động

Dev cấu hình bật/tắt, chặn/nền, predecessor, weight, text, action lỗi và ngưỡng chậm trong **Project Settings > RiseOn > Bootstrapper**, theo từng profile. Pack chỉ khai `CreateDefaults()` và dependency bắt buộc; settings nghiệp vụ vẫn thuộc pack này.

Auto mặc định kích hoạt boot một lần từ scene đầu tiên (scene chưa gán dùng Default). Dev muốn kích hoạt chủ động tắt Auto và gọi `BootSdk.Start(BootProfiles.Gameplay)` sau khi Apply profile keys; hàm trả ngay cùng `BootRun` khi gọi lại cùng profile. Dev `await BootSdk.Completed` để chờ bước chặn hoặc gọi `WhenReady()` trên BootStep tương ứng của pack để đọc kết quả bước. Chờ trước kích hoạt hoặc bước bị tắt báo lỗi rõ; profile khác sau kích hoạt bị từ chối. Dev đọc Snapshot/Report để xem cả bước nền.

## Giấy phép

Dev phân phối xem giấy phép MIT trong [LICENSE.md](LICENSE.md).
