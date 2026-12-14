# AGENTS.md – Unscrew 3D

Quy tắc chung cho mọi AI làm việc trong dự án này (Antigravity, Claude).
Đọc file này và `README.md` trước khi làm bất cứ việc gì.

## Vai trò

- **PM** (người dùng): giao việc, duyệt spec, quyết định khi hai bên không thống nhất.
- **Claude**: viết spec (`Subagent/scripts/spec-by-claude.sh`), review code (`Subagent/scripts/review-by-claude.sh`), viết báo cáo chung (`Subagent/scripts/final-report.sh`). Không viết code.
- **Antigravity**: viết code và test theo spec, trả lời review, ghi dòng xác nhận cuối.
- Không AI nào được chạy git commit hay git push. Chỉ sửa file; PM tự commit, push và merge.

## Quy trình một việc

1. PM giao việc. Claude viết spec vào `docs/specs/<ten-viec>.md` theo `docs/specs/TEMPLATE.md`. PM đọc và duyệt.
2. Antigravity làm đúng spec. Spec không rõ thì ghi vào mục **Câu hỏi mở** của spec và dừng, chờ PM.
3. Code và test xong, Antigravity chạy review (xem mục Review và thống nhất).
4. Review ĐẠT hoặc đã qua 3 vòng: chạy báo cáo chung, Antigravity ghi dòng xác nhận.
5. PM đọc `.qc/ket-qua-chung.md`, mở Unity kiểm tra, rồi tự commit.

Mọi script chạy từ gốc dự án `D:\Unscrew3D`, qua bash:

```
bash Subagent/scripts/spec-by-claude.sh <ten-viec> "<mô tả việc>"
bash Subagent/scripts/review-by-claude.sh docs/specs/<ten-viec>.md [nhánh gốc, mặc định main]
bash Subagent/scripts/final-report.sh docs/specs/<ten-viec>.md
```

Folder `Subagent/` và `.qc/` nằm trong `.gitignore`, không bao giờ được commit.

## Dự án

- Unity **2022.3.62f3**, URP 14, C#. Scene chính: `Assets/Game/Scenes/Main.unity`.
- Cấu trúc code và luồng chạm: xem mục "Code ở đâu" trong `README.md`.
- Bốn assembly: `Unscrew.Core`, `Unscrew.Game`, `Unscrew.Editor`, `Unscrew.Tests`. Không thêm assembly mới nếu spec không yêu cầu.
- Level nằm ở `Assets/StreamingAssets/Levels` (`index.json`, `L001.json` …).

## Quy ước code

- `Scripts/Core` là C# thuần, `noEngineReferences: true`. Không dùng `UnityEngine` trong Core.
- Luật chơi chỉ đổi trong Core. View nhận danh sách `GameEvent` rồi diễn hoạt, **không bao giờ tự sửa trạng thái**.
- Tính năng mới phải chỉnh được trong Hierarchy/Inspector: dùng object trong scene, prefab, trường `[SerializeField]` có `[Tooltip]`. Không dựng UI bằng code lúc chạy.
- Số, màu, chữ, giá đặt trong `GameConfig` hoặc trường serialized, không viết cứng trong code.
- Đặt tên theo kiểu code hiện có: `PascalCase` cho kiểu, hàm và thuộc tính public; `camelCase` không gạch dưới cho trường private, bỏ chữ `private` (ví dụ `[SerializeField] float handDelay = 0.8f;`).
- Lỗi dữ liệu (level hỏng, thiếu liên kết) báo bằng `Debug.LogError` có tên file hoặc object, không để game văng ngoại lệ âm thầm.

## Không được đụng nếu spec không nói rõ

PM tự chỉnh game trong Unity, nên các file sau chứa công sức của PM:

- `Assets/Game/Scenes/Main.unity`, mọi prefab trong `Assets/Game/Prefabs`, `Assets/Game/Resources/GameConfig`, material, các file level.
- Không chạy menu `Unscrew/Setup/Reset ...` và không gọi `SceneBuilder`, `PrefabBuilder`, `LevelFactory` để dựng lại những file trên.
- Cần thêm object hoặc trường vào scene/prefab: ghi rõ trong spec và trong báo cáo cho PM tự làm, hoặc chỉ thêm mà không xóa, không đổi giá trị đang có.
- Không sửa `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `Backup/`, các file `.csproj` và `.sln`.

## Test

- Test nằm ở `Assets/Game/Tests/EditMode`. Mọi thay đổi luật chơi trong Core phải có test EditMode.
- Test hiện có phải vẫn đạt. Không xóa hay nới test cũ để cho qua.
- Unity của PM tắt Auto Refresh: sau khi sửa script, nhắc PM bấm Ctrl+R (ngoài Play mode) rồi chạy `Window > General > Test Runner > EditMode`.
- Khi Editor đang mở thì không chạy Unity batchmode được; ghi trong báo cáo những gì chưa tự kiểm tra.

## Review và thống nhất

- Claude ghi review vào `.qc/review.md`. Mỗi ý có số `R1`, `R2`…, mức **CHẶN**, **NÊN SỬA** hoặc **GỢI Ý**, vị trí `file:dòng`, trạng thái **CÒN MỞ** hoặc **ĐÓNG**. Dòng cuối là `KẾT LUẬN: ĐẠT` hoặc `KẾT LUẬN: CHƯA ĐẠT`.
- Antigravity xử lý từng ý còn mở và ghi vào `.qc/phan-hoi.md`, mỗi ý một dòng:
  - `R1 – ĐÃ SỬA: <sửa gì, ở đâu>`
  - `R2 – KHÔNG ĐỒNG Ý: <lý do cụ thể>`
  - `R3 – ĐỂ SAU: <lý do>` (chỉ cho ý NÊN SỬA hoặc GỢI Ý)
- Ý **CHẶN** phải sửa, hoặc phản bác có lý do. Không được bỏ qua.
- Sau khi sửa, chạy lại review. Số ý cũ giữ nguyên, ý mới đánh số tiếp.
- Tối đa **3 vòng**. Hết 3 vòng mà vẫn còn ý CHẶN mở thì dừng, chạy báo cáo chung, PM quyết định.

## Mẫu báo cáo chung

`.qc/ket-qua-chung.md` viết đúng mẫu sau:

```markdown
# Kết quả: <tên việc>

Spec: docs/specs/<ten-viec>.md
Số vòng review: <n>
Kết luận cuối: ĐẠT | CHƯA ĐẠT

## Đã làm
- <thay đổi chính, mỗi dòng một ý, kèm file>

## Ý review đã đóng
| Ý | Mức | Tóm tắt | Cách đóng (đã sửa / phản bác được chấp nhận) |
|---|---|---|---|

## Chưa thống nhất
| Ý | Mức | Ý của Claude | Ý của Antigravity |
|---|---|---|---|
(Ghi "Không có" nếu hai bên đã thống nhất hết.)

## Để sau
- <ý NÊN SỬA / GỢI Ý chưa làm, kèm lý do>

## PM cần tự làm trong Unity
- <thêm object, nối trường, bấm Ctrl+R, chạy test, kiểm tra bằng mắt…>

## Chưa kiểm tra được
- <những gì chưa chạy hoặc chưa thấy tận mắt>

## Xác nhận
- Claude: <đồng ý / không đồng ý với kết luận, một câu>
- Antigravity: 
```
