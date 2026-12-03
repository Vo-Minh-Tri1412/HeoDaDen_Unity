# ENV2 – Bề mặt phản ứng và nhãn vật chất

## Mục đích

Tuxedo có thể dùng lửa gần tuyết, làm lạnh bề mặt hoặc làm ướt cỏ trên đường đi. Tuyết tan sẫm và bóng hơn, lạnh để lại sương trắng, còn cỏ từng cháy để lại vết sạm. Các dấu hiệu này cho người chơi thấy chỗ nào đã bị tác động. Hệ Environment tiếp tục quyết định tương tác và dấu vết. ENV2 bổ sung phần hiển thị và dữ liệu để xác định vật chất, theo quyết định W8 và bàn giao §7. [Quyết định gameplay](../../HeoDaDen/CreativeDirection/GAMEPLAY_DECISIONS.md) · [Bàn giao](HANDOFF-20261203.md)

## Dữ liệu, quyền ghi và vòng đời

```mermaid
flowchart LR
    Field["SurfaceStateField"] -->|"RGBA và vùng XZ"| Shader["Shader vật liệu"]
    Species["EcosystemSpecies"] -->|"Override theo slot"| Bake["Bake ecosystem"]
    Profiles["ReactiveMaterialProfile"] --> Bake
    Bake --> Map["ReactiveMaterialMap"]
    Bake --> Matter["ReactiveMatter và collider"]
    Bake --> Table["ReactiveTerrainPrototypeMap"]
    Table --> Map
```

| Thành phần | Quyền sở hữu và cách đọc |
| --- | --- |
| `SurfaceStateField` | Chủ sở hữu dữ liệu biến đổi của ô và hai giá trị shader toàn cục. Cửa sổ bám focus, hoặc camera chính khi thiếu focus. Khi cửa sổ dịch chuyển, ô còn nằm trong vùng được giữ lại. Huỷ field đưa kích thước vùng về 0. |
| `ReactiveMaterialProfile` | Asset định nghĩa vật chất dùng chung. Unity giữ tham chiếu asset theo GUID. Mười asset mới có ghi chú `TODO(author): placeholder, not calibrated`. Các cờ phản ứng tắt và chưa có thermal definition, nên `ReactiveMatterActivator` sẽ bỏ qua chúng cho đến khi được hiệu chỉnh. |
| `ReactiveMaterialMap.ProfileFor(Renderer, int)` | Đọc profile theo renderer và slot. Mỗi prefab có một `PrimaryProfile` cho `ReactiveMatter`. Gỗ được ưu tiên trên cây có cả thân lẫn lá. |
| `ReactiveTerrainPrototypeMap.TreeProfile(int, GameObject)` và `DetailProfile(int, GameObject)` | Đọc profile bằng index và prefab tương ứng trong `TerrainData`. Bảng được tạo cùng lượt bake. Sai index, sai prefab hoặc thay `TerrainData` trả về null. |

Scene review dùng GameObject có nhãn và collider thân/đá khi có footprint. Bake theo ô giữ cây dưới dạng Terrain tree và cỏ dưới dạng instanced detail. Collider Terrain cây phục vụ vật lý theo khả năng Unity. Việc đổi một Terrain tree thành GameObject trong lúc tương tác thuộc đợt sau. Các nhãn đi theo scene/prefab lúc load và unload. Báo cáo này không thêm schema lưu game hay chủ sở hữu dữ liệu lúc chạy.

## Luật hiển thị

- Tính UV bằng `(positionXZ - rect.xy) * rect.zw`. Dùng khoảng nửa mở `[0, 1)` và bỏ qua texture khi vùng chưa được đặt. Dùng tọa độ tuyệt đối để cây, detail và Terrain nhìn cùng chỗ trên mặt đất.
- Kênh R là tan, G là sương giá, B là cháy sạm, A là ướt. Độ che tuyết là `saturate(tuyết biome + G) * (1 - R)`. Sau khi trộn tuyết, kênh B làm sẫm màu. R và A làm sẫm thêm và tăng độ mịn bề mặt. R, G và A giảm độ gồ của normal có sẵn. Các hệ số trong include là mặc định mỹ thuật của lượt này.
- Foliage, SnowLit và Ice giữ `_SnowAmount` làm nền theo biome. Terrain giữ tuyết nền do TerrainLayer cung cấp, cộng màu sương giá từ G trong đường hiển thị. Kênh R trên Terrain cho màu sẫm và bóng như khi tan. Hiện chưa tách riêng lớp tuyết sẵn trong splat map để lộ lại lớp đất bên dưới.
- Shader Graph `MochiSurfaceState` dùng vị trí Absolute World ở fragment stage. Đưa albedo, normal tangent-space và smoothness vào để lấy ba giá trị đã trộn. [Include](../../../Assets/MochiGrove/Environment/Shaders/MochiSurfaceState.hlsl) · [Subgraph](../../../Assets/MochiGrove/Environment/Shaders/MochiSurfaceState.shadersubgraph)

