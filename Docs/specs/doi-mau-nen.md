# Spec: Đổi màu nền theo từng level

Trạng thái: NHÁP
Ngày: 2026-12-14
Người viết: Claude · Người duyệt: PM

## 1. Mục tiêu

Mỗi level có thể chọn một bộ màu nền riêng (gradient trên/dưới phía sau mô hình) bằng tên, ví dụ `"background": "sunset"`.
PM tự thêm, sửa bộ màu trong `GameConfig` và chọn bộ màu cho level trong Level Editor, không cần sửa code.
Level không ghi `background` thì vẫn dùng đúng màu nền đang đặt trong scene, nên 10 level hiện có trông y như cũ.

## 2. Phạm vi

**Làm:**
- Thêm trường tùy chọn `background` (tên bộ màu) vào `LevelData` và file level JSON. Không tăng `schemaVersion`.
- Thêm danh sách bộ màu nền có tên (`backgrounds`) vào `GameConfig`, mỗi bộ có màu `top` và `bottom`.
- `GradientImage` cho phép đổi màu lúc chạy.
- `GameApp` đổi màu nền `Background > Gradient` mỗi khi bắt đầu một level: theo bộ màu của level, hoặc trả về màu gốc của scene khi level không chọn.
- Level Editor: ô `Background` trong inspector của `LevelAuthoring` là danh sách chọn các tên trong `GameConfig`. Xuất ra JSON đúng, mở rồi lưu lại không đổi file.
- `LevelValidator` báo lỗi khi level ghi tên bộ màu không có trong `GameConfig`.
- Thêm một dòng vào `Docs/HUONG_DAN_CHINH_SUA.md` chỉ cách đổi màu nền theo level.
- Test EditMode (mục 9).

**Không làm:**
- Không gán `background` cho level L001–L010, không sửa file level nào.
- Không đổi nền màn Home (object `Background` nằm trong màn Home, dòng 4581 của `Main.unity`), không đổi màu nền camera, không đổi nền scene `LevelEditor.unity`.
- Không có ảnh nền, skybox, hay hiệu ứng chuyển màu dần giữa hai level. Màu đổi ngay khi level bắt đầu.
- Không cập nhật màu nền ngay lúc đang chơi khi PM sửa `GameConfig` (thấy ở level kế tiếp hoặc khi chơi lại).
- Không đổi luật chơi, không đụng `LevelState`, `LevelRules.CheckData`, `LevelSolver`.
- Không chạy `SceneBuilder`, `PrefabBuilder`, `LevelFactory`, không chạy menu `Unscrew/Setup/Reset ...`.

## 3. Hiện trạng

