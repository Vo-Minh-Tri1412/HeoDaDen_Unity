# HeoDaDen — BÁO CÁO TỔNG HỢP KIỂM KÊ TÀI NGUYÊN MÔI TRƯỜNG (457 SLOT)

- **Ngày kiểm kê:** `2026-12-01`
- **Môi trường dự án đã xác minh:** Unity `6000.6.9f1 (8c45277fb9c5)`, URP `17.6.0`, Addressables `2.11.2`, `com.unity.cloud.gltfast` `6.21.0`, `com.unity.terrain-tools` `5.3.3`.
- **Cấu hình phần cứng tham chiếu:** RTX 3050 Laptop (4 GB VRAM), Intel i5-12450H, 15.7 GB RAM.
- **Định hướng mỹ thuật áp dụng (`01/12/2026`):** Realistic PBR (chân thực, sạch bóng baked) kết hợp bầu trời `Pure Skies` & ánh sáng rực rỡ kiểu Genshin Impact (không u tối, không low-poly Kenney/stylized). Đối chiếu [CreativeDirection README](../../HeoDaDen/CreativeDirection/README.md) và [VISUAL_TARGETS](../../HeoDaDen/CreativeDirection/VISUAL_TARGETS.md).
- **Phạm vi bàn giao:** Chỉ kiểm kê, đánh giá, đối chiếu hiện trạng và lập danh sách nguồn hợp lệ (`0 đồng`). **Tại thời điểm kiểm kê: chưa tải thêm file mới, chưa import vào `Assets/`, chưa sửa code/scene/prefab/`v004`.** Trạng thái tải sau đó xem mục 7. Không gọi `VERIFIED_SOURCE` là `production-ready` trước khi qua khâu import, gameplay wiring và profiling.

> **Phân biệt `EXISTING` trong báo cáo:** Trạng thái `EXISTING` gồm 2 nhóm: *(a)* tài nguyên đã import trong `Assets/` (như `Patch/TheBlueLandscape`, `PatchEffects`, `MochiGrove` shaders) và *(b)* `107` gói CC0 từ Poly Haven/AmbientCG (`4,261,696,805` bytes) đã stage sẵn bên ngoài Unity tại [RealisticEnvironment MANIFEST](../../../SourceArt/Vendor/RealisticEnvironment/MANIFEST.md) để chờ lệnh tích hợp.

## 1. Bảng đối soát tổng 457 slot theo Nhóm & Trạng thái

