# Tuxedo có sẵn sàng làm nhân vật chính chưa?

**Chưa.** FBX ngày 02/12 giữ được dáng, mặt và mảng lông đặc trưng của Tuxedo, đã có rig tay chân và cao 1,70 m. Có thể dùng bản này để thử camera và chuyển động. Đuôi lại bị kéo theo tay trái, cổ chân trái có chuỗi xương lệch, mặt FBX chưa cử động riêng được, còn quần áo hiện chỉ đứng theo dáng mẫu. Bản Refined đã sửa cổ chân, bổ sung tai và biểu cảm, đồng thời bỏ đuôi.

**Ngoại hình hiện tại đã được tác giả duyệt.** Giữ đường viền, tỷ lệ, mặt, đuôi và chất bề mặt của FBX. Đề xuất dựng lại lưới theo hình đó rồi bake lại chi tiết. Lấy cổ chân, tai, mặt và điểm gắn của Refined làm mẫu kỹ thuật. Bản thử gồm thân, một bộ đồ, body plan và điểm gắn balo, lông viền nhẹ cùng vài động tác đại diện.

## Thân hiện có và chuyển động

| Tệp | Lưới | Đỉnh trong Blender | Tam giác | Dùng tốt cho |
| --- | --- | ---: | ---: | --- |
| Tuxedo_cat/Tuxedo.fbx | output_unwrapped | 86.952 | 103.417 | Thử dáng, kiểm khớp và tham chiếu hình Tuxedo có đuôi |
| tuxedo-body.glb | Mesh_0 | 270.661 | 472.076 | Mẫu Meshy 7.5 để giữ dáng, màu và chi tiết khi làm lưới nhẹ |
| Tuxedo_Refined.blend | Tuxedo_Body | 47.078 | 94.173 | Mẫu đã hàn phần lớn đường tách trên lưới, sửa cổ chân trái, thêm tai và biểu cảm |

Số đỉnh là số Blender nhập được, gồm đỉnh tách ở đường UV hoặc biên xuất lưới. FBX có 51.726 vị trí đỉnh sau khi gom thử theo lưới 0,01 mm. Sau phép gom chẩn đoán, còn 119 cạnh hở và 57 cạnh có hơn hai mặt. Cần xác định vị trí trước khi hàn. Refined còn 6 cạnh hở, 2 cạnh có hơn hai mặt và 1 đỉnh rời. Vùng đầu chiếm nhiều dữ liệu. Xương Head là ảnh hưởng mạnh nhất của 50.584 đỉnh FBX, khoảng 58% tổng số.

FBX có gốc vật thể và gốc rig tại (0,0,0), tỷ lệ 1, cao 1,70 m từ sàn đến đỉnh tai. Trong Blender nhân vật đứng theo +Z, mặt nhìn −Y, rig và mesh có xoay vật thể +90° quanh X. Gốc ở mặt sàn và lệch khoảng 6 cm theo X so với trung điểm của hai khớp bàn chân. GLB nguồn cũng cao 1,70 m và đế chân ở sàn, với nút Tuxedo_Root cao 0,851 m và tỷ lệ khoảng 0,893. Chuẩn bàn giao đề xuất là gốc sàn giữa chân, tỷ lệ 1, trục đứng +Y và hướng nhìn +Z khi vào Unity.

![Các tư thế thủ công trên thân FBX](01-poses.png)

| Vùng | Kết quả quan sát và đo |
| --- | --- |
| Vai, nách và khuỷu | Khi giơ tay cao, vai và nách bị bóp rồi kéo dài, rõ hơn bên trái. Trong mẫu cạnh quanh vai trái, 5% cạnh co còn khoảng 47% chiều dài ban đầu hoặc ít hơn, và 5% cạnh giãn lên khoảng 155% hoặc hơn. Khuỷu giữ được nếp chính, một phần cạnh ở khuỷu phải giãn mạnh. |
| Hông và gối | Sải chạy đọc rõ. Khi xổm sâu, hông trái nén và mặt trong hai gối có nếp gập gắt. Trong vùng quanh gối, 5% cạnh co còn khoảng 38–41% hoặc ít hơn. Ảnh xổm đã hạ thân để điểm thấp nhất chạm sàn. Cần clip có khóa chân để đánh giá điểm đặt chân và thăng bằng. |
| Cổ chân trái | FBX có Bone_008 và Bone_007 chen giữa cẳng chân và bàn chân. Bone_008 mạnh nhất ở 692 đỉnh, LeftFoot không đứng đầu ở đỉnh nào. Refined bỏ hai xương đó, nối thẳng LeftLowerLeg → LeftFoot và chuyển trọng số. Với cùng góc xổm, số cạnh quanh cổ chân trái giãn quá 1,5 lần giảm từ 45/2.953 xuống 19/2.285. |
| Bàn tay và ngón | Có ngón cái và ba ngón dài mỗi bên. Bàn tay cong được trong tư thế ra phép. Lưới tam giác dày quanh móng và khe ngón làm nếp gập khó sửa. Cần kiểm khe ngón và dáng nắm với kiếm, trứng và cốc thật. |
| Cổ, mặt và tai | Trong phép quay đầu khoảng 68° tổng, 428/5.227 cạnh quanh cổ giãn quá 1,5 lần. Mắt, mõm và tai có nhiều tam giác nhỏ. Nên đặt các vòng lưới dọc theo viền mí, quanh miệng, chân tai và cổ để điều khiển biến dạng. |
| Đuôi | Có hình đuôi nhưng rig FBX thiếu xương điều khiển riêng. Trong 3.746 đỉnh ở phần đuôi nhô ra sau thân, 3.248 đỉnh chịu ảnh hưởng mạnh nhất từ LeftUpperArm, 498 từ LeftUpperLeg. Chỉ nâng cánh tay trái 85° đã làm vùng này dịch chuyển trung vị 31,4 cm, tối đa 44,5 cm. Khi xoay hông 40° đuôi đi theo cả rig. Vì vậy chưa thể thử vẫy riêng. |

![Chi tiết lưới FBX quanh các khớp, mặt và đuôi](02-topology.png)

![So sánh đuôi và cổ chân giữa FBX và Refined](03-tail.png)

Phép đo cạnh lấy mẫu trong vùng quanh từng khớp ở thế nghỉ, rồi so độ dài của cùng cạnh sau khi tạo tư thế. Đây là cách khoanh vùng biến dạng. Chạy và ra phép trong hình là tư thế thủ công, chưa dùng clip game.

### Xương và khuôn mặt

