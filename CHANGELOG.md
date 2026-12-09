# Lịch sử thay đổi

Mọi thay đổi đáng kể của `com.riseon.consent` được ghi ở đây. Định dạng theo
[Keep a Changelog](https://keepachangelog.com/vi/1.1.0/), đánh số theo
[Semantic Versioning](https://semver.org/lang/vi/).

## [Unreleased]

## [6.0.1] - 2026-12-09

- Dev dùng giả lập Editor có theme phủ toàn bộ thanh cuộn, checkbox và các trạng thái tương tác trong dialog.

## [6.0.0] - 2026-12-08


### Thay đổi

- Dev cấu hình lịch boot theo profile của Bootstrapper 4.0.0; pack khai mặc định qua `CreateDefaults()` và giữ cấu hình nghiệp vụ riêng.
- Consumer nhận lỗi rõ khi chờ trước kích hoạt hoặc khi profile tắt step; dependency RiseOn khớp các version đã kiểm trong sandbox local.

## [5.0.1] - 2026-12-07

### Thay đổi

- Dev cài Bootstrapper tối thiểu 3.0.1 từ registry RiseOn để dùng prefab loading hợp lệ khi import project mới.

## [5.0.0] - 2026-12-06

- Dev cấu hình Error title / Error message trong Bootstrapper cho lỗi Consent; báo cáo vẫn giữ lỗi SDK. Dev mở shared App ID field không tạo asset; khi thiếu settings, nút Open Consent dẫn tới trang có Create settings.
- Dev nhận lỗi GPP qua Boot và waiter của attempt; Consent không phát thêm exception từ completion không được await.
- Dev tích hợp dùng `ConsentSdk.Boot` qua Bootstrapper; step mặc định bật, chặn gameplay và báo outcome theo contract BootResult.
- Dev bỏ lời gọi PopResultAsync và các callback Retry/Continue của result; dev xử lý recovery qua Bootstrapper và lấy task WhenReady mới sau Retry.
- Dev cài Bootstrapper tối thiểu 3.0.0 và Utils tối thiểu 5.1.1; dev gọi API trước Boot nhận lỗi rõ thay vì chờ ngầm.
- Dev tạo settings tại `Assets/RiseOn/Consent/Resources/`; dev chuyển asset cũ từ `Assets/RiseOn/Resources/` bằng Project window, giữ `.meta`, trước khi build mobile.
- Dev dùng Utils Pause tối thiểu 1.0.2; tác giả adapter khai Requires(ConsentSdk.Boot) thay RegisterPreRequestGate. Dev giữ prerequisite của adapter trong chính step adapter.
- Dev thấy Degraded có nguồn khi UMP dùng quyết định đã lưu; khi chưa có quyết định, người chơi chỉ Retry. Desktop/WebGL nhận NotApplicable với state cấm ads/tracking và một lỗi lúc Boot.
- Dev sửa settings để lưu ngay với Undo; dev không cần Apply hay Discard trên trang Consent.


## [4.0.1] - 2026-12-05

### Sửa

- Dev mở RiseOn > Consent khi chưa có settings trên desktop/WebGL thấy nút **Create settings** để cấu hình mobile hoặc giả lập Editor. Pack chỉ tạo asset khi dev bấm nút; build desktop/WebGL vẫn không cần settings.

- Dev dùng notice prefab UI Toolkit trên Android IL2CPP không còn kéo binding theme iOS vào Core. Pack đọc theme qua implementation Android, iOS hoặc Editor tương ứng; iOS giữ binding native và kiểu trả về bool một byte.
- Dev build desktop/WebGL không cần settings hoặc ID mobile của Consent. Player trả `ConsentUnsupported`, log một lỗi lúc khởi tạo và không gọi UMP, ATT hoặc notice; cấu hình sai trên Android/iOS vẫn chặn build.

### Nâng cấp

- Dev nâng từ 4.0.0 giữ nguyên API, prefab và dữ liệu consent. Game build desktop/WebGL xử lý `ConsentUnsupported` và state không cho request ads; Editor vẫn chạy giả lập.

## [4.0.0] - 2026-12-05

### Phụ thuộc

- Dev cài Utils Core 4.2.0 và Pause 1.0.0 từ registry RiseOn; Core dùng bản đã phát hành trong cùng đợt.

### Thay đổi

- Dev thử popup ATT giả lập thấy gameplay và âm thanh cùng pause qua `IGameplayPauseHandler.EditorPause()` và `IAudioPauseHandler.EditorPause()` của `com.riseon.utils.pause` 1.0.0. Hai handle giữ tới khi popup bị hủy, gồm fade đóng; callback lỗi, popup bị hủy ngoài luồng hoặc tạo view thất bại đều giải phóng handle. Popup đóng không giải phóng yêu cầu pause khác của game.

### Sửa

- Dev build Android/iOS chỉ kiểm settings SDK; ô App ID SDK trống chặn build và có nút **Fill empty IDs** ở trang Consent. Nút giải thích việc chép vào các ô trống của SDK đó và hỗ trợ Undo. Hộp thông tin trên App ID nêu rõ việc sửa App ID hoặc Test ghi vào settings của các SDK đã cài.
- Caller nhận `FormatException` khi dữ liệu GPP hỏng qua task launch hoặc privacy options; pack không tạo lựa chọn DoNotSell thay người chơi. Privacy options lỗi giữ State hợp lệ trước đó và không phát StateChanged.

### Nâng cấp

- **Breaking với game tùy biến pause Editor:** dev chuyển hiện thực pause cũ của Utils Core sang `IGameplayPauseHandler` cho gameplay và `IAudioPauseHandler` cho âm thanh (namespace `RiseOn.Utils.Pause`), hiện thực tường minh `OnPause()`/`OnResume()` cho từng seam. Nếu dùng RiseOn Audio, để Audio cung cấp hiện thực âm thanh, không đăng ký thêm hiện thực thứ hai.
- Dev gọi pause trong code game dùng `Pause()` (mọi nền tảng) hoặc `EditorPause()` (chỉ có tác dụng trong Editor), giữ từng `IDisposable` bằng `using`/`Dispose` theo lifetime; menu pause cả gameplay và âm thanh cần hai handle. Pack gọi hai `EditorPause()` trực tiếp, không tự kiểm nền tảng.
- Dev giữ scope registry RiseOn `com.riseon` để Package Manager tự cài dependency `com.riseon.utils.pause` 1.0.0. Game dùng pause mặc định không cần đổi code Consent hoặc dữ liệu consent; mặc định pause gameplay bằng `Time.timeScale`, âm thanh bằng `AudioListener.pause`.

## [3.2.0] - 2026-12-04

### Thêm

- Dev chọn prefab notice có `ConsentNoticeView` và `UIDocument` tại **Notice appearance > View prefab**; pack truyền `ConsentNotice` cùng cancellation, giữ view qua đổi scene và chỉ đánh dấu notice đã đọc sau Continue thành công.
- Dev đổi **Sorting order** cho panel prefab và mọi giả lập Editor; mặc định `31000`. PanelSettings asset của dev giữ nguyên khi pack tạo panel tạm.

### Sửa

- Dev thử privacy options Mỹ ở viewport hẹp thấy đủ checkbox ở cả hai trạng thái; nhãn xuống dòng và giữ vùng bấm. Nội dung **Learn more** của GDPR mở/thu bằng fade và đổi chiều cao liên tục, kể cả khi bấm đảo chiều giữa animation.
- Người chơi Android thấy notice theo sáng/tối hệ điều hành, cập nhật cả khi đang mở. Alert iOS giữ appearance native; prefab theo lớp theme runtime.
- Dev thử GDPR, privacy options Mỹ, ATT và notice trong Editor bằng UI Toolkit theo skin Editor, có fade và điều hướng focus; pack không tạo EventSystem hoặc thay module/actions của game.

### Nâng cấp

- Dev cài Utils 4.1.0 từ registry RiseOn theo dependency đã phát hành cùng đợt.
- Dev cập nhật dependency để Package Manager cài `com.unity.modules.uielements` `1.0.0`. Game dùng riêng UI Toolkit không cần EventSystem cho giả lập; game trộn uGUI cấu hình input module/actions của chính game.
- Dev tuỳ biến notice tạo prefab UI Toolkit theo `ConsentNoticeView`; để View prefab trống giữ notice native. Dữ liệu consent và API luồng giữ nguyên; không có migration dữ liệu hay API bắt buộc.

## [3.1.3] - 2026-12-04

### Sửa

- Dev chạy Play mode thấy mọi hộp thoại Consent dùng sorting order `31000` trong dải overlay hệ thống `30000–32767`, thay cho `short.MaxValue`.

### Nâng cấp

- Dev nâng pack dùng `com.riseon.utils` từ `4.0.0`; project cài Utils riêng cần nâng dependency theo minimum này và xem hướng dẫn nâng major của Utils.
- Dev đặt sorting order của canvas game nhỏ hơn `31000` nếu muốn hộp thoại Consent nằm phía trên trong Editor; dữ liệu consent và API giữ nguyên.

## [3.1.2] - 2026-12-04

### Sửa

- Người bảo trì dùng hằng local `Segments` theo PascalCase trong hai hàm vẽ vòng và đĩa của preview Editor; số đoạn và hình vẽ giữ nguyên.

## [3.1.1] - 2026-12-03

### Sửa

- Dev mở Project Settings hẹp thấy nhãn `Tracking prompt (iOS)` thu bằng dấu ba chấm và đọc tên đầy đủ cùng hướng dẫn qua tooltip.

## [3.1.0] - 2026-12-03

### Sửa

- Người bảo trì đọc summary của `ConsentEditorDialog` theo một câu trọn vẹn, mô tả dialog trong Play mode.
- Người bảo trì dùng `Palette.Gray` và các tham chiếu cùng tên theo chính tả Mỹ trong dialog Editor.
- Dev đọc summary `ConsentErrorKind.Misconfiguration` với tên mục `Privacy & messaging` hiển thị đúng nhờ escape XML hợp lệ.

### Thêm

- Dev viết kiểm cấu hình Editor/build cho pack khác đọc `ConsentBuildSettings.ChildDirected` mà không khởi động consent flow hoặc sửa asset. Khi chưa có asset, API trả mặc định ChildDirected tắt; kiểm Consent hiện có vẫn chặn build thiếu settings.

## [3.0.0] - 2026-12-03

### Sửa

- Người bảo trì dùng cùng revision tooling cho launcher, lint và release; validator kiểm meta/GUID ở gốc plugin `.androidlib`.

### Đồng bộ chung

- Người bảo trì dùng launcher, checklist và workflow lint/release cùng revision UPM có kiểm SHA/digest. Dev chạy `python tools/riseon.py check` theo CONTRIBUTING; repo nguồn giữ tooling ngoài archive package.

- Dev chạy Editor với Input System vẫn nhận đúng input module; nhánh mặc định nằm sau compile guard để người bảo trì không phải đọc nhánh `#else`.

### Đồng bộ chung

- Người dùng tra repository nguồn từ metadata package và cài đúng version của manifest trong ví dụ README. Người bảo trì kiểm bytes C# trong worktree, Git blob và archive trước khi phát hành; version giữ nguyên tới bước phát hành.

### Thêm

- Dev viết adapter SDK dùng `ConsentFlow.RegisterPreRequestGate(Func<UniTask>)` tại
  `BeforeSceneLoad` để đợi SDK khởi tạo trước mỗi UMP request. Gate lỗi truyền nguyên
  exception vào hai task kết quả và không gọi UMP; project không đăng ký gate vẫn chạy ngay.
- Android đóng gói consumer rules giữ tên bridge UMP, notice và callback JNI khi minify.

### Đổi

- Dev chỉ build Android hoặc iOS; pack chặn target khác trước build. Editor vẫn có preview.
- Game chỉ đọc `ConsentState` do luồng trả về; constructor đổi từ public thành internal.
  Khi nâng cấp, bỏ các lời gọi `new ConsentState(...)` và lấy trạng thái từ `ConsentFlow`.
- Dev cần `com.riseon.utils` tối thiểu 3.0.0 để dùng callback Alt+click mới của section.
- Android và iOS implementation cùng được compile trong Editor, với runtime guard giữ native call đúng nền tảng.

### Sửa

- Dữ liệu GPP thiếu header, Fibonacci, range hoặc payload báo `FormatException` có ngữ
  cảnh, để luồng giữ chính sách opt-out khi không đọc được lựa chọn.
- Dev sửa App ID rồi Undo/Redo sẽ khôi phục đồng thời Consent và bản sao GMA/MAX/LevelPlay
  trong một bước, rồi lưu qua DeferredSave. Build chỉ điền bản sao rỗng, giữ lỗi mismatch.
- Thiếu bootstrap trên nền tảng hỗ trợ báo lỗi qua task thay vì hoàn tất thành công.
- Trang settings đặt tracking prompt ngay dưới Child Directed và thụt một mức;
  Alt+click Testing áp dụng tới các field con. Các field của pack dùng `nameof`.
- Dev bảo trì pack tìm helper riêng ngay cuối hàm sở hữu; các helper là static
  local function và nhận context qua tham số khi cần.

## [2.1.0] - 2026-11-28

### Thêm

- WebGL và bản build desktop: game build được mà không phải gỡ pack. Lúc build, pack ghi
  một cảnh báo thay vì dừng build; lúc chạy luồng ghi một lỗi rồi hoàn thành ngay, không
  cho phép gì, `PopResultAsync()` trả `ConsentUnsupported`, và
  `ShowPrivacyOptionsAsync()` ném `PlatformNotSupportedException`. Xem mục Nền tảng
  khác của README.

## [2.0.0] - 2026-11-26

Bản lớn vì hai thay đổi game đang dùng pack thấy ngay khi nâng: hộp thoại thông báo
mới ở lần mở game đầu tiên, và danh sách câu xin tracking theo ngôn ngữ bị bỏ.

### Thêm

- Mục **Privacy Policy URL** trên trang settings, điền sẵn trang của RiseOn, tách
  được thành trang riêng cho Android và iOS; `ConsentFlow.PrivacyPolicyUrl` và `ConsentFlow.OpenPrivacyPolicy()` cho nút chính
  sách trong game.
- Trong Editor, khi Play, hộp thoại vẽ trong Game view thay cho form UMP, popup ATT và
  hộp thoại thông báo, theo dáng của bản thật và theo Region của mục Testing; như trên
  máy, chỉ popup ATT dừng game qua cơ chế pause Editor của Utils. Lựa
  chọn giữ qua các lần Play; **Editor failure** cho UMP giả lỗi, **Reset** quên các
  lựa chọn. Ở batchmode, hộp thoại thông báo coi như bấm tiếp tục, các hộp thoại khác
  nhận nút thứ hai.
- Phụ thuộc `com.unity.ugui`, cho các hộp thoại trong Editor.

### Đổi

- Ngoài vùng GDPR, lần mở game đầu tiên hiện hộp thoại thông báo chính sách quyền
  riêng tư của hệ điều hành, có nút mở trang **Privacy Policy URL**; người chơi đã mở
  game bản cũ cũng gặp nó một lần sau khi cập nhật.
- Phụ thuộc RiseOn lên bản phát hành cùng đợt: `com.riseon.utils` 2.0.0.

### Bỏ

- Danh sách câu xin tracking theo ngôn ngữ và các file `InfoPlist.strings` pack tạo:
  câu xin tracking giờ chỉ có một câu trong `Info.plist`. Project từng có danh sách
  thì build iOS kiểu Replace một lần để bỏ các thư mục `.lproj` pack đã tạo.

## [1.0.2] - 2026-11-20

### Đổi

- Cần Unity 6000.3, bản đang dùng để phát triển, thay cho 6000.0 chưa từng được thử:
  `package.json` ghi `unity`, nên Package Manager không cài pack vào project Unity cũ
  hơn.
- Phụ thuộc RiseOn lên bản phát hành cùng đợt: `com.riseon.utils` 1.0.18.

## [1.0.1] - 2026-11-20

### Sửa

- Project chưa có Odin Inspector: mọi assembly của pack dùng Odin được bỏ qua, và chỉ còn một lỗi
  nói pack cần Odin; trước đó project báo thêm hàng loạt lỗi compile khó hiểu.

## [1.0.0] - 2026-11-20

Bản đầu tiên.