| Prefix | Nhóm tài nguyên | Tổng | P1 | P2 | `EXISTING` | `VERIFIED_SOURCE` | `CANDIDATE` | `COVERED_BY` | `AUTHOR` | `DEFER` | `MISSING` | `REJECTED` | Bảng chi tiết |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|
| `MOD` | 3D model cơ sở | **200** | 118 | 82 | 114 | 0 | 2 | 30 | 37 | 15 | 2 | 0 | [INVENTORY_MOD_001_200.md](INVENTORY_MOD_001_200.md) |
| `MAT` | Bộ PBR material | **60** | 45 | 15 | 60 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | [INVENTORY_MAT_DEC_ATL_TRM_SKY.md](INVENTORY_MAT_DEC_ATL_TRM_SKY.md) |
| `DEC` | Decal / mask | **40** | 29 | 11 | 8 | 0 | 0 | 5 | 27 | 0 | 0 | 0 | [INVENTORY_MAT_DEC_ATL_TRM_SKY.md](INVENTORY_MAT_DEC_ATL_TRM_SKY.md) |
| `ATL` | Foliage atlas | **10** | 8 | 2 | 10 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | [INVENTORY_MAT_DEC_ATL_TRM_SKY.md](INVENTORY_MAT_DEC_ATL_TRM_SKY.md) |
| `TRM` | Trim sheet | **5** | 4 | 1 | 0 | 0 | 0 | 0 | 5 | 0 | 0 | 0 | [INVENTORY_MAT_DEC_ATL_TRM_SKY.md](INVENTORY_MAT_DEC_ATL_TRM_SKY.md) |
| `SKY` | Skybox / HDRI / sky look | **8** | 5 | 3 | 8 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | [INVENTORY_MAT_DEC_ATL_TRM_SKY.md](INVENTORY_MAT_DEC_ATL_TRM_SKY.md) |
| `VTX` | VFX texture / flipbook / utility map | **20** | 15 | 5 | 6 | 0 | 0 | 4 | 10 | 0 | 0 | 0 | [INVENTORY_VFX_AUDIO_TER_LUT_SHD.md](INVENTORY_VFX_AUDIO_TER_LUT_SHD.md) |
| `FX` | Environmental VFX | **20** | 14 | 6 | 1 | 0 | 0 | 6 | 12 | 1 | 0 | 0 | [INVENTORY_VFX_AUDIO_TER_LUT_SHD.md](INVENTORY_VFX_AUDIO_TER_LUT_SHD.md) |
| `SFX` | Họ âm thanh SFX | **50** | 37 | 13 | 20 | 0 | 25 | 3 | 0 | 1 | 1 | 0 | [INVENTORY_VFX_AUDIO_TER_LUT_SHD.md](INVENTORY_VFX_AUDIO_TER_LUT_SHD.md) |
| `AMB` | Ambient soundscape | **10** | 7 | 3 | 0 | 0 | 10 | 0 | 0 | 0 | 0 | 0 | [INVENTORY_VFX_AUDIO_TER_LUT_SHD.md](INVENTORY_VFX_AUDIO_TER_LUT_SHD.md) |
| `LUT` | LUT / look preset | **4** | 3 | 1 | 0 | 0 | 0 | 0 | 4 | 0 | 0 | 0 | [INVENTORY_VFX_AUDIO_TER_LUT_SHD.md](INVENTORY_VFX_AUDIO_TER_LUT_SHD.md) |
| `TER` | Terrain brush / stamp / heightmap | **20** | 12 | 8 | 7 | 3 | 0 | 3 | 7 | 0 | 0 | 0 | [INVENTORY_VFX_AUDIO_TER_LUT_SHD.md](INVENTORY_VFX_AUDIO_TER_LUT_SHD.md) |
| `SHD` | Vai trò shader | **10** | 10 | 0 | 10 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | [INVENTORY_VFX_AUDIO_TER_LUT_SHD.md](INVENTORY_VFX_AUDIO_TER_LUT_SHD.md) |
| **TỔNG** | **Toàn danh mục** | **457** | **307** | **150** | **244** | **3** | **37** | **51** | **102** | **17** | **3** | **0** | [PACK_CATALOG.md](PACK_CATALOG.md) |

## 2. Lựa chọn Family Chủ lực (Đảm bảo đồng bộ Art)

1. **Family Thực vật & Nền rừng chủ lực:** **Poly Haven Nature** (`PACK-PH-NATURE`, CC0-1.0 — `fir_tree_01`, `pine_tree_01`, `tree_small_02`, `island_tree_01/02`, `shrub_01..04`, `fern_02`, `grass_medium_01/02`, `grass_bermuda_01`, cụm rễ/cành khô) kết hợp đồng bộ với **bộ cây PBR của `evolveduk`** (`PACK-SF-EVOLVEDUK`, CC-BY-4.0 — `Spruce`, `Oak`, `Birch`, `Elm`, `Willow`, `Old tree`, `Juniper`, `Daisy`, đồng nhất phong cách game-ready `560–9,082` faces, không dùng asset low-poly). Các loài thiếu (`MOD-009, 013, 015`) được `AUTHOR` qua Tree It / PlantFactory Free Perpetual bằng đúng vỏ cây CC0 `MAT-031..034` và atlas `ATL-001..004`.
2. **Family Đá & Địa chất chủ lực:** **Poly Haven Rocks & Cliffs** (`PACK-PH-ROCKS`, CC0-1.0 — bộ `verdant_trail` + `namaqualand` + `smugglers_cove` với 17 bộ đã stage 2K) ghép shader triplanar `SHD-004` chia sẻ `MAT-021..029` cho rêu, ướt và tuyết.
3. **Chiến lược Nông thôn & Băng tuyết:**
   - **Băng tuyết:** Giữ lại toàn bộ cây/đá thường tái sử dụng tuyết phủ qua `SHD-007`, chỉ bổ sung đúng bộ băng `chrismartin1337` (`MOD-116..118`) + `ElinHohler/Icicle 01` (`MOD-119`, cùng CC-BY-4.0) và 3 khối tuyết/vách băng `AUTHOR` (`MOD-114, 115, 120`) bằng PBR `Snow014/015` + `Ice003`. Các mục hang băng/glacier P2 (`MOD-125..128`) giữ nguyên trạng thái `DEFER`.
   - **Kiến trúc nông thôn (`MOD-145..172`):** Không ghép chắp vá nhiều tác giả Sketchfab lệch tỷ lệ; lấy `greg-l/Thatched rural houses` (`MOD-145`, CC-BY-4.0) làm mẫu tham chiếu hoàn chỉnh + `AUTHOR` một bộ modular grid 2m/3m đồng bộ dùng chung `TRM-001..005` và CC0 `MAT-049..056`. Đạo cụ rời dùng `PACK-PH-RURAL` CC0 (`modular_wooden_pier`, thùng, xô, sọt, thang, ghế, bàn, gốm) và `glowbox3d` / `rakutin` / `ljungman` / `FrodoUndead` / `NoodePoodle` CC-BY-4.0.