- **Nền khi chơi** là object `Background` (Canvas Screen Space - Camera, `planeDistance` 80, `sortingOrder` -100, `Main.unity:9565`–`9592`), con là `Gradient` có component `GradientImage` (`Main.unity:4204`). Màu PM đang đặt: `top` = `#6C8FD6` (0.4235, 0.5608, 0.8392), `bottom` = `#C9DDF2` (0.7882, 0.8667, 0.9490) (`Main.unity:4249`–`4250`). Object này được tạo lần đầu bởi `SceneBuilder.Background` (`Assets/Game/Editor/SceneBuilder.cs:84`–`92`); từ đó scene thuộc về PM.
- **`GradientImage`** (`Assets/Game/Scripts/UI/GradientImage.cs:10`–`11`) có hai trường private `top`, `bottom`, chỉ đọc trong `OnPopulateMesh`. Không có cách nào đổi màu từ code khác.
- Trong `Main.unity` còn một `GradientImage` khác tên `Background` thuộc màn Home (`Main.unity:4581`). Việc này **không** dùng cái đó.
- **`LevelData`** (`Assets/Game/Scripts/Core/LevelData.cs:7`–`25`) là C# thuần trong Core, không có trường nào về nền.
- **`LevelLoader`** (`Assets/Game/Scripts/Core/LevelLoader.cs:14`–`20`) dùng `NullValueHandling.Ignore`: trường `null` không ghi ra JSON, trường thiếu trong JSON giữ giá trị mặc định. `Migrate` (`:46`–`59`) chỉ cần khi đổi nghĩa dữ liệu cũ; trường mới tùy chọn không cần migrate.
- **`GameConfig`** (`Assets/Game/Scripts/Level/GameConfig.cs`) giữ màu theo tên bằng `NamedColor` (`:15`–`21`), danh sách `screwColors`, `partColors` (`:54`–`72`), tra bằng `Find` (`:129`–`134`). Trường mới thêm vào đây sẽ lấy giá trị khởi tạo trong code khi asset `Resources/GameConfig` cũ chưa có trường đó, nên không cần sửa asset.
- **`GameApp.RunLevel`** (`Assets/Game/Scripts/App/GameApp.cs:146`–`148`) là chỗ duy nhất bắt đầu một level (kể cả chơi lại, `StartLevel` ở `:137`). Nhóm `[Header("World")]` ở `:24`–`26` giữ `view`, `input`.
- **Level Editor**: `LevelExporter.FromScene` (`Assets/Game/Editor/LevelExporter.cs:98`–`105`) chép `header` qua `JsonUtility`. `JsonUtility` biến chuỗi `null` thành `""`, nên các trường tùy chọn phải đưa `""` về `null` (như `model.icon` ở `:103`), nếu không test `SceneTests.LevelsSurviveOpeningAndSaving` (`Assets/Game/Tests/EditMode/SceneTests.cs:86`–`96`) sẽ hỏng vì file ghi thêm `"background": ""`.
- `LevelAuthoringEditor` (`Assets/Game/Editor/Inspectors.cs:194`–`197`) vẽ mọi trường của `header` bằng `PropertyField`, trừ `parts`, `screws`, `schemaVersion`. Danh sách chọn tên màu có sẵn kiểu `ColorNameDrawer` (`Inspectors.cs:228`–`251`), nhưng không gắn attribute được vào `LevelData` vì Core không dùng `UnityEngine`.
- **`LevelValidator.Check`** (`Assets/Game/Editor/LevelValidator.cs:64`–`67`) chạy `LevelRules.CheckData` rồi dừng nếu có lỗi.
- **`SceneTests.MainSceneIsComplete`** (`SceneTests.cs:37`–`46`) báo hỏng khi một trường tham chiếu serialized của script `Unscrew.Game` trong `Main.unity` bị để trống.
- `Docs/HUONG_DAN_CHINH_SUA.md:47` đang ghi: "Màu nền | `Background/Gradient`, `Top` và `Bottom`".

## 4. Cấu trúc file

| File | Thêm / Sửa | Assembly | Nội dung |
|---|---|---|---|
| `Assets/Game/Scripts/Core/LevelData.cs` | Sửa | Unscrew.Core | Thêm `public string background;` vào `LevelData` |
| `Assets/Game/Scripts/Level/GameConfig.cs` | Sửa | Unscrew.Game | Thêm struct `NamedBackground`, danh sách `backgrounds` có giá trị mặc định, hàm `TryBackground` |
| `Assets/Game/Scripts/UI/GradientImage.cs` | Sửa | Unscrew.Game | Thêm thuộc tính `Top`, `Bottom` và hàm `SetColors` |
| `Assets/Game/Scripts/App/GameApp.cs` | Sửa | Unscrew.Game | Thêm trường `background`, nhớ màu gốc trong `Start`, hàm `ApplyBackground` gọi đầu `RunLevel` |
| `Assets/Game/Editor/LevelExporter.cs` | Sửa | Unscrew.Editor | `FromScene`: `""` → `null` cho `background` |
| `Assets/Game/Editor/LevelValidator.cs` | Sửa | Unscrew.Editor | Thêm `CheckBackground`, gọi trong `Check` |
| `Assets/Game/Editor/Inspectors.cs` | Sửa | Unscrew.Editor | `LevelAuthoringEditor`: vẽ `background` bằng danh sách chọn |
| `Assets/Game/Tests/EditMode/BackgroundTests.cs` | Thêm | Unscrew.Tests | Test ở mục 9 |
| `Docs/HUONG_DAN_CHINH_SUA.md` | Sửa | – | Sửa dòng 47 và thêm một dòng ở mục "Làm và sửa level" |

Không thêm assembly. Không sửa `Main.unity`, prefab, asset `GameConfig`, file level.

## 5. Tên và giao diện

```csharp
// Assets/Game/Scripts/Core/LevelData.cs  (namespace Unscrew.Core)
public class LevelData
{
    // ... các trường cũ giữ nguyên, thêm ngay sau "public CameraData camera":
    /// <summary>Optional: name of a background in GameConfig. Null or empty keeps the colors set in the scene.</summary>
    public string background;
}
```

