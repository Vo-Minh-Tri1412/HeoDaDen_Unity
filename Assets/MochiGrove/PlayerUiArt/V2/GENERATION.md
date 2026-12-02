# A2b · Nhật ký tạo tranh và prompt

Lượt 02/12/2026 dùng Adobe Firefly qua `mcp__codex_apps__adobe_image_generate`. Cả ba lần gọi trả về HTTP 400 với thông báo “We couldn't connect your account. Please try again.” Công cụ không trả ảnh hay mã job. Trang Firefly hiển thị nút **Sign in** trong phiên kiểm tra Playwright. Số ảnh đã tạo hoặc thay thế trong lượt này là **0/34**.

Art direction lấy từ brief A2/A2b, `STYLE.md`, ghi chú nhân vật và ảnh tham chiếu của tác giả. Các ảnh tham chiếu được xem tại máy. Chúng không được tải lên Adobe. Tên đích theo A2b, gồm `main_menu_keyart.png`, `loading_outer_wall.png` và hậu tố `_turnaround.png`.

## Prompt đã gửi

### `Screens/loading_central_plains.png`

```text
Original wide fantasy RPG loading-screen landscape painting, Central Plains. Low eye-level view along a gently curving ochre dirt track through vivid green grassland, sunlit seed heads and pale exposed stone in the foreground; then rolling pastures and a few broadleaf groves; then a pale blue layered escarpment. Cobalt sky with a few luminous cumulus clouds. Clear directional early afternoon sun, coloured blue-green shadows retaining detail, realistic rock, soil and foliage painted with controlled broad and fine strokes. A continuous, believable landscape with natural rock-to-grass transitions, three clear planes of depth, and a quiet low-detail lower edge reserved for separate UI. Wide 16:9 framing, full bleed. No writing, logo, watermark, border, people or UI.
```

`negativePrompt`

```text
lettering, captions, signatures, split panels, heavy fog, black shadows, cartoon, game screenshot, excessive bloom
```

Lần 1 dùng `size=2688x1536`. Lần 2 dùng `aspectRatio=16:9` và `resolutionLevel=2.4MP`. Cả hai dùng `n=1`, `promptReasoner=quality` và yêu cầu PNG.

### `Screens/loading_outer_wall.png`

```text
Original 16:9 realistic-painterly fantasy RPG loading art of the Kingdom of Light outer wall in clear daytime. A road approaches a pale sandstone gate slightly right of center, its carved stone and restrained bronze fittings lit by directional sun. Grass verge and worn paving in the foreground, gentle arc of the green outer ring and pale masonry in the middle distance, layered rooftops against a vivid blue sky beyond. A few restrained lavender inlays catch light, with cool sky bounce in the shadows. Quiet detail along the bottom for separate game UI. Full bleed. No text, logos, watermarks, signage, visible UI, or modern technology.
```

Lần 3 chỉ gửi `aspectRatio=16:9` và prompt.

## Prompt đã soạn, chưa gửi

### Hai tranh màn hình còn lại

| Đường dẫn | Prompt |
| --- | --- |
| `Screens/main_menu_keyart.png` | Original wide 16:9 main menu key art for a realistic-painterly fantasy RPG. From a bright snow plateau, icy rock and drifted snow in the foreground open down into a green plain and blue layers of distant hills. Show an immense, heavy-bodied quadruped Titan with a low head and cool blue dorsal ridge silhouetted on the distant plateau skyline. A small agile black-and-white tuxedo cat merchant standing upright in a short travel jacket and canvas pack is beside a saddled bay horse in the lower right. Both face the valley. Keep the left third quiet for menu overlays. Crisp sunlit snow texture, cobalt sky, blue-violet shadows with readable detail, warm sunlight on the grass. Full bleed, no text, watermark, logo or baked UI. |
| `Screens/loading_snowfield_dusk.png` | Original wide 16:9 fantasy RPG loading landscape, realistic-painterly. A wind-cut northern snowfield at bright dusk. Distinct rippled snow and exposed rock at the near edge, softly sculpted drifts and sparse dark conifers in the midground, layered ice ridges in the distance. A bright peach-pink horizon below a clear violet-blue sky. Warm late light kisses ridge tops while clear purple-blue bounce preserves snow texture in the shade. Leave a quiet lower edge for UI. Full bleed, no people, text, watermark, logo or baked UI. |

### Mười sheet nhân vật

Ghép prompt chung sau với đúng một mô tả nhân vật trong bảng. Lưu ở `SourceArt/Concepts/Characters/`.