## 3. Shortlist Nền tảng 38 Model + PBR/Atlas/Sky Tương ứng (Đợt Review Đầu tiên)

Gói tối thiểu để dựng & test một tuyến cảnh quan production hoàn chỉnh (rừng -> đồng cỏ -> đường mòn/đá -> bờ sông -> rìa tuyết) trên RTX 3050 4 GB VRAM:

- **Cây & Rễ/Cành (12):** `MOD-001` (`pine_tree_01`), `MOD-003` (`Spruce`), `MOD-004` (`fir_tree_01`), `MOD-005` (`fir_sapling_medium`), `MOD-006` (`Oak tree`), `MOD-007` (`tree_small_02`), `MOD-008` (`Birch tree`), `MOD-016` (`Willow`), `MOD-019` (`dead_tree_trunk`), `MOD-021` (`tree_stump_01`), `MOD-024` (`root_cluster_01`), `MOD-029` (`dry_branches_medium_01`).
- **Bụi, Dương xỉ, Cỏ & Hoa (9):** `MOD-037..039` (`shrub_01..03`), `MOD-043` (`fern_02`), `MOD-047` (`periwinkle_plant`), `MOD-057..059` (`grass_bermuda_01`, `grass_medium_01/02`), `MOD-068` (`flower_gazania`).
- **Đá & Vách (10):** `MOD-077` (`namaqualand_stones_01`), `MOD-078` (`sand_rocks_small_01`), `MOD-080` (`stone_01`), `MOD-082` (`boulder_01`), `MOD-083` (`rock_07`), `MOD-084` (`rock_09`), `MOD-090` (`rock_moss_set_01`), `MOD-095` (`rock_face_01`), `MOD-096` (`rock_face_02`), `MOD-099` (`coastal_cliff_01`).
- **Băng tuyết & Đạo cụ cầu đường (7):** `MOD-113` (`SnowDrift`), `MOD-116` (`Ice Cluster`), `MOD-119` (`Icicle 01`), `MOD-162` (`modular_wooden_pier`), `MOD-176` (`wooden_barrels_01`), `MOD-178` (`wooden_crate_01`), `MOD-184` (`stone_fire_pit`). *(Tổng `38` model nền tảng, phần lớn đã stage 2K trong `SourceArt/Vendor/RealisticEnvironment/`).*
- **MAT / ATL / SKY đi kèm:** `MAT-001..006, 009, 010, 013, 014, 017, 021, 023, 034, 038, 040, 041, 044, 046` + `ATL-001, 003, 007` + `SKY-001..005` (`kloofendal_48d_partly_cloudy_puresky`, `qwantani_noon_puresky`, `rosendal_park_sunset_puresky`, `rogland_clear_night`).

## 4. Kiểm kê Tài nguyên Hiện có (Giữ / Nâng cấp / Rà soát / Thay thế)

