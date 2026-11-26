# Troll Arena — Authoritative Map Scene Paths & Hierarchy

## Git Source of Truth
- **Repository:** https://github.com/NguyenXuanTruong124/TrollArena_Unity
- **Authoritative Branch:** `develop`
- **Merge Commit SHA:** `2c7cca30ef453964503e4e6f166fb2c8ecf9973a`
- **Unity Version:** `6000.3.23f1` (URP `17.3.0`)

> All map scenes, meshes, textures, materials, lighting profiles, and `.meta` files live in the Git repository on `develop`. Pull `develop` and open the scenes in Unity `6000.3.23f1`; do **not** treat this documentation ZIP as a standalone Unity package.

---

## 1. Winter Map (Approved Original Nighttime Scene)
- **Relative Unity Path:**
  `Assets/Scenes/Map_Winter_VNext_Pass2C_FinalHandoff_2026_11_21.unity`
- **GitHub Blob Link (`develop`):**
  https://github.com/NguyenXuanTruong124/TrollArena_Unity/blob/develop/Assets/Scenes/Map_Winter_VNext_Pass2C_FinalHandoff_2026_11_21.unity
- **Key Scene Hierarchy:**
  - **Player Spawns (`4`):** `_GAMEPLAY/MapRedesign/PlayerSpawns/PlayerSpawnRegion/Spawn_P1..P4`
  - **Gift Spawn Anchors (`16`):** `GiftDistribution/GS_*` (`10` Common, `5` Valuable, `1` Special `GS_LAKE_SPECIAL_01` at `(18.860, -0.090, 65.000)`)
  - **Hazard Triggers (`FallRespawnZone`):** `Lake_Fall_Reset_Trigger`, `World_OutOfBounds_Trigger` (both `respawnPoint = Spawn_P1`)
  - **Repaired Material:** `Assets/Art/WinterVNext_ChristmasNight/Materials/VNext2A_M_Lake_Ice_Night.mat`

---

## 2. Fire Map (Approved Original Volcanic Scene)
- **Relative Unity Path:**
  `Assets/TrollArena/Maps/Fire/Scenes/Map_Fire_V01_GiftSpawns_FinalHandoff_2026_11_21.unity`
- **GitHub Blob Link (`develop`):**
  https://github.com/NguyenXuanTruong124/TrollArena_Unity/blob/develop/Assets/TrollArena/Maps/Fire/Scenes/Map_Fire_V01_GiftSpawns_FinalHandoff_2026_11_21.unity
- **Key Scene Hierarchy:**
  - **Player Spawns (`4`):** `_GAMEPLAY/PlayerSpawns/PlayerSpawn_01..04`
  - **Gift Spawn Anchors (`13`):** `GiftDistribution/GS_*` (`8` Common, `4` Valuable incl. relocated `GS_FIRE_RISK_V_01` at `(119.000, 17.633, 20.000)`, `1` Special `GS_FIRE_SPECIAL_01` at `(130.812, 17.571, 11.542)`)
  - **Hazard Triggers (`FallRespawnZone`):** `_GAMEPLAY/Hazards/Lava_Hazard_Trigger`, `_GAMEPLAY/Hazards/World_OutOfBounds_Trigger` (both `respawnPoint = PlayerSpawn_01`)

---

## 3. Important Integration Notes
- Neither scene contains a pre-placed Reiny player instance (Reiny is spawned dynamically by multiplayer/gameplay code).
- `Assets/_TrollArena/Scenes/GamePlay/GamePlay.unity` and existing gameplay map prefabs (`Winter_Map.prefab`, `Fire_Map.prefab`) were preserved untouched from `develop` during the merge and do **not** automatically load these two newly delivered final scenes until wired by the multiplayer developer.