FBX có **60 xương** và tất cả 86.952 đỉnh đều có 1–4 ảnh hưởng từ xương. Tổng trọng số mỗi đỉnh nằm trong khoảng 1 ± 0,005. Trọng số cộng đúng vẫn có thể điều khiển sai vùng như ở đuôi. FBX chứa action `SmartRigArmature|rest|BaseLayer`, từ frame 1 đến 2. Chưa có bộ clip chuyển động đi cùng Tuxedo.

| Nhánh | Tên trên FBX |
| --- | --- |
| Thân và đầu | Hips → Spine → Chest → UpperChest → Neck → Head. HeadEnd và headfront cùng là con của Head. |
| Vai đến tay | Từ UpperChest, mỗi bên là {Left/Right}Shoulder → {Left/Right}UpperArm → {Left/Right}LowerArm → {Left/Right}Hand. |
| Ngón | Dưới mỗi Hand có bốn chuỗi Thumb, Middle, Ring, Little. Mỗi chuỗi dùng tên bên + tên ngón + hậu tố Proximal → Intermediate → Distal → DistalEnd. Ví dụ LeftThumbProximal. |
| Chân trái | Hips → LeftUpperLeg → LeftLowerLeg → Bone_008 → Bone_007 → LeftFoot → LeftToes → LeftToesEnd. |
| Chân phải | Hips → RightUpperLeg → RightLowerLeg → RightFoot → RightToes → RightToesEnd. |

Các vị trí bắt buộc của Unity Humanoid đều có xương ứng viên theo tên và nhánh. Các vị trí tùy chọn như vai, ngực, cổ, ngón chân và ngón tay cũng có ứng viên. Có thể để trống ô ngón trỏ nếu giữ bàn tay bốn ngón. Nên dùng chuỗi cổ chân đã sửa, kiểm tư thế chuẩn và trục khớp rồi xác minh Avatar và chuyển clip thật trong Unity. Xương tai, đuôi và điểm gắn cần điều khiển ngoài bộ Humanoid.

FBX có mắt và mõm trên cùng mesh, thiếu blendshape và xương mắt, mí, hàm, tai. Refined có **70 xương** sau khi bỏ hai xương cổ chân, thêm Ear_L, Ear_R và 10 xương điểm gắn không biến dạng. Hai tai cử động được. Bảy blendshape gồm Blink_L, Blink_R, Squint, Brow_Raise, Brow_Lower, Smile, Frown. Hai mắt gần khép ở góc trước, còn một vệt xanh mỏng ở nếp mí. Cần kiểm khi mở lại và nhìn xiên. Cười và cau còn nhẹ. Bản này chưa mở hàm hoặc đảo mắt riêng được. Preview cận lưng vẫn thấy gờ ở chỗ vá gốc đuôi. [Ảnh cận bản Refined](../PostProduction/Tail_Removal_Closeup.png)

![Nhắm mắt, biểu cảm và nghiêng tai trên Refined](04-face.png)

### UV, màu và lông

UV là cách trải bề mặt 3D lên ảnh. Kết quả lấy mẫu tâm pixel trong một ô UV ở 2.048 × 2.048. Mật độ dưới đây là trung vị có tính theo diện tích bề mặt, quy về ảnh 4.096 × 4.096. Mỗi thân có một lớp UV.

| Bản | Ô UV được phủ | Chồng lấn trong ô | Trung vị toàn thân | Mặt / thân giữa / chân |
| --- | ---: | ---: | ---: | ---: |
| FBX | 66,6% | 0 điểm mẫu | 1.713 px/m | 3.787 / 1.584 / 1.497 px/m |
| Refined | 60,7% | 0,0017% | 1.702 px/m | 3.787 / 1.584 / 1.497 px/m |
| GLB nguồn | 71,7% | Vết nhỏ có hai lớp, dưới 0,001% | 2.372 px/m | 2.376 / 2.381 / 2.377 px/m |

Không thấy tam giác ra ngoài ô UV. Có 2 tam giác UV gần bằng 0 ở FBX, 1 ở Refined và 25 ở GLB. Lấy mẫu có thể bỏ sót vết rất nhỏ. FBX ưu tiên mật độ mặt khoảng 2,4 lần thân giữa theo chiều dài. Cần kiểm khoảng đệm giữa các mảnh và đường nối khi giảm độ phân giải.

FBX dùng một vật liệu BakedMaterial với bốn PNG nhúng 4K gồm Base Color, Normal, Roughness và Metallic. Refined dùng các ảnh cùng tên và kích thước. GLB nguồn có Base Color và Normal 4K, cùng Metallic/Roughness gộp 2K, với kênh B là metallic và G là roughness. FBX và GLB nguồn không có map AO riêng được nối. Trung vị mẫu màu của FBX cho roughness khoảng 0,96 và metallic khoảng 0,008. Lông nên gần như phi kim. Có thể thay map metallic bằng giá trị hằng sau khi duyệt vật liệu.

Ảnh chỉ dùng Base Color vẫn hiện chuyển sáng tối quanh mắt và giữa trán, sọc sáng mảnh trên trán, chấm lóe trên mắt và ria trắng bám mặt. Những dấu này vẫn hiện khi đổi hướng nắng. Ảnh PBR cho thấy lông ở thân chủ yếu đọc qua màu, normal và dáng khối, với ít sợi tách khỏi viền. Nên duyệt vùng đen quanh mắt, chấm lóe trong mắt, mép trắng ở mõm/ngực và độ đều của lông dưới ánh sáng ban ngày sáng rõ của game. Từ ảnh hiện có chưa xác định được dấu nào là màu lông chủ ý, bóng đã nằm trong màu hay dấu vết của bước tạo ảnh và bake. So lại dưới cùng đèn và camera khi bake để giữ đúng diện mạo đã duyệt.

![Ảnh màu phẳng, PBR, bốn map và sơ đồ UV](05-materials-uv.png)

### Trang phục và avatar trong game

Hai scene trang phục có thân tĩnh. Các món đồ đều thiếu armature và nhóm trọng số. Bộ thường và cloak dùng thân GLB thử đã bỏ đuôi. Bộ vest dùng GLB nguồn còn đuôi. Khi đặt đồ rời lên FBX đúng tọa độ, thế nghỉ gần hình thử, dù đuôi và mép lông cổ làm thay đổi khoảng hở. Trong sải chạy, ngực, tay và đùi xuyên bộ thường. Khi ra phép, tay thoát khỏi tay áo vest. Mũ trùm đứng yên khi đầu đổi hướng và che bớt mặt. Fedora có thể gắn cứng vào đầu và cần thử khoảng hở ở tai. Áo, quần và vest cần chia trọng số theo rig chung. Với áo choàng, kiểm mũ trùm theo đầu/cổ, cape theo vai/lưng và khe cho đuôi. Dùng vùng ẩn thân theo từng món và kiểm phối lớp. Polo và quần có họa tiết màu 1K, viền áo choàng 512 × 1.024. Vest và fedora chủ yếu dùng màu và tham số vật liệu.