| Đường dẫn hiện có | Nguồn & License | Đánh giá hợp chuẩn 01/12/2026 | Hành động đề xuất khi tích hợp |
|---|---|---|---|
| `SourceArt/Vendor/RealisticEnvironment/` (`107` gói, 4.26 GB) | Poly Haven & AmbientCG (`CC0-1.0`) | Đạt chuẩn Realistic PBR + ánh sáng `puresky` rực rỡ, đã có SHA-256 & `PROVENANCE.json` | **GIỮ & IMPORT CÓ CHỌN LỌC** (nén 1K cho prop lặp để bảo vệ 4 GB VRAM) |
| `Assets/ThirdParty/Patch/TheBlueLandscape/` | Poly Haven (`CC0-1.0`, bản GLB 1K do Patch đóng gói) | Cùng family với nguồn đã chọn nhưng độ phân giải/LOD cũ | **NÂNG CẤP** từ bản 2K glTF trong `RealisticEnvironment/` & thêm `LODGroup` chuẩn |
| `Assets/ThirdParty/Patch/EnvironmentMaterials/` & `LeafyGrass/` | Poly Haven (`CC0-1.0`, 1K JPG) | Hợp chuẩn PBR; độ phân giải 1K dùng tạm ổn nhưng thiếu bộ đồng nhất | **GIỮ TẠM / NÂNG CẤP** dùng chung `MAT-*` 2K đã kiểm |
| `Assets/ThirdParty/Patch/PatchEffects/` & `Assets/MochiGrove/` shaders | MIT / CC0 / Nội bộ (`PatchFire3D`, `PatchGrassBlades`, `PatchWaterFluid`, `PatchIceCrystal`, `PatchGroundDecal`, `MeadowValley`, `Snowfield`, `Water`, v.v.) | Rất giá trị cho boundary & state tương tác | **GIỮ & CẬP NHẬT** chỉnh độ sáng, sky-tint, triplanar PBR thay cho look stylized cũ |
| `Assets/ThirdParty/Patch/BiomeKit/` (`12` GLB) | Polyfork (`CC-BY-4.0`) | Một số prop mang phong cách hand-painted (`hand-painted-arrow-sign`, `mushroom`) | **RÀ SOÁT (REVIEW)**: giữ `berry-bush`/`boulder` nếu hợp PBR, thay item hand-painted bằng Poly Haven CC0 |
| `Assets/MochiGrove/PlayerAudio/Clips/` & `Training/Art/Audio/` | Nội bộ + âm thanh nền cũ | Sạch license, ít số lượng (`12` file); bỏ toàn bộ nguồn Kenney mới | **GIỮ TẠM & BỔ SUNG** bằng `OpenGameArt_CC0` + nhạc từ `patch.gg` |
| `SourceArt/WorldIsland/v004/` | Infinigen Distribution (`BSD-3-Clause`) / World data | Dữ liệu địa hình & biome masks production đang khóa bảo vệ | **GIỮ NGUYÊN** (cấm tự ghi đè; dùng làm nguồn mask thật) |
| `Assets/ThirdParty/Quaternius/StylizedNatureMegaKitStandard/` | Quaternius (`CC0-1.0`) | Low-poly stylized, sai định hướng Realistic PBR mới | **THAY THẾ** dần bằng `PACK-PH-NATURE` + `PACK-SF-EVOLVEDUK` khi được giao Authoring |
| `Assets/ThirdParty/BloxBits/ForestFree/` | BloxBits (Free commercial, cấm bán lại raw) | Stylized (`Log_A`, `Stump_A`), sai hướng PBR | **THAY THẾ** bằng `tree_stump_01/02` & `dead_tree_trunk` CC0 |
| `Assets/ThirdParty/InnerverseInteractive/UltimateNatureStarter/` | Standard Unity Asset Store EULA | Gói stylized starter cũ | **RÀ SOÁT / THAY THẾ** bằng cây & bụi PBR để đồng bộ silhouette |

## 5. Công việc Tích hợp còn cần làm (Khi được giao đợt Authoring/Import)

