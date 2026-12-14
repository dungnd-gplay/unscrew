# Hướng dẫn tự chỉnh Unscrew 3D

Mọi thứ thấy trong game giờ là object trong Hierarchy, prefab hoặc file trong `Assets/Game`. Không cần sửa code.
Rê chuột lên tên trường trong Inspector để xem giải thích.

## Ba điều cần biết trước

1. **Sửa khi game không chạy.** Thay đổi trên object trong lúc Play sẽ mất khi dừng. Riêng prefab, `GameConfig` và material vẫn giữ.
2. **Lưu scene bằng Ctrl+S** sau khi sửa.
3. **Lỡ làm hỏng:** Ctrl+Z, hoặc menu `Unscrew/Setup/Reset Main Scene...` để đưa scene về mặc định (mất mọi sửa đổi trong scene đó).

## Bắt đầu từ object `Game`

Mở `Assets/Game/Scenes/Main.unity`, chọn `Game`. Trên cùng Inspector có:

| Nút | Tác dụng |
|---|---|
| **Play this level** | Chơi thẳng level đang chọn, không cần mở khóa |
| **Delete saved progress and coins** | Chơi lại từ đầu như người mới |
| **Play / Home / Loading / Hard Level / Win / Dialog** | Hiện màn đó để sửa. Không ảnh hưởng lúc chơi |
| **Level order** | Đổi thứ tự level |
| **Colors, tools, prices and texts** | Toàn bộ `GameConfig` ngay tại chỗ |

Muốn thấy mô hình khi đang sửa: chọn `Level`, chọn level rồi bấm **Show model**. Mô hình xem thử không được lưu vào scene.

## Muốn chỉnh gì thì vào đâu

### Bố cục màn chơi

Kệ hộp, khay vít và mô hình là đồ 3D, nhưng **luôn chạy theo các khung UI** trong `UI Screens/Play/Column`. Kéo khung, đừng kéo đồ 3D.

| Muốn chỉnh | Chọn |
|---|---|
| Vị trí, cỡ hàng hộp | `Box Area` |
| Vị trí, cỡ khay vít | `Tray Area` |
| Vị trí, cỡ mô hình (mọi level) | `Model Area` |
| Thanh trên cùng, chuỗi level | `Top Bar`, `Level Chain` |
| Nút công cụ | `Tools` (khoảng cách: trường `Step`) |
| Nút + của khay, bộ đếm, ngắm, zoom, dòng nhắc | `Tray Plus`, `Counters`, `Aim`, `Zoom`, `Banner` |
| Bàn tay chỉ dẫn | `UI Screens/Play/Hand` |
| Bề ngang tối đa trên máy tính bảng | `Column`, trường `Max Aspect` |

### Nhìn và cảm giác

| Muốn chỉnh | Chọn |
|---|---|
| Màu nền | `Background/Gradient`, `Top` và `Bottom` |
| Ánh sáng, bóng | `Sun` |
| Tốc độ xoay, quán tính, độ sáng gợi ý | `Level` |
| Vùng chạm vít | `Level`, phần `Touch`: `Min Touch Size` (tối thiểu, theo bề ngang màn hình), `Touch Scale` (so với cỡ vít) |
| Phân biệt chạm với kéo, bước lăn chuột | `Game`, phần `Input Controller` |
| Thời gian chờ gợi ý, chờ màn thắng, chờ màn cứu | `Game`, phần `Pace` |
| Hộp trượt vào, bay đi | `Main Camera/Box Bar` |
| Cỡ lỗ khay, màu cảnh báo lỗ cuối | `Main Camera/Tray` |
| Vít xoay ra, bay, rung | `Prefabs/Screw` |
| Chi tiết rơi, nháy đỏ khi bị vướng | `Prefabs/Part` |
| Hình hộp, vị trí 3 lỗ, nắp | `Prefabs/Box` |
| Ô trống trên kệ, lỗ khay | `Prefabs/Slot`, `Prefabs/TrayHole` |
| Độ bóng, chất liệu | `Resources/Materials` (Solid, Glass, Screw) và `Art/Materials` |

### Các màn và cửa sổ