![Thử ba bộ đồ trên thân mẫu và FBX](06-outfits.png)

Thử chuyển trọng số tạm lên polo theo bề mặt thân gần nhất, với tối đa bốn ảnh hưởng mỗi đỉnh. Ống tay đi theo tay và bớt xuyên, nhưng vải kéo nhọn từ nách xuống thân áo. Kết quả này xác định vùng cần chia trọng số và sửa vải thủ công. Chưa thử chuyển trọng số cho quần, vest hoặc cloak.

![Polo khi ra phép trước và sau khi chuyển trọng số tạm](07-polo-weights.png)

UV trang phục đang phục vụ họa tiết lặp. Lưới thân polo có hai lớp trùng trên 79,6% ô UV. Quần caro trải tới V = 2,36, viền cape tới V = 3,52. Cách trải này có thể dùng cho màu lặp, nhưng cần UV riêng nếu bake chi tiết riêng từng mặt và từng vùng trang phục.

Hai cột số ghi **đỉnh / tam giác**. Tam giác giữ nguyên khi xuất món rời. Số đỉnh thay đổi ở đường tách của GLB.

| Lưới | Scene Blender | GLB rời |
| --- | ---: | ---: |
| Thân thử bộ thường Mesh_0 | 243.787 / 423.782 | 244.619 / 423.782 |
| Polo_Body | 8.976 / 17.952 | 9.442 / 17.952 |
| Polo_Collar | 256 / 504 | 314 / 504 |
| Polo_Buttons | 48 / 88 | 112 / 88 |
| PlaidPants_Body | 5.566 / 11.136 | 5.800 / 11.136 |
| PlaidPants_Drawstring | 200 / 364 | 313 / 364 |
| PlaidPants_Tag | 8 / 12 | 24 / 12 |
| Fedora_Body | 2.910 / 5.824 | 3.777 / 5.824 |
| Fedora_Band | 676 / 1.336 | 1.181 / 1.336 |
| Cloak_Cape | 3.910 / 7.816 | 3.978 / 7.816 |
| Cloak_Hood | 3.194 / 6.384 | 3.284 / 6.384 |
| Cloak_Clasp_Chains | 1.832 / 3.496 | 3.446 / 3.496 |
| Thân thử vest Mesh_0 | 270.661 / 472.076 | Dùng GLB nguồn |
| Suit_Trousers | 3.002 / 5.768 | 3.581 / 5.768 |
| Suit_Shirt | 1.408 / 2.368 | 1.560 / 2.368 |
| Suit_Waistcoat | 3.896 / 7.792 | 5.070 / 7.792 |
| Suit_Jacket | 9.986 / 19.792 | 12.443 / 19.792 |
| Suit_Bowtie | 152 / 272 | 308 / 272 |
| Suit_PocketSquare | 50 / 80 | 64 / 80 |
| Suit_Buttons | 252 / 468 | 576 / 468 |

Dự án dùng Unity **6000.6.9f1**, URP **17.6.0**. PlayerAvatarView dò Transform theo đúng tên, phân biệt hoa thường, rồi tạo prefab đồ gắn làm con. Bảy khóa head, body, hands, feet, main-hand, off-hand, accessory lần lượt trỏ đến head, chest, hand_R, foot_R, hand_R, hand_L, neck. Head hoặc Socket_Head của Tuxedo không khớp khóa tìm head. Đồ bám xương cần cách nối renderer của đồ vào danh sách xương của thân. Ánh xạ phải chạy cho gameplay lẫn màn hình trang bị. [PlayerAvatarView](../../../Assets/MochiGrove/PlayerAvatar/Runtime/PlayerAvatarView.cs) · [EquipmentAvatarAdapter](../../../Assets/MochiGrove/PlayerFoundation/Integration/EquipmentAvatarAdapter.cs) · [EquipmentAvatarPreview](../../../Assets/MochiGrove/PlayerAvatar/Runtime/EquipmentAvatarPreview.cs)

Preview lấy model và Idle từ cấu hình, lấy mẫu Idle ở 20% clip trên Animator rồi gắn đồ lên model đó. Sandbox đang trỏ model/Idle preview về knight.glb. Gameplay dùng Animator và Playables trong CharacterPresentation với root motion tắt. Hệ thống có điểm ra phép, mốc lòng bàn chân và hồ sơ tiếp đất. Prefab có CastingSocket và MeleeOrigin. Cast hiện tại dùng đường dẫn rig/pelvis/..., khác hierarchy Tuxedo. Cần chuyển hoặc thay clip, rồi kiểm vị trí VFX, kiếm và bàn chân. Tệp Docs/HeoDaDen/PlayerIntegration.md vắng trong checkout. Các kết luận tích hợp dựa vào mã, prefab, scene, bộ clip và README nguồn. [CharacterPresentation](../../../Assets/MochiGrove/Gameplay/Runtime/Presentation/CharacterPresentation.cs) · [Player.prefab](../../../Assets/MochiGrove/Gameplay/Content/Prefabs/Player.prefab) · [Bộ clip](../../../Assets/MochiGrove/Gameplay/Content/Authoring/CharacterClips.asset) · [Cast hiện tại](../../../Assets/MochiGrove/Gameplay/Content/Authoring/Clips/cast.anim) · [Danh sách clip Tuxedo](../README.md)

## Chia vùng cơ thể và gắn trang bị

**Đo trên FBX** cho thấy thân chỉ có một mesh, một vật liệu và một UV chính. Blender đọc được 48 nhóm trọng số mang tên xương, không có vertex color hoặc bộ nhãn riêng cho đầu, thân, chi, đuôi hay tai. Rig cho biết xương nào kéo đỉnh, còn body plan cho biết va chạm rơi vào vùng nào, món đồ che vùng nào và bộ phận nào thực hiện chức năng thị giác hoặc thính giác. Đuôi bị tay trái kéo là ví dụ cụ thể về việc hai loại dữ liệu này có thể khác nhau.