```csharp
// Assets/Game/Scripts/Level/GameConfig.cs  (namespace Unscrew.Game)
public sealed class GameConfig : ScriptableObject
{
    [Serializable]
    public struct NamedBackground
    {
        public string name;
        [Tooltip("Color at the top of the screen")] public Color top;
        [Tooltip("Color at the bottom of the screen")] public Color bottom;
        public NamedBackground(string n, string topHex, string bottomHex); // giống NamedColor, parse bằng ColorUtility.TryParseHtmlString
    }

    // Đặt ngay sau glassAlpha, trước [Header("Model pieces...")]
    [Header("Level backgrounds. A level picks one by name in its \"background\" field")]
    [Tooltip("A level without a background, or with an empty one, keeps the colors of Background > Gradient in the scene")]
    public List<NamedBackground> backgrounds = new List<NamedBackground>
    {
        new NamedBackground("sky",    "#6C8FD6", "#C9DDF2"),
        new NamedBackground("sunset", "#E9866A", "#FBD9B0"),
        new NamedBackground("mint",   "#4FB59A", "#CDEFD9"),
        new NamedBackground("lilac",  "#8E7CD6", "#E0D6F5"),
        new NamedBackground("night",  "#2B3A67", "#5C6FA8")
    };

    /// <summary>False for null, empty or unknown names.</summary>
    public bool TryBackground(string name, out NamedBackground background);
}
```

```csharp
// Assets/Game/Scripts/UI/GradientImage.cs
public sealed class GradientImage : MaskableGraphic
{
    public Color Top => top;
    public Color Bottom => bottom;

    /// <summary>Sets both colors and redraws.</summary>
    public void SetColors(Color top, Color bottom); // gán hai trường rồi gọi SetVerticesDirty()
}
```

```csharp
// Assets/Game/Scripts/App/GameApp.cs
public sealed class GameApp : MonoBehaviour
{
    [Header("World")]
    [SerializeField] LevelView view;
    [SerializeField] InputController input;
    [Tooltip("Gradient behind the model (Background > Gradient). A level can change its colors; its own colors are used when the level names no background")]
    [SerializeField] GradientImage background;

    Color sceneTop, sceneBottom; // đọc từ background ở đầu Start(), trước mọi thứ khác

    /// <summary>Called first in RunLevel, before view.Build(data).</summary>
    void ApplyBackground(LevelData data);
}
```

`ApplyBackground` làm đúng thứ tự:
1. `background == null` → không làm gì (lỗi đã báo một lần trong `Start`, xem mục 8).
2. `string.IsNullOrEmpty(data.background)` → `background.SetColors(sceneTop, sceneBottom)`.
3. `cfg.TryBackground(data.background, out var b)` → `background.SetColors(b.top, b.bottom)`.
4. Còn lại → `Debug.LogError` (mục 8) rồi `background.SetColors(sceneTop, sceneBottom)`.

```csharp
// Assets/Game/Editor/LevelValidator.cs
public static class LevelValidator
{
    /// <summary>Error when the level names a background that GameConfig does not have.</summary>
    public static void CheckBackground(LevelData data, GameConfig config, List<Issue> issues);
}
// Trong Check(): ngay sau "var report = new Report { Issues = LevelRules.CheckData(data) };"
// gọi CheckBackground(data, GameConfig.Current, report.Issues); trước dòng "if (report.HasErrors) return report;"
```

```csharp
// Assets/Game/Editor/LevelExporter.cs, trong FromScene, cạnh dòng xử lý model.icon:
if (string.IsNullOrEmpty(data.background)) data.background = null;
```

```csharp
// Assets/Game/Editor/Inspectors.cs, LevelAuthoringEditor.OnInspectorGUI, vòng lặp header:
// p.name == "background" → BackgroundPopup(p); các trường khác giữ PropertyField như cũ.
static void BackgroundPopup(SerializedProperty p);
```

`BackgroundPopup`: nhãn `Background`. Mục đầu `(scene colors)` ứng với chuỗi rỗng, sau đó là tên trong `GameConfig.Current.backgrounds` theo thứ tự. Nếu giá trị hiện tại không rỗng và không có trong danh sách thì chèn nó vào sau mục đầu, để không mất dữ liệu (như `ColorNameDrawer`, `Inspectors.cs:238`). Bên phải là hai ô màu nhỏ `top`, `bottom` của bộ đang chọn; với `(scene colors)` hoặc tên lạ thì không vẽ ô màu.

## 6. Dữ liệu và chỉnh trong Unity

**Level JSON** – trường mới, tùy chọn, ở gốc file:

```json
{ "schemaVersion": 2, "id": "L003", "name": "...", "background": "sunset", ... }
```

- Thiếu, `null` hoặc `""` → giữ màu scene. Level cũ đọc được như cũ. `schemaVersion` vẫn là 2, không thêm bước `Migrate`.
- `LevelLoader.ToJson` không ghi trường khi `null` (đã có `NullValueHandling.Ignore`), nên lưu lại L001–L010 không làm đổi file.

**`GameConfig`** – trường mới `backgrounds` (`List<NamedBackground>`, mặc định 5 bộ ở mục 5, có Header và Tooltip). Asset `Resources/GameConfig` không cần sửa tay: Unity lấy giá trị mặc định trong code khi asset chưa có trường. Bộ `sky` trùng màu scene hiện tại. PM thêm, xóa, đổi màu tùy ý trong Inspector.

**`GameApp`** – trường mới `background` (`GradientImage`, mặc định trống, Tooltip ở mục 5) trên object `Game` trong `Main.unity`.

**PM phải tự làm trong scene** (Antigravity không sửa `Main.unity`):
1. Bấm Ctrl+R (ngoài Play mode) để Unity biên dịch.
2. Mở `Main.unity`, chọn object `Game`, kéo object `Background > Gradient` (nền khi chơi, **không phải** `Background` của màn Home) vào ô `Background` trong nhóm `World`. Lưu scene.
3. Muốn thử: mở Level Editor (`Unscrew/Levels/Open Level Editor Scene`), chọn một level, chọn `Background` = `sunset`, bấm `Save and play`.

Trước bước 2, test `SceneTests.MainSceneIsComplete` sẽ báo `Game > GameApp > background` trống. Đó là cảnh báo đúng, không thêm `GameApp.background` vào `MayBeEmpty`.

## 7. Quy ước riêng

Theo AGENTS.md, thêm:
- Màu gốc của scene luôn là màu PM đặt trên `Background > Gradient`. Code chỉ đọc màu đó lúc `Start` và trả lại khi cần, không bao giờ ghi đè giá trị serialized trong scene ở Edit mode.
- Trong `LevelData` (Core) chỉ lưu **tên** bộ màu, không lưu mã màu. Màu thật chỉ nằm trong `GameConfig`.
- Không gắn attribute Unity vào `LevelData`. Danh sách chọn trong Level Editor làm trong `LevelAuthoringEditor`.

## 8. Xử lý lỗi

| Tình huống | Cách xử lý |
|---|---|
| `GameApp.background` chưa nối | Trong `Start`, một lần: `Debug.LogError("GameApp on 'Game': field 'background' is empty. Drag Background > Gradient into it.", this)`. Game chạy bình thường, nền không đổi theo level. |
| Level ghi `background` không có trong `GameConfig` (lúc chơi) | `Debug.LogError($"Level '{data.id}': background '{data.background}' is not in GameConfig > Level backgrounds. Using the scene colors.")`, dùng màu scene, level vẫn chơi được. |
| Level ghi `background` không có trong `GameConfig` (Check / Save trong Level Editor, `Check All Levels`) | `CheckBackground` thêm `Issue(IssueLevel.Error, $"Background '{name}' is not in GameConfig > Level backgrounds.")`. Level có lỗi thì không lưu, như các lỗi khác. |
| `background` là `""` (từ inspector hoặc JSON) | Coi như không có: dùng màu scene, không báo lỗi. `FromScene` đổi về `null` trước khi ghi file. |
| Hai bộ màu trùng tên trong `GameConfig` | `TryBackground` lấy bộ đầu tiên, không báo lỗi (giống `Find` hiện có). |
| `background` trong JSON sai kiểu (ví dụ số) | Để `LevelLoader.Parse` ném lỗi như mọi trường sai kiểu khác, không bắt riêng. |

## 9. Test bắt buộc

Test EditMode trong `Assets/Game/Tests/EditMode/BackgroundTests.cs` (namespace `Unscrew.Tests`). Test về `GameConfig` dùng `ScriptableObject.CreateInstance<GameConfig>()` (danh sách mặc định trong code), không phụ thuộc asset của PM, và hủy bằng `Object.DestroyImmediate` trong `finally`.

