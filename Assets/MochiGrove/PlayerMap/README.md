# Bản đồ đảo v004

World & Level Design bàn giao cho Architect và UI/UX qua `Authoring/IslandV004Map.asset` (kiểu `PlayerMapDefinition`, assembly và namespace `MochiGrove.PlayerMap.Runtime`).

- `Texture` là ảnh nền 2048 × 2048 cho minimap và world map. `RiverOverlay` là ảnh RGBA cùng kích thước và cùng UV, đóng/mở bằng bộ lọc `MapFilter.RiversAndWater`. Overlay thể hiện mạng thoát nước từ bản đồ nguồn v004. Biển thuộc ảnh nền.
- `WorldBounds` là Rect XZ phủ toàn lưới Unity, gồm vành biển mở rộng. `WorldToUv` và `UvToWorld` để tọa độ ngoài biên nguyên vẹn. `ContainsWorld` dùng biên đóng phục vụ thao tác trên map. `UvToWorld` nhận Y từ caller, mặc định là 0. Dùng UV từ rect ảnh đã áp dụng pan/zoom và bỏ phần letterbox.
- `+Z` là bắc, `+X` là đông. `CompassYawDegrees` tăng theo chiều kim đồng hồ từ bắc. Đặt góc Z bằng âm yaw cho mũi tên người chơi trên ảnh bắc cố định. `DistanceMeters` đo khoảng cách phẳng theo XZ.
- `Regions` lấy bốn phạm vi khảo sát từ layout. `RegionAt` trả vùng chứa điểm trên đất, ưu tiên tâm gần nhất theo kích thước vùng khi chồng lấn, và trả null ngoài vùng khảo sát hoặc trên biển. `BiomeAt` dùng lưới biome v004, mỗi mẫu phủ khoảng 31,75 m.
- `PointsOfInterest` là danh sách địa danh công khai có ID ổn định, nhãn, loại và XZ. Hai điểm ban đầu là địa hình có tâm trong layout v004. Danh sách chỉ chứa dữ liệu tĩnh do người làm map author, độc lập với scene, NPC, spawn, trinh sát và quest.
- Composition root do Architect sở hữu. Adapter ánh xạ `WorldXZ` từ `WorldBounds`, tên vùng từ `RegionAt(world)?.Label`, điểm từ `PointsOfInterest` và category từ `Kind`. `RiverOverlay` và `Regions` cần được chuyển tiếp nếu UI bật các lớp tương ứng.
- Host dùng một `PlayerMapState` theo phiên làm nguồn waypoint duy nhất. Lệnh set kiểm tra UV hữu hạn trong [0, 1], đổi sang XZ và gọi `TrySetWaypoint`. Snapshot đọc `WaypointXZ`, lưu chuyển sang UV và nạp qua cùng lệnh. Vị trí người chơi lấy từ actor trong snapshot. Theo hợp đồng Foundation hiện tại, UI giữ bộ lọc theo binding với phiên và chia sẻ chúng giữa hai view. `PlayerMapState` cũng có API bộ lọc cho caller dùng trực tiếp.

## Nguồn và tái tạo

`Tools~/bake_v004_map.py` đọc `SourceArt/WorldIsland/v004/terrain.json`, heightmap, bảy mask bề mặt, mask sông và `IslandDefinition.asset`. Script xác nhận SHA-256 của raster theo manifest, dùng cùng hướng mẫu và phạm vi lưới với pipeline import của đảo, rồi ghi riêng vào `PlayerMap/Authoring`.

Chạy từ gốc repo với NumPy, Pillow và PyYAML.

```powershell
python Assets/MochiGrove/PlayerMap/Tools~/bake_v004_map.py
```

Bake phản ánh snapshot nguồn v004. Nếu các ô Unity được sculpt hoặc paint sau khi import, cần thêm dữ liệu xuất từ các ô đã author để cập nhật ảnh map theo phiên bản đó. Lần bake tiếp theo tạo lại các vùng và địa danh mẫu của `IslandV004Map.asset`.

EditMode fixture `MochiGrove.PlayerMap.Tests.EditMode.PlayerMapAssetTests` kiểm tra import asset, UV, hướng, truy vấn dữ liệu, bộ lọc và waypoint.
