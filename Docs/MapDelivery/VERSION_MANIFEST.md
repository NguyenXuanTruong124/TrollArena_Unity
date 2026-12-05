# Troll Arena — Handoff Version Manifest

## Authoritative Release Metadata
- **Repository:** `https://github.com/NguyenXuanTruong124/TrollArena_Unity`
- **Authoritative Branch:** `develop`
- **Merge Commit SHA:** `2c7cca30ef453964503e4e6f166fb2c8ecf9973a`
- **Parent Commits:**
  - `93f4e644d20639d229459c1d42f229609e3a19a6` (previous `origin/develop`)
  - `43cb1c47ca6d192c169b186a75463a614ee8a08a` (`origin/2map` — historical preparation branch)
- **Historical Branch References (Not Current Source of Truth):**
  - `2map` (`43cb1c47ca6d192c169b186a75463a614ee8a08a`)
  - `delivery/final-maps-clean` (`0a92547c9861bd90a08e393dff9275523b7d9c0d`)
- **Engine / Pipeline:** Unity `6000.3.23f1`, URP `17.3.0`
- **Package Date:** `2026-11-23`

---

## Included Files in `TrollArena_Map_Delivery.zip`
| File / Folder | Purpose |
|---|---|
| `README_START_HERE.md` | Vietnamese-first overview, quick start, completed work, and developer next steps |
| `MAP_SCENE_PATHS.md` | Authoritative Unity scene paths, GitHub blob links, and scene hierarchy |
| `VERSION_MANIFEST.md` | Git source-of-truth commit metadata and package manifest |
| `DEV_HANDOFF.md` | Technical integration guide & remaining server-side responsibilities |
| `MAP_QA_REPORT.md` | Source-vs-destination verification matrix (`PASS / FAIL / NOT VERIFIED`) |
| `GIT_CHANGES.txt` | Exact Git diff and 11-file summary for merge commit `2c7cca3` on `develop` |
| `SPAWN_COORDINATES.csv` | Exported coordinates (`8` PlayerSpawns, `29` GiftSpawns, `4` Hazards, `2` SafeRespawns) |
| `Screenshots/Winter/` | 5 annotated `1920×1080` Unity screenshots of the original Winter scene |
| `Screenshots/Fire/` | 5 annotated `1920×1080` Unity screenshots of the original Fire scene |

---

## Validation Status Summary
- **Unity `6000.3.23f1` Merge Validation on `develop` (`2c7cca3`):** `PASS` (`0` compile errors, `0` missing materials/scripts, `0` GUID conflicts)
- **Winter & Fire Spawns / Gift Anchors:** `PASS` (`8/8` Player Spawns, `29/29` Gift Anchors, `GS_FIRE_RISK_V_01` at `(119.000, 17.633, 20.000)`)
- **Local Offline Fall/Lava Respawn Tests:** `PASS` (`2/2` Winter, `4/4` Fire — offline only)
- **Multiplayer / Dedicated Server Respawn & Match Flow:** `NOT VERIFIED` (pending developer integration and server-side testing)
