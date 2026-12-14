# Unscrew 3D – base game

Puzzle tháo vít 3D theo tài liệu "Unscrew 3D – Thiết kế demo và cấu trúc dữ liệu level".
Unity **2022.3.62f3**, URP 14, C#. Mô hình, icon và âm thanh hiện là bản tạm sinh bằng code.

## Chạy

Mở `Assets/Game/Scenes/Main.unity`, đặt Game view tỉ lệ dọc (ví dụ 1080 x 2340), bấm Play.

- Chạm vít để tháo, kéo để xoay, lăn chuột hoặc chụm để zoom.
- Menu `Unscrew/Build/...` build bản Windows hoặc APK. APK cần cài module Android cho 2022.3.62f3 trong Unity Hub.

## Tự chỉnh game

Xem **[Docs/HUONG_DAN_CHINH_SUA.md](Docs/HUONG_DAN_CHINH_SUA.md)**: muốn chỉnh gì thì chọn object nào, cách làm level, cách thay art và âm thanh.

## Code ở đâu

| Thư mục | Nội dung |
|---|---|
| `Scripts/Core` | Luật chơi thuần C#, không dùng UnityEngine: `LevelState`, `BoxQueue`, `BoosterService`, `LevelLoader`, `LevelSolver`, `LevelRules` |
| `Scripts/Level` | Dựng mô hình, chặn vít (`BlockingService`), hộp, khay, input, `GameConfig` |
| `Scripts/UI`, `Scripts/Audio` | HUD, các màn hình, âm thanh, rung |
| `Scripts/App` | `GameApp` (luồng màn hình), lưu tiến độ, đọc level, `AutoPlayer` (chơi tự động để test) |
| `Editor` | Inspector riêng của `Game` và `Level`, lưu/mở level, validator, sinh 10 level demo, tạo asset và scene còn thiếu |
| `Tests/EditMode` | Test luật chơi, nội dung 10 level, và việc scene, prefab, `GameConfig` có đủ liên kết |
| `StreamingAssets/Levels` | `index.json` và `L001.json` … `L010.json` |

Luồng một lần chạm: `InputController` → `GameApp.OnTap` → `LevelState.TryRemove` trả về danh sách `GameEvent` → `LevelView.Play` diễn hoạt.
View không bao giờ tự sửa trạng thái.

## Chỗ tài liệu chưa nói rõ và cách đang làm

- **Thêm trường `size` cho part** (tùy chọn): kích thước của khối xám `proc/box`, `proc/cylinder`… Mesh thật không cần.
- **Búa:** nếu hộp cùng màu đang mở thì vít trong giỏ vào hộp luôn. Nếu không làm vậy, hộp đó có thể không bao giờ đầy.
- **Khay phụ của Chổi:** hoạt động như giỏ vít, tự bay sang hộp cùng màu và không tính vào điều kiện thua.
- **Vít tự do nhưng hết chỗ** (khay đầy, không có hộp cùng màu, vẫn còn nước khác): vít rung, không tháo.
- **Tia chặn** kéo dài vô hạn đúng như tài liệu, nên mái nhô ra xa phía trên vít cũng chặn.
- **Ngưỡng chạm 12 px** được nhân theo mật độ điểm ảnh; 12 px thật trên điện thoại chỉ khoảng 0,7 mm.
- **Giữ bao lâu cũng là một lần chạm**, miễn là không kéo.
- **Công cụ** xuất hiện dần: Chổi ở level 4, Khoan 5, Búa 6, Nam châm 7.
- **Màn cứu và màn thua** là bản tạm, chờ video demo bổ sung.

## Test

`Window > General > Test Runner > EditMode`, hoặc bản build Windows:

```
Unscrew3D.exe -autoplay 1,7b,9s -shots C:/shots -quit
```

`7` chơi lời giải mẫu, `7b` thử các công cụ, `9s` chơi tới khi hiện màn cứu, `7t` chạm thử khắp mặt mọi vít.

Dữ liệu playtest ghi vào `analytics.jsonl` trong `Application.persistentDataPath`.