![Minh họa các vùng cơ thể và vị trí gắn balo trên thân FBX](08-body-parts.png)

Ảnh dùng màu tạm trên bản sao. Ranh giới dựa sơ bộ vào xương ảnh hưởng chính và vị trí trên hình, riêng tai và đuôi được khoanh theo dáng. Đây là sơ đồ để duyệt phạm vi. Chấm xanh sau lưng đánh dấu vị trí gắn balo đề xuất.

| Cách chia | Dùng ở đâu | Điểm cần lưu ý |
| --- | --- | --- |
| Nhóm đỉnh theo vùng trong Blender | Khoanh vùng, đối chiếu ranh giới, chuyển nhãn qua lưới mới và vẽ vùng lông/ẩn thân dưới đồ. | Dùng nhóm có tên riêng hoặc dữ liệu nhãn trong bản làm việc. Nếu cần xuất vùng mặt cho shader, bake sang mask/vertex color và kiểm lại sau khi nhập. FBX khuôn mẫu không tự biến các nhóm tác giả thành dữ liệu gameplay. Tránh cho nhóm nhãn đi vào bộ trọng số xương. |
| ID vật liệu | Tách nơi cần shader khác, ví dụ mắt và miệng hoặc dải lông. Có thể tô màu vùng tạm để kiểm. | Mỗi vùng gameplay dùng một vật liệu sẽ tăng số lượt vẽ và làm khó đổi LOD, dù chất liệu giống nhau. Giữ số vật liệu theo nhu cầu hiển thị. |
| Mesh rời | Hợp với mắt/hàm trong, ria hoặc lông rời, áo quần và vật gắn riêng. | Giữ lớp thân nhìn thấy liền tại vai, cổ, gối và gốc đuôi để tránh hở hoặc lệch sáng khi cử động. Nếu cần ẩn thân dưới đồ, ưu tiên vùng che có chủ ý và kiểm từ camera chơi. |
| Map từ xương sang vùng | Khởi tạo vị trí và kích thước vùng va chạm, bám theo khớp khi nhân vật cử động. | Duyệt mỗi vùng riêng. Một vùng như thân có thể bám nhiều xương. Mắt hoặc mũi có thể gắn mốc vào đầu dù chưa có xương riêng. Giữ ID vùng qua mọi bản rig và LOD. |

**Đường đưa vào Unity được đề xuất:** dùng `AgentBodyPlan` sẵn có làm nguồn ID, quan hệ cha–con, vùng chịu va chạm, khối lượng, diện tích hở, cách nhiệt cơ bản và điều kiện có thể che bằng giáp. Prefab gán từng ID vào Transform và collider đi theo xương, rồi gán từng socket ID vào một Transform có vị trí và hướng rõ ràng. Danh sách ví dụ dưới đây dùng tên đề xuất. Duyệt ranh giới trong Blender, sau đó kiểm chúng bằng collider trong game.

| Vùng đề xuất | Xương và vùng va chạm | Chức năng và điểm gắn |
| --- | --- | --- |
| `body` → `torso` | Hips, Spine, Chest. Một hoặc vài khối đơn giản cho thân; vùng bao toàn thân chỉ dùng đường dự phòng đã định. | Ngực cho giáp/áo. Mốc lưng riêng cho `backpack` theo Chest, có trục local và kiểm balo với cape, vũ khí đeo và yên. |
| `head` → `eye.l/r`, `ear.l/r`, `nose` | Head và hai xương tai dự kiến. Gắn mốc mắt/mũi/tai ở vị trí cơ quan. Ưu tiên collider vùng đầu, chỉ tách collider nhỏ nếu ca gameplay cần đánh trúng riêng. | Mắt, tai và mũi bật thẻ Sight, Hearing và Smell tương ứng. Mũ gắn đầu. Nếu món đồ làm giảm nghe/nhìn, dữ liệu món phải chỉ rõ vùng và hiệu ứng. |
| `arm.l/r` → `hand.l/r` | Xương cánh/cẳng tay và bàn tay. Collider đơn giản cho các đoạn cần thiết, kiểm chồng lấn ở cổ tay. | Bàn tay là điểm giữ kiếm, đuốc, trứng, dây cương và dụng cụ. Mốc găng và mốc giữ đồ có thể tách. Mốc VFX ra phép là điểm hiển thị theo hợp đồng gameplay. |
| `leg.l/r` → `foot.l/r` | Xương đùi, cẳng chân, bàn chân đã sửa. Mỗi bàn chân có mốc lòng chân để đo tiếp đất. | Vùng vận động và che phủ đùi/cẳng/giày. Một món găng hoặc giày có thể che cặp trái/phải theo hệ slot hiện hành. |
| `tail` | Bám chuỗi đuôi mới từ hông. Dùng khối đơn giản theo một vài đoạn nếu thiết kế cần va chạm đuôi. | Giữ dáng đuôi hiện tại. Chốt riêng ảnh hưởng gameplay của đuôi nếu cần, như va chạm và phần hở khi mặc áo. |

Unity dùng collider gameplay và ID để quyết định vùng trúng, mức che của từng món và cơ quan bị ảnh hưởng. Dùng vùng trúng cụ thể trước vùng bao dự phòng theo quy tắc được duyệt. Liệt kê vùng che bởi món đồ và thứ tự lớp áo/giáp để tránh cộng cách nhiệt hai lần. Ước lượng diện tích hở theo vùng rồi để Environment dùng điều kiện che phủ của trang bị. Giữ collider di chuyển chính độc lập với các vùng nhận đòn. Dò bằng ID và tham chiếu prefab, kiểm ID trùng, chưa gán xương, collider chồng lấn và thiếu điểm gắn ngay lúc authoring. Giữ bảy khóa đồ cũ qua lớp ánh xạ của player trong bước đầu. Balo chỉ đổi vị trí hiển thị theo vị trí món đang được Inventory quản lý, kể cả lúc chuyển balo từ lưng sang ngựa hoặc đặt xuống.

`AgentBodyPlan`, dữ liệu `BodyPart` và `BodySocket`, cùng tra cứu dự phòng đã có trong repo. Dữ liệu và liên kết collider/Transform riêng cho Tuxedo là phần đề xuất. Cần ghép với thống kê và ledger hiện có để kiểm việc mặc/cởi đồ trên Tuxedo lẫn một agent khác. [AgentBodyPlan](../../../Assets/MochiGrove/Agents/Runtime/AgentBodyPlan.cs) · [BodyPart](../../../Assets/MochiGrove/Agents/Runtime/BodyPart.cs) · [BodySocket](../../../Assets/MochiGrove/Agents/Runtime/BodySocket.cs) · [Body plan và trang bị](../../../.agents/plans/game-completion/agent-system-design.md)