| Muốn chỉnh | Chọn |
|---|---|
| Bản đồ level, nút Play | `UI Screens/Home`. Kéo từng nút level, con đường tự nối theo |
| Màn tải, màn báo level khó | `UI Windows/Loading`, `UI Windows/Hard Level` |
| Màn thắng, pháo giấy | `UI Windows/Win` |
| Hộp thoại (tạm dừng, mua, cứu, thua) | `UI Windows/Dialog`. Chữ nằm trong `GameConfig`, phần `Texts` |
| Kiểu nút dùng nhiều chỗ | `Prefabs/UI`: `ToolButton`, `DialogButton`, `LevelNode`, `Road`, `ChainNode`, `CoinCounter` |

Sửa prefab thì mọi nơi dùng nó đổi theo. Màu nút nằm ở trường `Color` của `Toy Button`, không phải ở `Image`.

### Âm thanh và rung

Chọn `Audio`. Danh sách `Sounds` có 13 tiếng, mỗi tiếng chỉnh được clip, âm lượng, độ lệch cao độ và rung.
`Streak Notes` là giai điệu khi đóng nhiều hộp liên tiếp.

### Màu, giá, công cụ, chữ

Chọn `Game`, mở phần `Colors, tools, prices and texts` (chính là file `Resources/GameConfig`):

- `Screw Colors`, `Part Colors`: bảng màu. Đổi mã màu thì thấy ngay. **Đổi tên** màu thì các level đang dùng tên cũ sẽ mất màu.
- `Tools`: tên, mô tả, giá, icon từng công cụ. `Hammer Radius`: tầm của búa.
- `Start Coins`, `Slot Price`, `Demo Coin Pack`: xu ban đầu, giá mở ô hộp, gói xu thử.
- `Texts`: chữ trong hộp thoại. Giữ nguyên `{0}`, `{1}` vì game điền số vào đó.

## Làm và sửa level

Menu `Unscrew/Levels/Open Level Editor Scene`, rồi chọn object `Level`.

1. Chọn level có sẵn, hoặc bấm **New level**.
2. Nút **Part** thêm chi tiết, **Screw** thêm vít vào chi tiết vừa chọn. Di chuyển, xoay bằng công cụ thường, nhân đôi bằng Ctrl+D.
3. Chọn chi tiết để đổi hình, cỡ, chất liệu, màu. Chọn vít để đổi màu, đầu vít, loại, và các chi tiết nó giữ. Vạch vàng là hướng vít đi ra.
4. Các trường bên dưới ba nhóm nút: luật của level (số ô hộp, số lỗ khay), số lượt công cụ, góc camera, xu thưởng, level khó.
5. **Check** báo lỗi mà không lưu. **Save** chỉ lưu khi level hợp lệ và giải được. **Save and play** lưu rồi chơi ngay.

Số vít mỗi màu phải chia hết cho sức chứa của hộp (mặc định 3).
Level nằm ở `StreamingAssets/Levels`. Sửa trong scene mà chưa bấm **Save** thì game chưa đổi.

## Thay bản tạm bằng đồ thật

| Thay gì | Làm thế nào |
|---|---|
| Icon giao diện | Kéo sprite mới vào `Image`, hoặc ghi đè file cùng tên trong `Art/UI` |
| Âm thanh | Kéo clip vào danh sách `Sounds` của `Audio`, hoặc ghi đè file trong `Art/Sounds` |
| Hộp, khay | Mở prefab, thay mesh và material |
| Vít | Gắn mesh vào `Prefabs/Screw` (trục Y hướng ra ngoài, bán kính mũ 0,13) |
| Chi tiết của mô hình | Đặt mesh vào `Resources/Meshes`, bật Read/Write, rồi ghi đường dẫn vào trường `Mesh` của chi tiết |
| Font | Đổi `Font` trên các `Text` trong scene và `Prefabs/UI` |

## Menu `Unscrew`

| Menu | Tác dụng |
|---|---|
| `Setup/Create Missing Assets` | Tạo lại những file bị xóa. Không đụng file đang có |
| `Setup/Reset Main Scene...` | **Mất** mọi sửa đổi trong `Main.unity` |
| `Setup/Reset 10 Demo Levels...` | **Ghi đè** L001–L010 |
| `Levels/Check All Levels` | Kiểm tra mọi level |
| `Levels/Render All Level Pictures` | Chụp lại ảnh nhỏ của các level |
| `Build/...` | Build bản Windows hoặc APK |
