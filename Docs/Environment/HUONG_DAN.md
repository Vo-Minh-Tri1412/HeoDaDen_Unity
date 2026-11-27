# Tương tác môi trường — hướng dẫn kiểm chứng

Mốc này dùng dữ liệu nhiệt **hiệu chỉnh thử nghiệm**, không xác nhận địa chất, nhiệt độ vùng hoặc luật thương tổn cho thế giới truyện. Nguồn nóng/lạnh tác động cùng một mô hình vật chất; hình ảnh không quyết định kết quả.

## Mở và chơi

1. Mở bằng Unity6000.6.9f1. Chọn **MochiGrove → Environment → Open calibration scene**.
2. Nhấn Play, chờ Terrain/collider và phiên tập sẵn sàng. Điều khiển giống sân tập: WASD, Shift, Space; RMB ngắm, giữ Q rồi di chuột để vẽ, thả Q thi triển, LMB cận chiến.
3. Ra sân phía trước nhà. Hộp nước thử nằm bên trái dummy; phía phải có gỗ/kim loại/đá. Một cặp nóng/lạnh tiếp xúc và tường chắn nằm xa hơn trong cùng sân.
4. Dùng phép đi qua vật mẫu: màu biểu thị nhiệt độ, panel bên phải quan sát nước và phần chuyển pha. Vật không có phản ứng đặc biệt vẫn có nhiệt độ.
5. Esc mở menu. Hai nút nguồn nóng/lạnh bật thiết bị không phải phép. Chúng dùng cùng sink nhiệt với đạn. Tắt nguồn không hoàn tác nhiệt đã truyền.

**Reset bài tập** hủy đạn/nguồn thuộc actor, đặt lại actor/dummy và thống kê; giữ nhiệt của đất/không khí. **Khôi phục nhiệt thế giới** là lệnh riêng, chỉ host sở hữu state được gọi. Nó không phải nút reset health, respawn gameplay object hay save/load.

Nguồn lạnh đi cùng đạn, không tạo nguồn lạnh kéo dài ở đường đã qua. Trạng thái vật chất đã thay đổi vẫn tồn tại. Tường chặn tác động trực tiếp; truyền nhiệt qua tiếp xúc là quá trình riêng. Vùng unload giữ state trong RAM, dừng mô phỏng và không tính bù khi quay lại.

## Chỉnh bằng Unity hoặc Odin

Mở **MochiGrove → Environment → Authoring (Odin)**. Assets nằm tại `Assets/MochiGrove/Environment/Authoring`:

- `Materials`: ID/revision, heat capacity J/(m³.K), conductivity W/(m.K), optional transition temperature và latent energy J/m³. Water test dùng chuyển pha; không có kiểm tra tên phép/chất trong solver.
- `Sources`: signed power density W/m³, bán kính, falloff và thời hạn. Bán kính nhiệt độc lập collision radius của projectile.
- `TerrainPhysicalMapping`: ánh xạ SurfaceId sang vật chất. Bản kiểm chứng cố ý ánh xạ mọi biome sang TestGround; không suy ra vật chất từ texture. Có thể đổi từng dòng độc lập.
- `Local Overrides` trên mapping: vùng chữ nhật theo tọa độ world X/Z và material riêng, không đổi paint/texture. Mẫu có tâm nằm trong vùng sẽ dùng vật chất override. Ranh giới lấy nửa mở; vùng chồng nhau bị từ chối. Độ phân giải vẫn theo lưới mô phỏng, không phải từng pixel texture.
- `Simulation`: cadence theo tick host, spatial spacing, capacity, refinement và các giới hạn. Capacity lớn hơn không tự có nghĩa đáp ứng ngân sách CPU/RAM.
- `EnvironmentTraining`: prefab player/dummy/area riêng. Các prefab sân tập cũ không bị ghi đè.