## Lông thật khi nhìn gần, giữ ngoại hình đã duyệt

FBX đã có màu, vân lông và dáng khối được duyệt. Tóc/lông bề mặt, mảng ngực, ria và mép tai hiện đọc chủ yếu qua khối mesh và ảnh. FBX chưa có lớp lông riêng để phản ứng với ánh sáng, nước hoặc chuyển động. Giữ ảnh FBX khô ở cùng góc, ánh sáng và tiêu cự làm mẫu so. Mục tiêu là làm viền mềm hơn ở gần mà vẫn giữ đúng hình đầu, mắt, mép lông trắng và chiều rộng thân.

![Cận mặt FBX và thử dải lông trên viền má, tai](09-fur-card-study.png)

Ảnh phải thử thêm các dải alpha rất ngắn trên bản sao Blender. Phép thử 105 dải chủ yếu cho thấy thay đổi nhỏ ở viền khi nhìn gần. Cần chỉnh hướng và độ tơi để hình đọc rõ hơn, rồi so lại với ảnh gốc. Các trạng thái môi trường và chi phí URP nằm trong kế hoạch kiểm bên dưới.

| Phương án lông | Đổi lại |
| --- | --- |
| Lớp vỏ lông (shell fur) | Tạo nhiều lớp mỏng đẩy ra khỏi thân, đọc được một lớp lông dày trên diện rộng. Mỗi lớp tăng số pixel bị vẽ chồng, bóng và chi phí khi thấy gần. Dễ lộ tầng ở viền và gây nhiễu ở khoảng cách xa. Giữ làm thử nghiệm một vùng nhỏ nếu lông ngắn/phối dải chưa đạt hình đã duyệt. |
| Dải lông có ảnh alpha | Dùng dải nhỏ để mô tả cụm lông hoặc vài sợi. Định hướng và đặt chính xác ở má, viền tai, cổ hoặc đuôi. Có thể tạo chi tiết với ít mặt, nhưng rìa cắt có thể rung khi camera chạy và nhiều dải chồng vẫn tốn pixel. |
| **Lông ngắn bake + dải viền chọn lọc** | Giữ vật liệu và khối ở phần lớn thân, dùng một atlas dải alpha-clip cho vài vùng. Ria dài cần chuyển động có thể là dải riêng được gắn vào rễ. Phù hợp nhất với yêu cầu giữ diện mạo. |

Thử gần ở LOD0 với khoảng 5–12 nghìn tam giác cho lông/ria là trần thử ban đầu, có thể thấp hơn nếu ảnh so đạt. LOD1 giảm cụm và bỏ phần lớn ria xa, LOD2/3 chủ yếu đọc lông qua vật liệu thân. Bind dải lông vào đúng xương vùng đó và bố trí theo vùng che thực sự của trang phục. Đổi LOD phải giữ màu và đường viền. Dùng alpha-clip và mipmap có kiểm độ phủ, xem chuyển động camera, bóng, cảnh nhiều nhân vật, cả gameplay lẫn preview trang bị. Trong Unity, đo thời gian GPU/CPU, số lượt vẽ, bộ nhớ atlas và độ dày vùng pixel vẽ chồng. Profile nắng, bóng râm có màu và ánh ngược trước khi quyết số dải.

### Ướt, bám sương và sém

`_MochiSurfaceState` hiện là bản đồ mặt đất theo tọa độ XZ, 128 × 128 texel, mỗi texel 1 m và cửa sổ dịch theo vùng hoạt động. R là tan, G là sương/băng, B là sém, A là ướt. `_MochiSurfaceStateRect` xác định phạm vi. Shader đất/cỏ dùng các kênh này trực tiếp. Nếu shader Tuxedo đọc bản đồ theo XZ của mọi sợi, nó sẽ đổi màu theo mặt đất bên dưới ngay cả khi ở trên ngựa. Lông ướt cũng sẽ khô tức thì khi bước khỏi ô ướt.

**Đề xuất** lấy mẫu mặt đất từ điểm chân có tiếp xúc, nếu nằm trong phạm vi hợp lệ và vật liệu/vị trí phù hợp. Dùng kết quả như một nguồn đầu vào cùng mưa, nước, băng, nguồn nóng hoặc va chạm đã được lớp Environment xác nhận. Ghi trạng thái của nhân vật theo vùng (thử chân, thân và đầu trước), để trạng thái đi theo Tuxedo và đổi dần khi khô, ấm hoặc hồi phục theo luật game. Những vùng được đồ che cần nhận mức phơi riêng. Truyền cường độ và mask vùng cho shader thân, dải lông và đồ thích hợp bằng thông số từng renderer hoặc đường dữ liệu hiện có được Lead duyệt. Repo đã có ví dụ MaterialPropertyBlock trong lớp hiển thị vật thể phản ứng. Dùng làm tham chiếu cho việc truyền dữ liệu, rồi đo chi phí trên URP, gồm khả năng dùng SRP Batcher. Chỉ cập nhật thông số khi trạng thái đổi.

| Tình huống | Hình ảnh đề xuất | Ca kiểm |
| --- | --- | --- |
| Ướt | Lông sẫm vừa phải, cụm viền cụp/bết nhẹ, điểm phản sáng rõ hơn. Giữ rõ biên đen–trắng. | Lội qua nước rồi bước ra đất khô. Chân đổi trước và khô dần. Đứng trên vật cao hoặc cưỡi ngang ô ướt không tự làm thân ướt. |
| Bám sương (frost) | Phủ nhạt ở đầu sợi vùng phơi, tăng độ thô và giảm động nhẹ. Khi sương tan có thể chuyển sang ẩm theo trạng thái Environment. | Qua chỗ lạnh rồi đến nguồn ấm. Giáp/áo che vùng nào thì phần lông đó phản ứng theo dữ liệu che phủ. |
| Sém (scorch) | Xỉn và sần cục bộ, giảm chiều cao dải ở nơi bị tác động. Chốt độ đọc trên lông đen bằng chênh độ thô và viền. | Bước qua nền từng cháy và chịu tác động nhiệt trực tiếp là hai ca riêng. Vết sém lông chỉ xuất hiện sau tác động được mô phỏng. |

