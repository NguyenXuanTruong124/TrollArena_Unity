# TROLL ARENA — HƯỚNG DẪN BÀN GIAO MAP CHO DEVELOPER (START HERE)

> **Lưu ý quan trọng:** Gói tài liệu này (`TrollArena_Map_Delivery`) chỉ chứa tài liệu bàn giao, ảnh chụp chú thích vị trí spawn/hazard và file tọa độ CSV. **Toàn bộ scene map gốc và tài nguyên Unity đã nằm sẵn trong Git repository trên nhánh `develop`** — không sao chép một phần thư mục `Assets/` vào file ZIP này.

---

## 1. Thông Tin Nguồn Chính Thức (Source of Truth)
- **Repository:** https://github.com/NguyenXuanTruong124/TrollArena_Unity
- **Nhánh chính thức (Current Source of Truth):** `develop`
- **Merge Commit:** `2c7cca30ef453964503e4e6f166fb2c8ecf9973a`
- **Phiên bản Unity:** `6000.3.23f1` (URP `17.3.0`)
- *(Lịch sử tham khảo — không còn là nhánh làm việc chính: `2map` tại `43cb1c4`, `delivery/final-maps-clean` tại `0a92547`)*

---

## 2. Đường Dẫn 2 Scene Map Đã Hoàn Thiện
- **Winter Map (Nighttime Christmas):**
  - Unity path: `Assets/Scenes/Map_Winter_VNext_Pass2C_FinalHandoff_2026_11_21.unity`
  - GitHub: https://github.com/NguyenXuanTruong124/TrollArena_Unity/blob/develop/Assets/Scenes/Map_Winter_VNext_Pass2C_FinalHandoff_2026_11_21.unity
- **Fire Map (Volcanic / Lava):**
  - Unity path: `Assets/TrollArena/Maps/Fire/Scenes/Map_Fire_V01_GiftSpawns_FinalHandoff_2026_11_21.unity`
  - GitHub: https://github.com/NguyenXuanTruong124/TrollArena_Unity/blob/develop/Assets/TrollArena/Maps/Fire/Scenes/Map_Fire_V01_GiftSpawns_FinalHandoff_2026_11_21.unity

Xem chi tiết hierarchy bên trong từng scene tại [MAP_SCENE_PATHS.md](MAP_SCENE_PATHS.md).

---

## 3. Cách Mở Nhanh 2 Map Trong Unity
1. Clone hoặc pull mới nhất nhánh `develop` từ `TrollArena_Unity`:
   ```bash
   git fetch origin develop
   git checkout develop
   git pull origin develop
   ```
2. Mở project bằng **Unity `6000.3.23f1`**.
3. Trong cửa sổ Project, mở trực tiếp một trong 2 scene nêu tại mục 2 (đảm bảo camera có `Render Post Processing = true` để giữ đúng ánh sáng gốc).

---

## 4. Phần Việc Level Design Đã Hoàn Thành
### Winter Map
- Giữ nguyên map Giáng Sinh ban đêm gốc (geometry, skybox `P2C_SkyFinal_NightSky`, `AmbientMode.Trilight`, Linear Fog, post-processing).
- Đã sửa lỗi vật liệu băng hồ (`VNext2A_M_Lake_Ice_Night.mat`) từ hồng sang băng xanh-trắng.
- **4 điểm Player Spawn:** `Spawn_P1..P4`.
- **16 điểm Gift Spawn:** `10` Common, `5` Valuable, `1` Special (`GS_LAKE_SPECIAL_01` tại `(18.860, -0.090, 65.000)` trên `Ice_Platform_06`).
- **Hazard & Safe Respawn:** `Lake_Fall_Reset_Trigger` và `World_OutOfBounds_Trigger` (`FallRespawnZone` → `Spawn_P1`).
- Test rơi xuống hồ/vực offline cục bộ: **PASS (2/2)**.

### Fire Map
- Giữ nguyên map núi lửa/dung nham gốc (geometry, skybox `Skybox_1`, `AmbientMode.Flat`, `ExponentialSquared` Fog, post-processing).
- **4 điểm Player Spawn:** `PlayerSpawn_01..04`.
- **13 điểm Gift Spawn:** `8` Common, `4` Valuable, `1` Special (`GS_FIRE_SPECIAL_01` tại `(130.812, 17.571, 11.542)`).
- **Đã di dời `GS_FIRE_RISK_V_01`:** từ bệ tượng không thể leo lên `PedestalBig_001 (132.000, 22.899, 24.000)` sang cánh tây đi lại được trên `PlatformStar_001 (119.000, 17.633, 20.000)`.
- **Hazard & Safe Respawn:** `Lava_Hazard_Trigger` (`y <= 11.2`, `260×6×260`) và `World_OutOfBounds_Trigger` (`y = -15`, `900×20×900`) (`FallRespawnZone` → `PlayerSpawn_01`).
- Test rơi xuống dung nham 4 hướng offline cục bộ: **PASS (4/4)**.