1. **Không đánh đồng `VERIFIED_SOURCE` là `production-ready`:** Toàn bộ model Sketchfab cần tải test, kiểm UV, hướng trục (Blender Z-up -> Unity Y-up), đơn vị mét, số material slot và decimate/tạo `LODGroup` + impostor silhouette thật.
2. **Chuẩn hóa texture cho URP `17.6.0` & ngân sách VRAM 4 GB:** Chuyển Roughness -> Smoothness (`1 - Roughness`) đóng kênh `MaskMap (R=Metallic, G=AO, B=Detail, A=Smoothness)`, đặt linear (`sRGB=Off`) cho Normal/Mask, và giới hạn `Max Size = 1024` cho prop/cỏ lặp (`2048` chỉ giữ cho HDRI/landmark).
3. **Gắn Collider & State Gameplay (`SurfaceStateField` / `ThermalWorld`):** Thiết lập Capsule/Box/Convex Collider tối giản; gán profile cháy/ướt/đóng băng tách rời renderer.
4. **Kiểm chứng trên một tuyến production map:** So sánh trước/sau tại cùng tọa độ, cùng FOV/camera/preset ánh sáng `PureSky`, ghi rõ frame time (ms) & mức VRAM trên RTX 3050 trước khi tuyên bố đạt chuẩn hình ảnh hoặc hiệu năng.

## 6. Sổ theo dõi License, Attribution & Nguồn bị Từ chối (`REJECTED`)

### Nghĩa vụ giấy phép & Attribution
- **Nhóm CC0-1.0 (Poly Haven, AmbientCG, OpenGameArt CC0):** Tự do thương mại, sửa đổi và đóng gói vào build game; không bắt buộc attribution (dự án vẫn lưu đầy đủ trong `PROVENANCE.json`).
- **Nhóm CC-BY-4.0 (`PACK-SF-EVOLVEDUK`, `PACK-SF-ICE-CM`, `PACK-SF-RURAL-SUP`, `Patch/BiomeKit`):** Được phép dùng thương mại và sửa đổi, **BẮT BUỘC ghi credit** gồm: Tên asset, Tên tác giả, Link trang nguồn, Tên & link giấy phép CC-BY-4.0, và ghi chú nếu có chỉnh sửa vào màn hình Credits / `THIRD_PARTY_NOTICES.md` của bản phát hành.
- **Nhóm MIT (`Roland09/Terrain-Stamps`, `PatchEffects`):** Giữ bản quyền & thông báo MIT.
- **Nhóm Unity Companion License (`VisualEffectGraph-Samples` textures):** Chỉ được dùng cho sản phẩm build từ Unity Engine; không tách file raw phát hành độc lập ngoài Unity.
- **Nhóm Sonniss `#GameAudioGDC`:** Dùng thương mại vĩnh viễn, không cần attribution, nhưng **nghiêm cấm phân phối file raw rời** và **nghiêm cấm dùng cho huấn luyện AI/ML**.

### Danh sách nguồn bị Từ chối (`REJECTED`) trong đợt kiểm tra
| Nguồn / Asset | URL / Đường dẫn | Lý do từ chối |
|---|---|---|
| BBC Sound Effects (`RemArc Licence`) | https://sound-effects.bbcrewind.co.uk/ | Giấy phép miễn phí RemArc **nghiêm cấm sử dụng thương mại** (chỉ cho cá nhân/giáo dục). |
| `99.Miles` Low Poly Forest Tree Pack | https://sketchfab.com/3d-models/low-poly-forest-tree-pack-5ff5a51e74324845a4e4905f182dfb2b | Phong cách Low-Poly, không đạt tiêu chuẩn Realistic PBR. |
| `bitgem` Birch Tree - Proto Series | https://sketchfab.com/3d-models/birch-tree-proto-series-free-f0203eb84beb4d638d7c45e69995a2d | Prototype không texture (`tex=0`), low-poly. |
| `guinavarro.al` Snowdrift Sonic / Fan Scenes | https://sketchfab.com/3d-models/snowdrift-sonic-sonic-a8c989e4485a4095b098b19cf4fc3c17 | Chứa nhân vật IP Sonic không phải asset môi trường sạch. |
| JangaFX Free VDB Downloads (link cũ `/free-vdb-downloads/`) | `HTTP 404 Not Found` (kiểm `2026-12-01`) | Liên kết không tồn tại ở thời điểm kiểm chứng; không đưa vào nguồn chính thức. |
| Các model Sketchfab `CC-BY-NC`, `CC-BY-ND`, `Editorial`, hoặc `Standard` | (Loại tự động khi quét `/v3/models/<uid>`) | Vi phạm điều khoản thương mại hoặc cấm chỉnh sửa. |
| Toàn bộ gói mới từ **Kenney** (`Particle Pack`, `Impact Sounds`, `RPG Audio`) | https://kenney.nl/assets/ | Bị loại bỏ hoàn toàn theo chỉ thị chủ dự án ngày `2026-12-01` để tránh sai lệch cảm giác Realistic PBR. |