Giữ việc ướt/lạnh hoặc nhận tổn thương ở các hệ gameplay hiện có. Shader trình bày trạng thái, và preview có thể lấy cùng dữ liệu hoặc dùng trạng thái khô mặc định theo quyết định UI. Agent có thể build shader/mask, đấu tín hiệu, kiểm chuyển trạng thái và đo hiệu năng. Tác giả duyệt độ mềm/mật độ lông, ria, độ ướt bóng, màu sương và phạm vi nhìn thấy của sém trong ánh sáng của game. [SurfaceStateField](../../../Assets/MochiGrove/Environment/Integration/SurfaceStateField.cs) · [CorridorSurface](../../../Assets/MochiGrove/World/BlueCorridor/Authoring/CorridorSurface.shader) · [MatterStatePresenter](../../../Assets/MochiGrove/Environment/Integration/MatterStatePresenter.cs) · [Hướng đồ họa](../../../Docs/HeoDaDen/CreativeDirection/README.md)

## Rig phụ và điểm đặt tay chân

FBX hiện có rig thân/ngón và một action nghỉ. Đuôi, tai, ria, chuyển động mềm vùng má/bụng và áo không có bộ điều khiển riêng. Bản Refined có hai xương tai và biểu cảm ở mặt để tham chiếu. Giữ phần chuyển động chính ở Animator/Playables. Thêm mức điều khiển sau tư thế chính để khóa tiếp xúc và làm các phần mềm theo đà chuyển động.

| Vùng | Cấu hình đề xuất | Khi nào giảm hoặc tắt |
| --- | --- | --- |
| Đuôi | 4–6 xương từ hông, vẽ lại trọng số và giữ nguyên đường đuôi của FBX ở thế nghỉ. Clip định dáng chính; spring/dynamic bones thêm quán tính với giới hạn góc. Kiểm va với thân, áo, balo và yên. | Giảm dao động khi ngồi, cưỡi, bị ép dưới vải, ướt/đóng sương. Ở xa dùng dáng từ clip. |
| Tai | 1–2 xương mỗi bên, pose theo việc lắng nghe/cử chỉ, thêm nảy nhẹ sau chuyển động đầu. Có dáng tai riêng để tránh xuyên mũ. | Chỉ giữ pose chính ở xa. |
| Ria | Gắn rễ ria vào mõm, điều khiển một cụm mỗi bên hoặc vài ria chính ở LOD gần. Chuyển động nhỏ theo má và đầu. | Ở xa bake vào vật liệu hoặc giữ cố định. Đối chiếu hai lượt ảnh để tránh hiện ria kép. |
| Má và bụng | Dùng blendshape cho mặt để giữ đúng biểu cảm và tầm mắt. Nếu cần độ mềm, thử một xương mềm có giới hạn ở bụng và biến dạng nhẹ vùng má. | Giữ biên độ nhỏ. Tắt khi đội đồ che hoặc ở khoảng cách khó thấy. Duyệt gần để tránh đổi hình mặt. |
| Cape và quần áo | Áo/quần ôm thân chia trọng số, sửa nếp theo tư thế. Cape cần khóa phần vai/cổ; thử xương có quán tính và khối va chạm thân. Thử Unity Cloth riêng cho phần rủ nếu có khác biệt nhìn thấy. Giới hạn đỉnh tự do và va bằng capsule/sphere phù hợp, kiểm xuyên với đuôi, tay, yên và balo. | LOD xa dùng xương hoặc clip. Reset trạng thái mô phỏng sau dịch chuyển xa, hồi sinh hoặc mở lại preview. |

**IK** đặt bàn tay/bàn chân vào mục tiêu của tư thế, trong khi giữ chuyển động tự nhiên ở khuỷu và gối.

- **Chân trên địa hình:** tạo mốc lòng chân trái/phải cho Tuxedo và hồ sơ bước theo bộ clip. Dò độ cao và pháp tuyến tại điểm đặt chân, khóa bàn chân khi đang chịu lực, giới hạn độ nghiêng, chỉnh hông trong phạm vi nhỏ. Nhả khi nhấc chân, nhảy, bước qua mép, lăn né hoặc cưỡi. Kiểm đường dốc, bậc và hai chân lệch độ cao. `FootContactProfile` hiện hỗ trợ pha bước và phát sự kiện khi chạm nền. Code tắt Foot IK trên clip; raycast đang phát sự kiện, chưa đặt lại xương bàn chân.
- **Tay khi cưỡi:** đặt mốc yên, bàn đạp và vị trí dây cương trên prefab ngựa. Đồng bộ hông và chân theo yên, mỗi tay có một đích và hướng khuỷu. Nhả tay khi leo/xuống. Sandbox hiện nâng model 0,8 m khi cưỡi và cho aim/cast. Nếu giữ hành vi đó, thử một tay giữ cương, tay kia vẽ, sau đó trả về tư thế cưỡi. Cần clip của người cưỡi để kiểm nhịp và cao độ; offset đang có chỉ dùng để đối chiếu.
- **Tay vẽ phép:** clip đặt dáng cơ bản, giới hạn tầm với và hướng lòng tay theo đường vẽ, trộn ràng buộc mượt khi bắt đầu, nhả hoặc hủy. Khi vẽ trong lúc cầm đồ, dùng quyết định tay nào đang rảnh từ hành động/trang bị. Mốc hiển thị nên theo bàn tay sau khi tính pose. Xác minh thứ tự đọc `CastingSocket` của gameplay với đồ họa và thời điểm lấy mẫu để tránh lệch một khung hoặc đổi nguồn phát.
- **Unity:** Animation Rigging với Two Bone IK là phương án nếu Lead duyệt thêm package, rồi ghép vào một luồng đánh giá cùng PlayableGraph đang chạy thủ công. Manifest và lockfile hiện không có Animation Rigging. Unity Cloth có trong manifest, việc có module chỉ xác nhận khả năng thử trên renderer phù hợp. Nếu dùng giải IK khác, phải chứng minh cùng các ca tiếp xúc. Trong một lượt pose, xác định chủ sở hữu từng vùng xương, tính clip, ràng buộc, phần chuyển động phụ rồi đọc điểm hiển thị ở thời điểm đã xác nhận. Dùng pose ổn định cho preview, reset đà ở teleport/load và giảm tính toán ở LOD xa.