### Tổng Kết Kiểm Thử Đã Xác Nhận
- **29/29** điểm Gift Spawn hợp lệ và tiếp cận được (`16/16` Winter, `13/13` Fire).
- **8/8** điểm Player Spawn hợp lệ (`4/4` Winter, `4/4` Fire).
- **0** lỗi compile hoặc lỗi asset mới khi kiểm thử merge trên nhánh `develop` bằng Unity `6000.3.23f1`.

---

## 5. Tài Liệu & Ảnh Trong Gói Bàn Giao Này
- [Screenshots/Winter/](Screenshots/Winter/) — 5 ảnh `1920×1080` có chú thích số thứ tự và đường dẫn (Player Spawns, 16 Gift Spawns, cận cảnh `GS_LAKE_SPECIAL_01`, cận cảnh `GS_WEST_C_04`, Hazards & Safe Respawn).
- [Screenshots/Fire/](Screenshots/Fire/) — 5 ảnh `1920×1080` có chú thích số thứ tự và đường dẫn (Player Spawns, 13 Gift Spawns, cận cảnh `GS_FIRE_RISK_V_01` mới vs cũ, cận cảnh `GS_FIRE_SPECIAL_01`, Hazards & Safe Respawn).
- [SPAWN_COORDINATES.csv](SPAWN_COORDINATES.csv) — toàn bộ tọa độ xuất trực tiếp từ Transform thực trong scene (phân loại rõ: `8` `PlayerSpawn`, `29` `GiftSpawn`, `4` `Hazard`, `2` `SafeRespawn` — không gộp nhầm hazard/safe point thành điểm spawn).
- [MAP_SCENE_PATHS.md](MAP_SCENE_PATHS.md) — đường dẫn scene, GitHub blob links và hierarchy chi tiết.
- [DEV_HANDOFF.md](DEV_HANDOFF.md) — hướng dẫn tích hợp kỹ thuật cho multiplayer developer.
- [MAP_QA_REPORT.md](MAP_QA_REPORT.md) — bảng đối chiếu QA (`PASS / FAIL / NOT VERIFIED`).
- [VERSION_MANIFEST.md](VERSION_MANIFEST.md) — metadata phiên bản, commit SHA và danh mục file.
- [GIT_CHANGES.txt](GIT_CHANGES.txt) — danh sách chính xác 11 file đã thay đổi trong merge commit `2c7cca3`.

---

## 6. Lưu Ý Quan Trọng & Hạn Chế Hiện Tại (Developer Cần Biết)
- **Scene map KHÔNG cần đặt sẵn nhân vật Reiny:** Cả 2 scene bàn giao chỉ chứa môi trường, marker spawn và hazard trigger; nhân vật Reiny sẽ được spawn động bởi hệ thống multiplayer/gameplay.
- **`GamePlay.unity` và các prefab map cũ được giữ nguyên khi merge:** Để tránh làm hỏng code gameplay/UI/network đang chạy trên `develop`, quá trình merge đã giữ nguyên `Assets/_TrollArena/Scenes/GamePlay/GamePlay.unity` cùng `Winter_Map.prefab` / `Fire_Map.prefab` hiện có trên `develop`. Do đó **luồng `GamePlay.unity` hiện tại chưa tự động dùng 2 scene final mới** — developer cần chủ động tích hợp 2 scene/asset mới này vào luồng gameplay.
- **Offline respawn PASS ≠ Multiplayer production PASS:** Các bài test rơi vực/dung nham đã PASS là test **offline cục bộ** bằng `CharacterController` + `PlayerMovementSimulation`. Respawn thực tế trên Dedicated Server chưa được kiểm thử và thuộc phạm vi tích hợp của developer.

---

## 7. Công Việc Tiếp Theo Của Multiplayer Developer
1. Tích hợp 2 scene/map final vào luồng gameplay hiện tại (không thêm `Directional Light` phụ, bật `renderPostProcessing = true` trên camera gameplay để giữ nguyên ánh sáng gốc).
2. Spawn nhân vật Reiny theo đúng 8 điểm `PlayerSpawn` trong `SPAWN_COORDINATES.csv`.
3. Đồng bộ 29 tọa độ `GiftSpawn` (bao gồm `GS_FIRE_RISK_V_01` đã dời về `(119.000, 17.633, 20.000)`) lên dữ liệu authoritative của server (`TrollArena_GameServer`).
4. Triển khai cơ chế fall/lava respawn **server-authoritative** dựa trên các trigger `FallRespawnZone` và điểm safe respawn đã đặt sẵn.
5. Xử lý logic nhặt/rơi quà, tính điểm, giao quà (`SantaBase`) và luồng trận đấu (FFA / 2v2).
6. Thực hiện kiểm thử multiplayer thực tế riêng biệt trên Dedicated Server.