## 7. Cập nhật trạng thái tải về kho staging (`2026-12-01`)

- **Tổng số gói đã tải & kiểm SHA-256 trong `SourceArt/Vendor/RealisticEnvironment/`:** `223` gói (`6.17 GiB`, `0` file 0-byte, `0` file thiếu, `0` file Kenney). Xem [MANIFEST](../../../SourceArt/Vendor/RealisticEnvironment/MANIFEST.md) và [ATTRIBUTION_CC_BY.md](../../../SourceArt/Vendor/RealisticEnvironment/ATTRIBUTION_CC_BY.md).
- **Dung lượng trống còn lại trên ổ `D:`:** `25.78 GB`.
- **Chi tiết theo nhóm nguồn:**
  - **Poly Haven + AmbientCG (`CC0-1.0`):** Đã tải đủ `01_Skies_HDRI`, `02_Terrain_PBR_Textures`, `03_Trees_And_Woodland`, `04_Cliffs_Rocks_Scree`, `05_Foliage_Grass_Flowers`, `06_Props_Camp_Structures`, `08_Decals_And_Atlases`, và `Terrain001/003/004` (2K EXR) + `WrinklesBrush001`.
  - **Sketchfab Vetted PBR (`CC-BY-4.0`, `24/24` model):** Đã tải đủ toàn bộ `evolveduk` trees/plants, `chrismartin1337` ice kit, `ElinHohler` icicle, `greg-l` thatched rural houses, `glowbox3d` well, `rakutin` cart, `ljungman`/`NoodePoodle` hay/farm, `FrodoUndead` tools, `meerschaumdigital` cabbage/veg.
  - **GitHub Terrain & VFX:** Đã tải đủ `Roland09_Terrain_Stamps` (`20` PNG MIT) và `Unity_VFXGraph_Samples` (`PerlinNoiseRGB.png`, `smoke-flowmap.png`, `LightDot.png`, `Wispy03b_Thicker_N.tga`, `WispySmoke01_8x8.tga`).
  - **OpenGameArt CC0 Audio (`5/5` gói):** Đã tải đủ `fantozzis_footsteps` (26 files), `100_cc0_sfx` (102 files), `100_cc0_sfx_2` (100 files), `100_cc0_metal_and_wood_sfx` (100 files), `rpg_sound_pack` (220 files).
- **Các mục chưa tải được tự động (giữ nguyên minh bạch):**
  - **`patch.gg` Music (theo yêu cầu người dùng):** Chờ người dùng đăng nhập plugin `patch` trong chat để truy cập và tải các bản nhạc hợp lệ từ `patch.gg`.
  - **BlendSwap (`14541`, `16484` lúa mì):** Object storage `fsn1.your-objectstorage.com` trả lỗi SSL certificate expired theo ngày hệ thống `2026-12-01` (không tắt kiểm SSL).
  - **Sonniss `#GameAudioGDC` (`CANDIDATE`):** Trả `HTTP 403 Forbidden` cho client tự động và gói dung lượng hàng chục GB — cần chọn lọc & tải thủ công qua trình duyệt nếu cần bổ sung.
  - **`RockBrush001` (`TER-014`):** AmbientCG v2 trả về `downloadFiletypeCategories: []` (chuyển sang `AUTHOR` từ `Terrain001`/`Rock051`).
  - **Blog Unity Labs 2016 (`VTX-001/002`):** Link bài blog cũ trả về `HTTP 404` (chuyển sang `AUTHOR` kết hợp `PatchFire3D.shader` + `WispySmoke01_8x8.tga`).