```text
Original fantasy RPG 3D modeling turnaround, widescreen. Realistic-painterly depiction of plausible fur, cloth, leather and metal under soft clear studio light on a uniform light warm gray background. Across the upper three quarters show exactly three full-body orthographic views of the same subject at identical scale, from left to right straight front, exact left profile, straight back. Neutral pose, same ground baseline, generous gutters, all extremities and gear inside the frame. Match proportions, fur, tail root, clothing seams and attachment points between views. Two clearly smaller gesture studies below, visually separate. Show bipedal anthropomorphic cats for people, natural anatomy for animals. No frames, letters, labels, logos, watermarks or handwriting.
```

| File | Mô tả ghép |
| --- | --- |
| `tuxedo_turnaround.png` | Tuxedo, a lean, agile adult merchant cat. Sleek black fur, connected white muzzle and white bib, long black tail visible from its root. Short sand-brown woven merchant jacket, a muted steel-blue underlayer, practical trousers, separate canvas backpack and harness with visible attachments. Gesture studies: light-footed step and a calculating over-the-shoulder glance while bargaining. |
| `tabby_turnaround.png` | Tabby, an adult female tabby mage from a northern magic village, poised and disciplined. Warm-gray tabby stripes continuous over forehead, both cheeks and ringed tail. Layers of cold-blue wool, pale lining at collar, fitted wrist guards and small brass fastenings. Gesture studies: balanced stance drawing one controlled spell stroke and a focused expression while reading a track. |
| `kingdom_scout_turnaround.png` | Kingdom of Light scout, lean short-haired adult tawny cat with a clear pointed ear silhouette. Fitted blue-gray woven tunic under light brushed blue-steel plates limited to shoulder and forearm, flat document pouches, practical boots. No bulky armor. Gesture studies: bending to inspect tracks and standing to check the horizon. |
| `kingdom_senior_turnaround.png` | Kingdom of Light senior soldier, adult ash-furred cat with a broader shoulder line. The same blue-gray woven tunic and light brushed blue-steel arm and shoulder plates as the scout, distinguished by restrained ivory trim, bronze pins and one small abstract gold rank device, without lettering. Gesture studies: giving a palm-up halt signal and surveying a gate approach. |
| `civilian_merchant_turnaround.png` | Civilian merchant, adult cream-and-brown piebald cat, clean folded-collar shirt, tidy apron with an indigo accent and a soft cloth purse. Keep the three neutral views free of hand-held props. Gesture studies: inviting a customer to inspect goods and checking a sample next to a small merchandise bag. |
| `civilian_farmer_turnaround.png` | Civilian farmer, sturdy adult russet cat, rolled sleeves, coarse natural flax shirt, strong field trousers and work shoes. Hands and knees readable. Gesture studies: lifting a woven produce basket and looking up from a field row. |
| `civilian_researcher_turnaround.png` | Civilian researcher, slender adult smoke-gray cat. Hip-length parchment-tan coat with ink-blue accents, small buttons and a fitted notebook pocket. Gesture studies: writing a field observation and turning a page. |
| `riding_horse_turnaround.png` | Natural four-legged bay riding horse with credible equine skeletal proportions, black mane and tail. Detailed but simple leather saddle over a blue wool saddle blanket, visible girth and separate symmetrical canvas saddlebags with legible attachment straps. Gesture studies: slow walk under load and turning the head at a sound. |
| `the_blue_turnaround.png` | The Blue, a 12–18 metre Titan concept. A massive, low-headed quadruped with broad load-bearing feet and a cool blue dorsal ridge, slate hide with realistic surface detail, strong animal rather than humanoid anatomy. Keep a tiny black-and-white upright merchant cat silhouette at the far margin for scale. Gesture studies: quarters lowered to sniff a track and protective body curved around its egg. |
| `small_forager_turnaround.png` | A small four-legged foraging animal concept, ground-snuffling blunt muzzle, thick tawny-gray fur along its back, short cupped ears and a dark-tipped tapering tail. Natural stance with distinct front and rear anatomy. Gesture studies: snout down rooting and head raised in alert. |

Hình dáng Titan, loài kiếm ăn và các chi tiết trang phục trong bảng tiếp tục là đề xuất chờ duyệt. Thử The Blue, Tuxedo và ngựa trước để so silhouette với key art.

### Hai mươi icon

Ghép prompt chung với đúng một mô tả trong bảng. Riêng icon gió, thay mã xanh lá trong prompt chung bằng mã hồng tím ở dòng tương ứng. Tên đích giữ nguyên dưới `Icons/`.