| Tên test | Kiểm tra gì |
|---|---|
| `LevelLoader_BackgroundGiven_IsRead` | JSON tối thiểu (như `OldSchema_IsMigrated_NewerIsRefused`) có `"background":"sunset"` → `data.background == "sunset"` |
| `LevelLoader_NoBackground_IsNullAndNotWritten` | JSON không có trường → `data.background == null`; `LevelLoader.ToJson(data)` không chứa chuỗi `"background"` |
| `GameConfig_KnownBackground_IsFound` | `TryBackground("sunset", out b)` trả `true`, `b.name == "sunset"`, `b.top` khác `b.bottom` |
| `GameConfig_EmptyOrUnknownBackground_IsNotFound` | `TryBackground(null)`, `TryBackground("")`, `TryBackground("nope")` đều trả `false` |
| `GameConfig_DefaultSky_MatchesSceneGradient` | Bộ `sky` mặc định có `top` ≈ (0.4235, 0.5608, 0.8392), `bottom` ≈ (0.7882, 0.8667, 0.9490), sai số 1e-3 |
| `GradientImage_SetColors_ChangesTopAndBottom` | Tạo `GameObject` có `RectTransform` + `GradientImage`, gọi `SetColors(red, blue)` → `Top == red`, `Bottom == blue` |
| `LevelExporter_BackgroundSet_SurvivesSceneRoundTrip` | Đọc L001, đặt `background = "night"`, `ToScene` rồi `FromScene` → `background == "night"` |
| `LevelExporter_EmptyBackground_BecomesNull` | Đọc L001, `ToScene`, đặt `root.header.background = ""`, `FromScene` → `background == null` |
| `LevelValidator_UnknownBackground_IsError` | `CheckBackground` với `background = "nope"` và config mặc định → có đúng 1 `Issue` mức `Error` |
| `LevelValidator_KnownOrNoBackground_NoIssue` | `CheckBackground` với `"sky"`, `null`, `""` → không thêm `Issue` nào |
| `Levels_Background_ExistsInGameConfig` | Mọi level trong `index.json` có `background` không rỗng thì `GameConfig.Current.TryBackground` trả `true` (hiện không level nào có, test vẫn phải chạy qua hết danh sách) |

`GameApp.ApplyBackground` không có test tự động (cần cả scene); kiểm bằng mắt theo mục 10.

Test hiện có phải vẫn đạt, nhất là `SceneTests.LevelsSurviveOpeningAndSaving`, `LevelContentTests.JsonRoundTrip_IsStable`, `LevelContentTests.SceneRoundTrip_KeepsTheLevel`. `SceneTests.MainSceneIsComplete` đạt sau khi PM nối trường (mục 6).

## 10. Tiêu chí chấp nhận

- [ ] Chơi L001–L010 khi chưa level nào có `background`: nền giống hệt trước khi làm.
- [ ] Đặt `background = "sunset"` cho một level qua Level Editor rồi `Save and play`: nền khi chơi đổi sang cam/kem. File JSON của level có thêm đúng một dòng `"background": "sunset"`.
- [ ] Từ level có `sunset` thắng rồi sang level không có `background`, hoặc về Home rồi chọn level khác: nền trở về màu scene.
- [ ] Chơi lại (Restart, Try again) level có `background`: nền vẫn đúng bộ màu đó.
- [ ] Đổi màu `top` của bộ `sunset` trong `GameConfig`, chơi lại level đó: thấy màu mới.
- [ ] Sửa tay JSON thành `"background": "nope"`: Check trong Level Editor báo lỗi, không lưu; chơi thì Console có `LogError` ghi id level và tên `nope`, nền dùng màu scene, game không văng.
- [ ] Bỏ trống `Game > Background`: Console có `LogError` nêu tên object `Game`, game vẫn chơi được.
- [ ] Mở rồi Save lại L001–L010 trong Level Editor mà không đổi gì: file level không đổi.
- [ ] `Docs/HUONG_DAN_CHINH_SUA.md` nói cách thêm bộ màu và chọn cho level.
- [ ] Toàn bộ test EditMode đạt (sau khi PM nối trường ở mục 6).
- [ ] Không đổi scene, prefab, `GameConfig`, level ngoài những gì ghi ở mục 6.

## 11. Câu hỏi mở

Không có.

Các lựa chọn Claude đã tự quyết, PM đổi được khi duyệt:
- Nền theo level là gradient hai màu (giống nền hiện có), không phải một màu đơn.
- Level chọn bộ màu theo tên trong `GameConfig`, không ghi mã màu thẳng vào JSON. Nhờ vậy đổi một bộ màu thì mọi level dùng nó đổi theo.
- Năm bộ màu mặc định ở mục 5 chỉ là bản tạm. PM sửa trong Inspector của `GameConfig`.