Agent có thể tạo xương/mốc từ dáng khóa, dựng ràng buộc, thiết lập lò xo/vải và quay cùng clip khi chạy, cưỡi hoặc vẽ phép. Tác giả duyệt mức đàn hồi, dáng tai/đuôi theo cảm xúc, biên độ má/bụng và cách áo rủ. Giao đất và yên cùng cỡ với mẫu game để kiểm tiếp xúc có ý nghĩa. [CharacterPresentation](../../../Assets/MochiGrove/Gameplay/Runtime/Presentation/CharacterPresentation.cs) · [GameplayActor](../../../Assets/MochiGrove/Gameplay/Runtime/Actor/GameplayActor.cs) · [Cưỡi trong sandbox](../../../Assets/MochiGrove/TitanMission/Integration/TitanMissionHost.Expedition.cs) · [Packages/manifest.json](../../../Packages/manifest.json)

## Cấu hình mục tiêu đề xuất

Các con số là ngân sách xuất phát để đo trên cảnh thật. Bộ vest thử đã có 36.540 tam giác trước khi mặc lên thân, trong đó áo khoác chiếm 19.792. Chốt nền tảng, khoảng cách camera và số nhân vật ở gần trước khi khóa ngân sách.

| Hạng mục | Mục tiêu bản thử |
| --- | --- |
| Lưới và LOD | Thân gồm đầu, mắt và miệng khoảng 35–50 nghìn tam giác ở LOD0. Thêm 5–12 nghìn cho cụm lông và ria chọn lọc, 12–22 nghìn cho một bộ đồ. Tổng khoảng 52–84 nghìn gần camera. Tổng mục tiêu ở LOD1 là 25–40 nghìn, LOD2 là 10–18 nghìn, LOD3 là 4–8 nghìn. Giữ dáng mặt, tay, chân và đuôi qua các lần đổi mức. Đo cùng bóng đổ và màn hình trang bị. |
| Vật liệu | Một bộ 4K cho thân và đầu ở gần, thử biến thể 2K trên máy mục tiêu. Bộ đồ khoảng 2K, ưu tiên họa tiết thấy được khi chơi. Base Color ở sRGB, Normal dạng tangent, đóng gói AO và Metallic/Smoothness theo shader URP. Smoothness bằng 1 trừ Roughness. Lông phi kim. Duyệt vật liệu dưới nắng sáng và bóng râm có màu. |
| Rig | Root ở sàn, chuỗi Humanoid sạch, tư thế chuẩn đã kiểm, tối đa 4 ảnh hưởng mỗi đỉnh. Chốt số ngón theo thiết kế, giữ trục gập nhất quán. Tai 1–2 khớp mỗi bên. Đuôi dùng chuỗi thử 4–6 khớp và giới hạn vướng lưng hoặc yên. Thân và đồ dùng chung rest pose và bind pose. |
| Mặt | Blink trái/phải, squint, nâng/hạ mày, cười, cau, mở hàm, mím môi và hướng nhìn. Ưu tiên nếp khép mí, đường mép miệng sạch và mắt riêng đủ để nhìn mục tiêu. Duyệt nét tập trung khi vẽ phép, cười và ngạc nhiên. Thêm động tác miệng theo lời thoại sau khi chốt mức cận cảnh. |
| Lông URP | Bake lông ngắn thân vào màu, normal và roughness. Thử ít dải lông alpha-clip ở má, cổ, tai hoặc đuôi, thêm ria riêng ở LOD gần. Giảm dần theo khoảng cách. So độ nhiễu, bóng và chi phí các lớp che nhau trước khi chọn mật độ. |
| Điểm gắn và vùng thân | Dùng ID ổn định cho thân, đầu, tai, tay, bàn tay, chân, bàn chân và đuôi. Socket có ID riêng, part sở hữu, sức chứa và điều kiện tương thích. Prefab ánh xạ ID sang Transform. Mũ thuộc đầu, áo/giáp và cape thuộc thân trên, găng/giày phủ hai bên, mỗi tay có chỗ giữ đạo cụ, lưng có balo và trang bị. Gắn hiệu ứng phép ở điểm bàn tay theo hợp đồng hiện có. Giữ ánh xạ bảy khóa cũ của player trong bước đầu. |

Refined có Socket_Head, Socket_Chest, Socket_MainHand, Socket_OffHand, Socket_MagicCast_L/R, Socket_Foot_L/R, Socket_WeaponBack và Socket_WeaponHip. Dùng làm mẫu vị trí. Balo cần vị trí và trục riêng nếu đeo cùng vũ khí. Chốt thêm điểm gắn găng, phụ kiện cổ và áo choàng. Khi xác lập điểm gắn, cho Tuxedo thử vẽ phép, cầm kiếm/trứng và nhặt đồ khi mặc áo. Lặp thử với agent khác có trang bị tương thích để xác nhận cùng quy tắc gắn đồ chạy được trên cả hai. [Đề xuất body plan và trang bị](../../../.agents/plans/game-completion/agent-system-design.md)

## Các vấn đề theo mức ảnh hưởng

Hạng 1 cần xử lý trước khi thay avatar trong game. Hạng 2 quyết định chất lượng khi chơi và nhìn gần. Hạng 3 hoàn thiện chất lượng và hiệu năng. Ước lượng cho một thân, một bộ đồ, bộ clip thử và một vòng sửa. Phần cưỡi ngựa đầy đủ và thoại diễn xuất tính riêng.