```text
One centered painted icon for a modern northern-frontier fantasy RPG, square, single clean silhouette filling around 80 percent of the canvas with equivalent opposite margins. Three-quarter view for physical items, straight-on for element symbols. Clear form at 48 pixels, painterly texture limited to important materials, soft upper-left key, navy contour #172B45 with readable midtones. Parchment ivory #FFF5DE, blue steel #294462, ice #85C8E4, bronze #C18B46 and muted gold #FFD688 as appropriate to the object. Exactly flat pure #00FF00 chroma key extending edge to edge. No green spill, bevel tile, backdrop, cast shadow, reflection, scenery, frame, lettering, watermark, logo or detached particles.
```

| File | Mô tả ghép |
| --- | --- |
| `item_travel_ration.png` | Low squat rectangular ration bundle, folded ivory paper over a russet food packet, crossed broad twine tie, no label. |
| `item_water_flask.png` | Round blue-steel canteen, small golden-brown stopper and diagonal canvas strap. Keep the neck and strap readable. |
| `item_field_coat.png` | Blue-wool field coat front, broad ivory shearling collar, short sleeves in silhouette and a simple fastener. |
| `item_wool_cap.png` | Soft lilac rib-knit cap with an ivory turned-up hem and compact top nub. |
| `item_training_blade.png` | Compact blunt ash-wood practice sword angled lower left to upper right, wrapped dark handle and bronze-colored guard. |
| `item_insight_shard.png` | Single upright violet crystal with a broad glowing ivory facet inside the crystal silhouette, deep plum base. |
| `item_frost_shard.png` | Ice-blue crystal cluster with one tall sharp shard and a small twin attached low, frosted light edges and dark blue base. |
| `item_raw_meat.png` | Rose-coral uncooked cut of meat angled in three-quarter view, ivory fat rim, soft sheen and minimal pale marbling. |
| `item_cooked_meat.png` | Amber-brown cooked cut of meat with broad diagonal grill marks and a warm buttery edge. No red center. |
| `item_beast_hide.png` | Tanned golden-brown pelt laid flat, irregular four-lobed outline, a few wide texture strokes and pale edges. |
| `item_titan_egg.png` | One upright pale ice-cyan egg with flowing blue speckled shell pigment, broad ovoid silhouette and no nest or cracks. |
| `item_boiled_water.png` | Small bronze camping cup with distinct side handle and clean blue water surface, two thick painterly ivory steam curls. Use opaque stylized steam edges for clean keying. |
| `item_backpack.png` | Tan rectangular canvas expedition backpack, top loop, simple broad front flap with two straps, ink-blue edge shadows. |
| `element_fire.png` | Compact coral-amber flame with three bold tongues and a warm ivory core, opaque painted shape. |
| `element_ice.png` | Broad six-branched ice crystal snowflake, frosted blue-white facets with navy edges. |
| `element_water.png` | Single saturated blue water drop with a bright solid highlight and a broad curved blue base, no spray. |
| `element_earth.png` | Interlocking trio of ochre stone peaks sharing one broad base, clearly cut bright tan and deep umber facets. |
| `element_wind.png` | Three bold sweeping pale mint ribbons of wind curling to one side, solid painted edges. Use a flat #FF00FF chroma key instead of green so the mint edges survive. |
| `element_light.png` | Warm ivory sun disk with eight short golden rays, a broad high-contrast radial silhouette and no halo. |
| `element_shadow.png` | Thin dark-violet edge around a broad lilac crescent cradling an ink-purple inner disk, restrained highlights. |

## Kiểm tra trước khi thay file

- Tranh dùng crop 16:9 và xuất PNG `1920×1080` bằng cách giữ tỉ lệ. Xem lại vùng đặt UI sau crop.
- Sheet cần đủ ba góc toàn thân, đúng hướng, đồng tỷ lệ, khớp lông, khớp gắn đồ và không cắt chân, tai hoặc đuôi. Hai pose nhỏ phải tách khỏi ba góc chính.
- Tách nền cho icon bằng alpha, khử màu nền bám biên, căn giữa rồi xuất RGBA `256×256`. Xem trên nền ngà và xanh thép ở 48 px để phát hiện viền màu và các cặp icon khó phân biệt. Giữ sprite hiện hành nếu kết quả mới chưa qua kiểm tra.
- Ghi phương pháp, kích thước và đường dẫn cho PNG đã có thực tế vào `manifest.json`. Cập nhật nhật ký bằng prompt, thông số và phương pháp hậu kỳ đã dùng cho từng kết quả.
