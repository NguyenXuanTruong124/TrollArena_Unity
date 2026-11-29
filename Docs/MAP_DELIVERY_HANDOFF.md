# Troll Arena — Original Maps Final Spawn & Hazard Handoff

## Branch & Baseline
- **Delivery Branch:** `delivery/final-maps-clean` (branched cleanly from `262f5d0f8dfac8b8b1937b89b7ddb418e297c710`)
- **Unity Version:** `6000.3.23f1` (URP `17.3.0`)
- **Authoritative Original Scenes (Source of Truth):**
  - **Winter:** `Assets/Scenes/Map_Winter_VNext_Pass2C_FinalHandoff_2026_11_21.unity`
  - **Fire:** `Assets/TrollArena/Maps/Fire/Scenes/Map_Fire_V01_GiftSpawns_FinalHandoff_2026_11_21.unity`

---

## 1. Preserved Original Visual Appearance
Both maps use their **original completed Unity scenes** directly—no custom map environment manager, no extra directional lights, and no changes to shared global URP settings (`Assets/Settings/PC_RPAsset.asset` is untouched):
- **Winter Scene:** Preserves original hierarchy, `P2C_SkyFinal_NightSky` skybox, `AmbientMode.Trilight`, Linear Fog, and `VNext_ChristmasNight_VolumeProfile.asset`.
  - Fixed missing texture GUID on `Assets/Art/WinterVNext_ChristmasNight/Materials/VNext2A_M_Lake_Ice_Night.mat` (mapped to the project's Arctic Slab ice texture/normal map) so the 15 lake ice platforms render as blue-white ice instead of pink.
- **Fire Scene:** Preserves original volcanic hierarchy, `Skybox_1`, `AmbientMode.Flat`, `ExponentialSquared` Fog, molten lava plane, knight statue, and `URP_Profile.asset`.
- **Camera Note:** Ensure the gameplay camera has `UniversalAdditionalCameraData.renderPostProcessing = true` so each scene's existing `Global Volume` renders faithfully.

---

## 2. Authoritative Player Spawns, Gift Anchors & Hazard Respawn Zones

### Winter Map (`Map_Winter_VNext_Pass2C_FinalHandoff_2026_11_21.unity`)
- **4 Player Spawns** (`_GAMEPLAY/MapRedesign/PlayerSpawns/PlayerSpawnRegion/Spawn_P1..P4`):
  - `Spawn_P1`: `(-2.00, 0.46, -15.00)`
  - `Spawn_P2`: `(2.00, 0.46, -15.00)`
  - `Spawn_P3`: `(-2.00, 0.34, -18.00)`
  - `Spawn_P4`: `(2.00, 0.34, -18.00)`
- **16 Gift Anchors** (`GiftDistribution`): `10` Common, `5` Valuable, `1` Special
  - Special Gift: **`GS_LAKE_SPECIAL_01` at `(18.860, -0.090, 65.000)`** on mid-lake `Ice_Platform_06` (cave remains intentionally sealed).
- **Void / Lake Fall Respawn Zones** (`TrollArena.Shared.Player.FallRespawnZone`):
  - `Lake_Fall_Reset_Trigger` -> `respawnPoint = Spawn_P1`
  - `World_OutOfBounds_Trigger` -> `respawnPoint = Spawn_P1`

### Fire Map (`Map_Fire_V01_GiftSpawns_FinalHandoff_2026_11_21.unity`)
- **4 Player Spawns** (`_GAMEPLAY/PlayerSpawns/PlayerSpawn_01..04`):
  - `PlayerSpawn_01`: `(95.00, 14.765, 5.00)`
  - `PlayerSpawn_02`: `(99.00, 14.365, 33.00)`
  - `PlayerSpawn_03`: `(127.00, 14.365, -19.00)`
  - `PlayerSpawn_04`: `(151.00, 14.765, -27.00)`
- **13 Gift Anchors** (`GiftDistribution`): `8` Common, `4` Valuable, `1` Special
  - Special Gift: **`GS_FIRE_SPECIAL_01` at `(130.812, 17.571, 11.542)`** (associated with `Demonstration/ChestBig_001` + `Lid_002`).
  - **1 Relocation Applied:** `GS_FIRE_RISK_V_01` moved from `(132.000, 22.899, 24.000)` on decorative/unreachable `PedestalBig_001` (`+5.27m` vertical drop under the knight statue) to **`(119.000, 17.633, 20.000)`** on the playable west wing of `PlatformStar_001`.
- **Lava / Void Fall Respawn Zones** (`_GAMEPLAY/Hazards/`, `TrollArena.Shared.Player.FallRespawnZone`):
  - `Lava_Hazard_Trigger` (top at `y = 11.2`, covers full lava visual bounds `260x6x260`) -> `respawnPoint = PlayerSpawn_01`
  - `World_OutOfBounds_Trigger` (`y = -15`, `900x20x900`) -> `respawnPoint = PlayerSpawn_01`

---

## 3. Remaining Server-Side Dependencies (Multiplayer Developer)
This handoff delivers original-scene assets, spawn markers, Gift anchors, and map-level `FallRespawnZone` trigger markers only. Authoritative multiplayer behavior remains the multiplayer developer's responsibility in `TrollArena_GameServer`:
1. **Map Selection & Scene/Map Loading:** Sync `MapId` (`Winter = 1`, `Fire/Arena = 2`) and load/activate the matching map without adding extra directional lights.
2. **Authoritative Spawns & Gift Anchors:** Mirror the 4+4 player spawns and 16+13 Gift anchors (including relocated `GS_FIRE_RISK_V_01` at `(119.000, 17.633, 20.000)`) on the Dedicated Server.
3. **Authoritative Fall-to-Respawn Logic:** Detect player overlap with `FallRespawnZone` triggers (`Lake_Fall_Reset_Trigger`, `Lava_Hazard_Trigger`, `World_OutOfBounds_Trigger`), teleport the player to a safe spawn/respawn point, reset vertical velocity, and handle any carried Gift drop/return rules.
4. **Santa Base / Scoring & Match Logic:** Wire Fire Map scoring/deposit zones and match flow server-side.