| Hạng | Vấn đề và ảnh hưởng | Agent có thể làm | Tác giả hoặc Lead cần duyệt | Công |
| --- | --- | --- | --- | ---: |
| 1 | Đuôi kéo theo tay/chân, cổ chân trái sai chuỗi. Vai, nách, hông, gối và cổ biến dạng mạnh ở tư thế kiểm. Không có IK hay rig phụ hoàn chỉnh. | Sửa chuỗi bàn chân, làm xương đuôi/tai, cân lại trọng số và kiểm tư thế. Ghép bài IK đặt chân, vẽ phép, mục tiêu tay/cương mức thử. | Dáng chuyển động, mức đàn hồi tai/đuôi và tư thế tiếp xúc khi cưỡi. Giữ nguyên hình đuôi khi nghỉ. | 4–7 ngày |
| 1 | Thân chưa có vùng gameplay hay điểm balo. Tên xương/điểm gắn Tuxedo chưa khớp view hiện tại. Có nguy cơ đòn ở vùng hở tính như giáp che, hoặc cùng món đồ được tính hai lần. | Tạo mapping part → xương/collider, socket → Transform. Giữ khóa đồ cũ qua ánh xạ, kiểm vùng trúng và phạm vi che, nối view/preview. | Lead duyệt ID, ranh giới vùng trúng/che, phạm vi tác động giác quan và vị trí balo ưu tiên. | 2–4 ngày |
| 1 | Chỉ có action nghỉ 1–2 frame. Thế chuẩn, hướng trục và gốc sàn chưa xác minh ở Unity. Clip cũ theo hierarchy khác; gameplay, preview và mốc tiếp xúc phải chạy với bộ clip mới. | Xuất FBX, kiểm Avatar và bind pose, retarget clip mẫu, kiểm gốc/hướng đứng, tiếp đất, vị trí kiếm và nguồn phép. | Duyệt nhịp chạy/quay, phép và tiêu chí giữ dáng sau retarget. Lead chốt cách đưa IK vào graph. | 3–5 ngày |
| 2 | Lưới 103.417 tam giác, nhiều đỉnh tách và lỗi liên kết còn lại; lưới dày ở đầu, chưa có LOD. Mật độ UV mặt cao, ô UV nhiều mảnh và chưa kiểm sau giảm ảnh/nén. | Dựng lại lưới theo hình FBX, xử lý mặt, ngón và khớp, bake lại từ bề mặt được duyệt, tạo LOD và đối chiếu UV, biên, normal. | Họa sĩ duyệt ảnh so và nếp gập. Dáng, tỷ lệ, mặt và bề mặt đã được tác giả duyệt. | 4–7 ngày |
| 2 | Đồ để rời chưa có trọng số. Polo/vest xuyên rõ khi động, ngay cả mẫu chuyển tự động còn kéo nhọn. Vest nhiều mặt và nhiều lớp; vài UV trang phục ưu tiên trải lặp. | Chọn một bộ, sửa fit và trọng số tay/nách/hông/gối, vùng che thân, đường gắn phụ kiện và kiểm cape. | Chọn bộ thử, cách đội hở tai, khe cho đuôi và hướng xếp lớp. | 2–4 ngày |
| 2 | Bản FBX thiếu điều khiển mắt/mí/hàm và biểu cảm. Refined có bảy mẫu nhưng blink còn hở nhẹ, thiếu nhìn và hàm riêng. | Chuyển và kiểm blendshape trên lưới mới, thử mắt, hàm, ria và má mức tối thiểu. | Duyệt biểu cảm, độ kín mí và mức cử động; giữ nguyên mặt ở thế nghỉ. | 2–4 ngày |
| 3 | Thiếu lớp lông thật cho cận cảnh và phản ứng khi ướt, bám sương hoặc sém. Bốn ảnh 4K hiện dùng cả map metallic gần như đen, chấm sáng và ria một phần nằm trong màu. | Tạo mask hướng và dải lông, đấu trạng thái, đóng gói texture, kiểm bóng và mip rồi đo URP. Đối chiếu mảng màu đã duyệt sau bake. | Duyệt mật độ, chiều dài, ria, ướt/bám sương/sém và mức giữ chấm sáng trên mắt. | 3–5 ngày |

## Ba đường triển khai

Mọi phương án giữ đường viền, tỷ lệ, gương mặt, mảng lông và chất bề mặt khô đã duyệt. So trực diện, nghiêng, sau lưng và cận mặt với FBX ngày 02/12 ở cùng camera/đèn. Đuôi trong FBX được giữ trong chuẩn so. Refined cung cấp mẫu sửa cổ chân, tai, mặt và điểm gắn. Phần đuôi đã bỏ trên Refined là giới hạn của mẫu tham chiếu đó.

| Phương án | Làm gì và đánh đổi |
| --- | --- |
| 1. Sửa trên lưới hiện tại | Giữ FBX làm thân thử, dùng body plan/collider/socket, sửa cổ chân và trọng số đuôi, thử lông viền ít dải và một bộ đồ với IK tối thiểu. Có ảnh chuyển động sớm. Lưới và các nếp gập quanh mặt/khớp vẫn giới hạn chất lượng. Khoảng 8–14 ngày cho bản thử thu hẹp. |
| **2. Dựng lại lưới khớp với FBX và bake lại** | **Đề xuất.** Giữ ngoại hình gốc bằng so ảnh trước/sau. Dựng vòng lưới ở khớp và mặt, sửa rig trên cùng tỷ lệ và giữ đuôi. Dùng body plan chung, gắn balo, làm một bộ đồ dùng chung rig, thử lông lai, rig phụ và IK theo các bước trên. Khoảng **20–36 ngày công** cho phạm vi trong bảng, chưa gồm clip cưỡi đầy đủ hoặc gói thoại. |
| 3. Làm lại hệ điều khiển rig trên cùng hình | Sau khi có lưới tái tạo đúng hình, xây bộ điều khiển tay/chân, tai/đuôi, mặt và vải sâu hơn. Giữ body plan và các ID điểm gắn như phương án 2 để trang bị tương thích. Cân nhắc nếu IK và rig đơn giản chưa giữ được cương, tư thế cưỡi hoặc diễn xuất cận mặt. Tốn thêm công kiểm lại clip và bind trang phục. |

**Bản thử đầu tiên** gồm thân đuôi đã sửa, vài vùng cơ thể với collider rõ, balo gắn lưng, một bộ đồ bám rig, lông viền nhẹ và vài clip. Cho Tuxedo đi trên dốc, chạy, nhặt/cầm đồ và vẽ phép. Kiểm vùng mặc giáp và vùng hở bằng cùng loại va chạm. Thử mang balo, chuyển lên ngựa rồi lấy xuống và xác nhận Inventory vẫn theo đúng món. Thử qua nước rồi bước lên đất khô. Thử sương và sém bằng trạng thái có nguồn rõ. Thử Idle, Walk, Run, Jump/Land, Melee, Draw/Cast để đối chiếu dáng và thời điểm phản hồi, rồi kiểm tiếp khi có clip cưỡi và tương tác. Hiệu ứng xuất phép theo thời điểm gameplay quyết định. [Danh sách clip Tuxedo](../README.md)

**Cần tác giả và Lead chốt** bộ đồ thử, khoảng cách camera gần nhất và thiết bị mục tiêu, mức dễ thấy của lông khô/ướt/bám sương/sém, biên độ chuyển động phụ, cùng phạm vi body plan và thời điểm thử IK cưỡi. Chuẩn ngoại hình hiện tại đã được duyệt.

Đã kiểm bằng Blender 5.2.1 LTS cục bộ trên bản sao. Các hình mới dùng màu chẩn đoán vùng cơ thể và thử dải lông trên ảnh cận cảnh. Unity Avatar, chuyển clip, IK/vải, hiệu ứng môi trường trên thân, shader URP và hiệu năng runtime chưa kiểm trong Unity.