Cấu hình được chụp vào instance. Sửa material/source đang dùng không được coi là sửa timeline hay cached state hiện tại: khởi động lại world/binding hoặc dùng migration được chấp thuận. Reset World chỉ phục hồi năng lượng baseline, không đọc lại material, paint hay topology. Signature vật chất gồm ID, revision, hệ số và weights để chặn phục hồi không tương thích. Không giảm revision để ép cache đi tiếp.

Profile phục vụ stress có capacity32.768 active nodes để chứa contact halo quanh tải danh định≥16.384 mẫu; tải thực đo được ghi trong report. Mặc định lõi độc lập vẫn16.384. Các số đo target2ms/0GC/64MiB/128MiB chỉ đạt khi receipt tương ứng xác nhận.

## Thêm vật hoặc thay model

1. Gắn `EnvironmentBody` cho logical body, chọn material definition và collider proxy tường minh. Hỗ trợ box/sphere/capsule/CharacterController; mesh phức tạp cần author box proxy, không tự đoán theo Renderer.
2. Cấp GUID local trong Editor. Mỗi body trong cùng hierarchy phải có ID riêng. Vật spawn nhận thêm scope ID từ host; không dùng prefab GUID hoặc tên object để định danh các instance.
3. Vật đặt cố định có thể bật persistent scene identity. Vật spawn tạm không giữ tombstone sau destruction. Host sở hữu GameObject; Environment sở hữu state, không tự chuyển object giữa scene.
4. Bind qua host/composition root. Vật có nhiều collider vẫn chỉ nhận ảnh hưởng một lần trên logical body. Thay model/presentation không thay solver.
5. Nếu là đối tượng chỉ để chẩn đoán/hình ảnh, dùng `EnvironmentExclusion` kèm lý do; không dùng vì thiếu VFX để loại vật chất thật.

Presenter dùng MaterialPropertyBlock, không sửa shared render Material. Thang màu là biểu diễn. Policy damage thử nghiệm mặc định tắt; nếu bật, nó gửi HitRequest qua HealthReceiver/HitResolver hiện có, không trực tiếp sửa máu. Không lấy thông số policy này làm luật bỏng/tê cóng cho game.

## Dựng và kiểm tra lại

Lệnh **Create calibration scene** chỉ dùng lần đầu. Nó giữ GUID các asset đã tạo và từ chối ghi đè scene đã author. Chỉnh scene hiện có để thay nội dung; không sửa64 TerrainData hay chạy lại pipeline đảo để đổi vật mẫu.

Chạy validator trong cửa sổ Odin trước Play. Source profile của projectile được mapping theo ability ID bằng dữ liệu trên host, không dùng switch tên phép. Nếu thiếu mapping/capacity, reservation phải thất bại trước commit mana/cooldown. Không sửa controller để thêm một nguồn nhiệt tương đương.

Build Windows dùng profile EnvironmentValidation_Windows. Công cụ tự động yêu cầu thư mục đầu ra ngoài project; nó tái sử dụng build/Addressables policy của World. Bộ verification chỉ kích hoạt bằng argument phát triển `-environmentVerify`, không chạy trong lượt chơi thông thường.

## Các giới hạn cần nhớ

- Đây là mô hình nhiệt gameplay: body nhỏ được coi đồng nhất; vật cần gradient phải chia node. Chưa có dòng khí, nước chảy, cháy, điện, AI, disk save hoặc điều khiển vật chất từ mana.
- Terrain là lớp bề mặt hiệu dụng trên heightfield, không phải voxel địa chất. Không khí chỉ được biểu diễn trong vùng active; thể tích rỗng được lấy mẫu, không phải CFD. Chưa có bản đồ vật chất vật lý chuẩn cho đại dương/sông toàn đảo.
- Thay đổi heightmap, alphamap hoặc holes khi Terrain đang bound sẽ dừng Environment và giữ state để kiểm tra. Sửa Terrain trong Edit Mode rồi tạo lại world. Live shape resize cũng bị từ chối; di chuyển/rotate body được hỗ trợ. Xem TECHNICAL_DEBT.md cho giới hạn và gate chưa đạt.
- Independent review, manual GUI và số đo Player là các bằng chứng riêng; compile/test thành công không thay thế chúng.