Một texture thế giới cho phép nét phép chạy liên tục qua Terrain và nhiều đối tượng, đồng thời không cập nhật property block cho từng instance. Giá trị gửi riêng cho mỗi renderer có thể theo dõi chính xác một thân cây, nhưng không phù hợp với mật độ detail và sẽ cần một đường trạng thái riêng. Cách lấy mẫu ở vertex có thể giảm chi phí ở chỗ chồng nhiều lá, đổi lại bề mặt ít vertex có thể làm mất nét của ô 1 m. Lượt này dùng một lần lấy mẫu ở fragment để giữ đúng vị trí dấu vết.

## Authoring và triển khai

- Trong `EcosystemSpecies`, thêm override với material nguồn và index slot. Material trống áp dụng cho mọi material, index `-1` áp dụng cho mọi slot khớp. Ưu tiên material cụ thể trước, rồi đến slot cụ thể. Nếu độ cụ thể bằng nhau, dùng dòng đầu tiên. Các LOD dùng chung quy tắc này.
- Mặc định suy từ shader đã chuyển và ngữ cảnh bake. Ice thành Ice, Foliage và detail thành LiveFoliage trừ tên vật liệu có dấu hiệu cỏ khô. Opaque ở tán hoặc slot có dấu hiệu thân/gỗ thành Wood, các opaque còn lại mặc định Rock. Dùng override cho trường hợp cần phân biệt chính xác.
- Ví dụ chỉ chỉnh dữ liệu gồm gán DryGrass cho slot cỏ khô dùng chung Foliage, gán Snow cho mặt tuyết của mô đất có nền Rock, hoặc gán Cloth cho slot vải trên một prefab nhiều vật liệu. Trong cả ba trường hợp, gán profile vào slot mà không sửa shader hoặc luật scatter.
- Bake sinh variant trong cây thư mục `ENV2`, giữ đường dẫn bản AF cho các scene hiện có. Shader glTF thay cho PBR metallic–roughness opaque thuộc đường ecosystem, giữ đặc tính đọc texture/UV của glTFast. Các shader Foliage, SnowLit và Ice tiếp tục giữ pass bóng và depth cũ. Terrain dùng bản fork cho pass đầu, pass thêm lớp và basemap ở xa, giữ logic render của URP và phép tạo basemap gốc. [Bake](../../../Assets/MochiGrove/World/Editor/Ecosystem/EcosystemVariantLibrary.cs) · [Asset profile](../../../Assets/MochiGrove/Environment/Authoring/Reactive)

## Đo offline và kiểm tra Unity

| Chỉ số | Kết quả |
| --- | --- |
| Cửa sổ XZ của field | 128 × 128 m, 128 × 128 texel, 1 m/texel, dịch theo bước 8 m |
| Kích thước một payload texture | 65.536 byte (64 KiB) RGBA32 tuyến tính, lọc bilinear, không mip |
| Detail Đồng Bằng trong lần bake ENV1 | 2.972.530 cỏ đồng, 623.181 cỏ cao, 366.779 cỏ khô, 46.850 thảo mộc. Tổng 4.009.340 instance detail đã bake |
| Biên dịch và đọc mã máy DXBC của include | `D3DCompile` `ps_4_0`, tối ưu mức 3, với macro DX11 tương đương. Một lệnh `sample_l` trong nhánh của shader lúc chạy, 0 ở preview |
| Chi phí GPU trên Đồng Bằng | Chưa đo được ms/frame. Số instance bake không phải số fragment qua alpha clip và nằm trong vùng lấy mẫu |

Để chụp đối chứng, bake lại Plains và Snow với Unity 6000.6.9f1. Giữ nguyên pose, độ phân giải, chất lượng và thời gian của các ảnh so sánh. Chụp lúc field rỗng và khi vùng có dấu tan, sương, cháy và ướt. Dùng camera ngang tầm mắt ở Đồng Bằng để kiểm trường hợp cỏ chồng lớp. Đi qua mép 128 m và qua bước dịch 8 m để kiểm vị trí các dấu.

Để đo riêng đường detail, dùng cùng camera Plains và cùng mật độ, GPU/API, độ phân giải, renderer. Trong một lượt chẩn đoán với field cố định, so sánh `rect` bằng 0 với `rect` phủ cỏ gần camera. Dùng texture toàn 0 để ảnh hai lượt giống nhau và không tính chi phí glint ướt. Sau warm-up, đo median và p95 GPU ms của hai lượt, đối chiếu trong GPU Profiler hoặc capture GPU các draw instanced detail. Thử thêm texture có vùng ướt để đo đường phản ứng đầy đủ. Kiểm tra Frame Debugger cho instancing, shader import, tile có hơn bốn lớp, basemap, prefab collider và các bài EditMode `SurfaceStateFieldTests`, `ReactiveMaterialMapTests`, trước khi bake diện rộng.

## Nguồn mã shader fork

- `MochiTerrainLit*.shader` và `MochiTerrainLitPasses.hlsl` dựa trên URP 17.6.0 Terrain/Lit, copyright © 2020 Unity Technologies ApS. [Unity Companion License](https://unity.com/legal/licenses/unity-companion-license)
- `ReactiveGltfOpaque.shadergraph` dựa trên `glTF-pbrMetallicRoughness.shadergraph` của Unity glTFast 6.21.0, copyright © 2023 Unity Technologies và các tác giả glTFast. Thay đổi chính là dùng URP và áp Subgraph ENV2 trước ba đầu ra bề mặt. [Apache License 2.0](https://www.apache.org/licenses/LICENSE-2.0)
