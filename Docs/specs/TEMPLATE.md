# Spec: <tên việc>

Trạng thái: NHÁP | ĐÃ DUYỆT
Ngày: <yyyy-mm-dd>
Người viết: Claude · Người duyệt: PM

## 1. Mục tiêu

<Một đến ba câu: người chơi hoặc PM được gì sau việc này.>

## 2. Phạm vi

**Làm:**
- <…>

**Không làm:**
- <…>

## 3. Hiện trạng

<Code liên quan đang chạy thế nào, kèm file:dòng. Chỉ phần cần biết để làm việc này.>

## 4. Cấu trúc file

| File | Thêm / Sửa | Assembly | Nội dung |
|---|---|---|---|
| `Assets/Game/Scripts/...` | Sửa | Unscrew.Game | <…> |

## 5. Tên và giao diện

Chữ ký chính xác của mọi kiểu, hàm, trường, sự kiện mới hoặc bị đổi:

```csharp
// ví dụ
public sealed class Xxx
{
    public bool TryYyy(int id, List<GameEvent> events);
}
```

## 6. Dữ liệu và chỉnh trong Unity

- Trường serialized mới (tên, kiểu, mặc định, tooltip) và nằm trên object hoặc prefab nào.
- Thay đổi `GameConfig` hoặc định dạng level JSON (trường mới phải tùy chọn, level cũ vẫn đọc được).
- Việc PM phải tự làm trong scene hoặc prefab (thêm object, nối trường).

## 7. Quy ước riêng

<Chỉ ghi điều khác hoặc thêm vào AGENTS.md. Không có thì ghi "Theo AGENTS.md".>

## 8. Xử lý lỗi

| Tình huống | Cách xử lý |
|---|---|
| <dữ liệu thiếu / sai> | <LogError có tên file, bỏ qua, giá trị mặc định…> |

## 9. Test bắt buộc

Test EditMode trong `Assets/Game/Tests/EditMode`:

| Tên test | Kiểm tra gì |
|---|---|
| `<Class>_<TinhHuong>_<KetQua>` | <…> |

Test hiện có phải vẫn đạt.

## 10. Tiêu chí chấp nhận

- [ ] <Điều quan sát được, kiểm tra được trong Unity hoặc bằng test>
- [ ] Toàn bộ test EditMode đạt
- [ ] Không đổi scene, prefab, `GameConfig`, level ngoài những gì ghi ở mục 6

## 11. Câu hỏi mở

<Điều chưa rõ, cần PM trả lời trước khi làm. Không có thì ghi "Không có".>
