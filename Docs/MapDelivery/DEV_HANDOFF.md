# Troll Arena — Final Map Delivery Handoff (Developer Guide)

## Authoritative Git Location (Source of Truth)
- **Repository:** https://github.com/NguyenXuanTruong124/TrollArena_Unity
- **Authoritative Branch:** `develop`
- **Merge Commit:** `2c7cca30ef453964503e4e6f166fb2c8ecf9973a`
- **Unity Version:** `6000.3.23f1` (URP `17.3.0`)
- *(Historical preparation branches — not current source of truth: `2map` @ `43cb1c4`, `delivery/final-maps-clean` @ `0a92547`)*

### Authoritative Original Scenes (in Git on `develop`)
- **Winter:** `Assets/Scenes/Map_Winter_VNext_Pass2C_FinalHandoff_2026_11_21.unity`
  - https://github.com/NguyenXuanTruong124/TrollArena_Unity/blob/develop/Assets/Scenes/Map_Winter_VNext_Pass2C_FinalHandoff_2026_11_21.unity
- **Fire:** `Assets/TrollArena/Maps/Fire/Scenes/Map_Fire_V01_GiftSpawns_FinalHandoff_2026_11_21.unity`
  - https://github.com/NguyenXuanTruong124/TrollArena_Unity/blob/develop/Assets/TrollArena/Maps/Fire/Scenes/Map_Fire_V01_GiftSpawns_FinalHandoff_2026_11_21.unity

> **Note:** This handoff ZIP contains verification screenshots, exact coordinates (`SPAWN_COORDINATES.csv`), and QA/handoff documentation only. It is **not** a standalone Unity project; all authoritative map scenes and Unity dependencies are already merged into `develop`.

---

## Summary of Completed Level-Design Work
1. **Preserved both original map appearances:** Kept the original completed Winter nighttime and Fire volcanic scenes directly (skybox, fog, lighting, post-processing volumes, and shared URP settings untouched; repaired missing texture GUID on Winter `VNext2A_M_Lake_Ice_Night.mat` to eliminate pink lake ice).
2. **Validated all player and Gift spawns:** Verified `8/8` player spawns (`4` Winter + `4` Fire) and `29/29` Gift anchors (`16` Winter + `13` Fire) with Reiny's real `CharacterController` + `PlayerMovementSimulation` and BFS reachability.
3. **Relocated `GS_FIRE_RISK_V_01`:** Moved solely `GS_FIRE_RISK_V_01` from unreachable decorative statue plinth `PedestalBig_001 (132.000, 22.899, 24.000)` to playable `PlatformStar_001 (119.000, 17.633, 20.000)`.
4. **Configured Winter void/lake hazard markers:** Wired `TrollArena.Shared.Player.FallRespawnZone` (`respawnPoint = Spawn_P1`) onto `Lake_Fall_Reset_Trigger` and `World_OutOfBounds_Trigger`.
5. **Configured Fire lava/void hazard markers:** Added `_GAMEPLAY/PlayerSpawns/PlayerSpawn_01..04` and `_GAMEPLAY/Hazards/Lava_Hazard_Trigger` (`y <= 11.2`, `260×6×260`) + `World_OutOfBounds_Trigger` (`y = -15`, `900×20×900`) wired with `FallRespawnZone` (`respawnPoint = PlayerSpawn_01`).
6. **Verified local offline fall recovery:** Confirmed `2/2` Winter lake/outer-void falls and `4/4` Fire west/south/east/north lava falls trigger detection, safe respawn, velocity reset, and post-respawn movement (`0` exceptions). *Note: This is offline local verification only, not multiplayer production verification.*
7. **Merged cleanly into `develop` (`2c7cca3`):** Preserved `GamePlay.unity`, existing gameplay map prefabs, networking, UI, and packages untouched with `0` new Unity compile/asset errors.

---

## Remaining Developer Responsibilities (Multiplayer / Gameplay)
1. **Integrate Final Scenes/Assets into Gameplay Flow:** `GamePlay.unity` and existing gameplay map prefabs (`Winter_Map.prefab`, `Fire_Map.prefab`) were preserved from `develop` during merge and do not automatically load these newly delivered final scenes. Wire them into the active map-loading flow while preserving original lighting and post-processing (`UniversalAdditionalCameraData.renderPostProcessing = true`, no extra directional lights).
2. **Dynamic Player Spawning (Reiny):** The map scenes intentionally do **not** contain pre-placed Reiny instances; spawn Reiny dynamically using the `8` `PlayerSpawn` points in `SPAWN_COORDINATES.csv`.
3. **Authoritative Gift Spawning:** Mirror all `29` `GiftSpawn` coordinates from `SPAWN_COORDINATES.csv` (including relocated `GS_FIRE_RISK_V_01` at `(119.000, 17.633, 20.000)`) in authoritative gameplay/server data (`TrollArena_GameServer`).
4. **Server-Authoritative Fall / Lava Respawn:** Detect player overlap with the map `FallRespawnZone` triggers (`Lake_Fall_Reset_Trigger`, `Lava_Hazard_Trigger`, `World_OutOfBounds_Trigger`), teleport the player to a safe spawn point, and reset vertical velocity server-side.
5. **Gift Inventory, Drop, Scoring & Match Flow:** Handle Gift carry/drop behavior on hazard fall, Fire Map `SantaBase` / scoring delivery, and FFA/2v2 match rules.
6. **Multiplayer Testing:** Run end-to-end Dedicated Server multiplayer validation separately.
