# Reiny — Animation Handoff

**15 animation clips. 30 fps. Generic rig. Root motion OFF on every clip.**

This package is **self-contained**: it carries the Reiny model/rig, its material and base
texture, so the 15 clips bind to a valid Avatar in a brand-new Unity project with nothing
else imported.

| | |
|---|---|
| Authored in | Unity **6000.3.22f1** |
| Rig type | **Generic** (`animationType: 2`) — not Humanoid |
| Frame rate | 30 fps, baked every frame |
| Root motion | **OFF** on all 15 clips (`rootMotionBoneName` empty) |
| Skeleton | 19 deform bones under `ReinyRig/Root` |
| Clip count | **15** (exactly) |

---

## 1. Package layout

```
Assets/Reiny_Production/
├── Character/
│   ├── Reiny_Locomotion.fbx      <- model + skeleton + Avatar  (guid 90793f72bca3afa49aa1edd6208219d2)
│   ├── Reiny_Textured.mat        <- body material
│   └── texture_0.png             <- base colour texture, 4096x4096
├── Animations/
│   ├── Core/        6 clips
│   ├── Gameplay/    6 clips
│   └── Items/       3 clips
└── Documentation/
    └── Reiny_Animation_Handoff.md   <- this file
```

Every clip imports as **Generic** with **Copy From Other Avatar** pointing at
`Character/Reiny_Locomotion.fbx`. That reference is by GUID and the rig ships inside this
package, so it resolves on import with no manual re-assignment.

> `Reiny_Locomotion.fbx` is shipped with **Import Animation OFF**. The model file happens to
> contain its own Idle/Walk/Run/Jump takes; those are disabled so the package yields exactly
> **15** clips and there is no ambiguity about which Idle/Walk/Run/Jump to use. The four you
> want are the dedicated exports in `Animations/Core/`.

---

## 2. The 15 clips

Paths are relative to `Assets/Reiny_Production/Animations/`.

| # | Clip | Path | Duration | Frames | Loop | Root Motion | Purpose | Event frame / time | Recommended next state |
|---|---|---|---|---|---|---|---|---|---|
| 1 | Reiny_Idle | `Core/Reiny_Idle.fbx` | 7.0000 s | 211 | **ON** | OFF | Standing idle, planted look-around | — | — |
| 2 | Reiny_Walk | `Core/Reiny_Walk.fbx` | 0.6000 s | 19 | **ON** | OFF | Walk cycle, authored for 1.8 m/s | — | — |
| 3 | Reiny_Run | `Core/Reiny_Run.fbx` | 0.4667 s | 15 | **ON** | OFF | Run cycle, authored for 4.0 m/s | — | — |
| 4 | Reiny_Jump | `Core/Reiny_Jump.fbx` | 1.0000 s | 31 | OFF | OFF | Jump — **non-loop** | — | Idle / locomotion |
| 5 | Reiny_Pickup | `Core/Reiny_Pickup.anim` | 0.8000 s | 24 | OFF | OFF | Pick an item off the ground, returns to Idle | contact ~ frame 17 (0-based) / 0.567 s | Idle |
| 6 | Reiny_Death | `Core/Reiny_Death.fbx` | 1.1667 s | 36 | OFF | OFF | Death. Distinct from Fall | — | — (terminal) |
| 7 | Reiny_Fall | `Gameplay/Reiny_Fall.fbx` | 1.5333 s | 47 | OFF | OFF | Knockdown. Starts Idle-compatible, ends on Canonical Fallen Pose | — | **Reiny_GetUp** |
| 8 | Reiny_GetUp | `Gameplay/Reiny_GetUp.fbx` | 1.4000 s | 43 | OFF | OFF | Recovery from Canonical Fallen Pose back to Idle | — | Idle |
| 9 | Reiny_HitReaction | `Gameplay/Reiny_HitReaction.fbx` | 0.5000 s | 16 | OFF | OFF | Short generic hit. Starts **and** ends exactly at Idle | — | Idle / Stun / Fall (gameplay's choice) |
| 10 | Reiny_Stun | `Gameplay/Reiny_Stun.fbx` | 2.0000 s | 61 | **ON** | OFF | Standing dizzy/stunned, in place. Hold for any duration | — | Idle |
| 11 | Reiny_PlaceItem | `Gameplay/Reiny_PlaceItem.fbx` | 1.1667 s | 36 | OFF | OFF | Place a held item on the ground (first use: Banana) | **release frame 17 (0-based) / 0.567 s**; usable contact window ~ frames 15-19 | Idle |
| 12 | Reiny_BananaSlip | `Gameplay/Reiny_BananaSlip.fbx` | 1.5333 s | 47 | OFF | OFF | Comedic banana slip. Ends on Canonical Fallen Pose | — | **Reiny_GetUp** |
| 13 | Reiny_ThrowBomb_v2 | `Items/Reiny_ThrowBomb_v2.fbx` | 1.4333 s | 44 | OFF | OFF | Overhand bomb throw | **release frame 18 (0-based) / 0.600 s** | Idle |
| 14 | Reiny_LightningShock | `Items/Reiny_LightningShock.fbx` | 1.0667 s | 33 | OFF | OFF | Hit by electricity. Stays in place, not a knockdown | — | **Idle or Reiny_Stun** |
| 15 | Reiny_MagnetHold_2Hand | `Items/Reiny_MagnetHold_2Hand.fbx` | 1.9667 s | 60 | **ON** | OFF | Two-hand palms-up magnet carry. **Upper body only** | — | blend/mask over Idle & locomotion |

**Loop Time ON:** Idle, Walk, Run, Stun, MagnetHold_2Hand.
**Loop Time OFF:** everything else, Jump included.

Clip durations are `(frames - 1) / 30`; the loop clips are authored end-exclusive, so the
last frame is *not* a duplicate of the first.

---

## 3. Pose contracts (measured on the shipped files)

| Contract | Measured delta |
|---|---|
| `Reiny_Fall` END = `Reiny_GetUp` START | 0.0396 deg, root 1.2e-7 m |
| `Reiny_BananaSlip` END = `Reiny_GetUp` START | 0.0396 deg, root 6e-8 m |
| `Reiny_GetUp` END = Idle | 0.0396 deg |
| `Reiny_HitReaction` START / END = Idle | 0.0396 deg |
| `Reiny_LightningShock` END = Idle = `Reiny_Stun` START | 0.0396 deg |
| `Reiny_Stun` loop closure | 0.0396 deg |
| `Reiny_MagnetHold_2Hand` loop closure | 0.0396 deg |
| `Reiny_Idle` / `Walk` / `Run` loop closure | 0.0396 deg |

0.0396 deg is the FBX float32 quantization floor — it is the same value on every pair,
including untouched reference clips, so these poses are **identical**, not merely close.

**Canonical Fallen Pose** — one shared pose used by three clips: the last frame of
`Reiny_Fall`, the last frame of `Reiny_BananaSlip`, and the first frame of `Reiny_GetUp`.
`Fall -> GetUp` and `BananaSlip -> GetUp` need **no blend time** to avoid a pop.

`Reiny_Death` ends deliberately far from the Canonical Fallen Pose
(102.3 deg / 558 mm apart) so a knockdown never reads as a death.

`Reiny_MagnetHold_2Hand` is **upper-body only**: `Root` and both legs are **0.000 deg** from
Idle across the whole clip, so it masks or blends over Idle and locomotion without fighting
them. Use an upper-body Avatar Mask or an additive/override layer.

---

## 4. Material / render pipeline

`Character/Reiny_Textured.mat` is a **URP Lit** material
(shader `Universal Render Pipeline/Lit`, from `com.unity.render-pipelines.universal`),
authored against URP **17.3.0**. `_BaseMap` and `_MainTex` both point at
`Character/texture_0.png`.

What to expect in your project:

- **URP project** — imports and renders as-is. Nothing to do.
- **Built-in Render Pipeline project** — the URP Lit shader is not present, so the material
  shows as **missing shader (magenta)**. Fix: select `Reiny_Textured`, set its shader to
  **Standard**, and assign `texture_0.png` to **Albedo**. One click, no re-authoring.
- **HDRP project** — same situation; set the shader to **HDRP/Lit** and assign
  `texture_0.png` to **Base Map**.

The material may also log a *missing MonoBehaviour script* warning in a non-URP project.
That is a URP `AssetVersion` bookkeeping object Unity attaches to URP materials; it is
harmless and disappears once you switch the shader.

The texture imports with Unity's defaults (sRGB colour, mipmaps on). It is a 4096x4096 PNG;
drop **Max Size** to 2048 if you want the memory back — it costs nothing visually at the
sizes Reiny is rendered at.

---

## 5. What is NOT in this package

By design, so that nothing in your project is overwritten:

- No gameplay scripts, and no scripts of any kind
- No Animator Controllers, no state machines, no transitions, no Avatar Masks
- No prefabs, no scenes
- No ProjectSettings
- No donor/source animation packs, no intermediate batch folders, no superseded clip versions
- No review tooling and no review videos
- No `Hold Gun` clip — that pose is procedural/IK and is deliberately not an animation

Integration is the dev team's call. These are animation assets plus the rig they bind to.

---

## 6. Integration notes

1. Import the package. Everything lands under `Assets/Reiny_Production/`.
2. Drag `Character/Reiny_Locomotion.fbx` into a scene — it carries its own Avatar.
3. Create your Animator Controller and drop the clips in. The clips already point at the
   rig's Avatar, so they preview correctly on the model with no retargeting step.
4. Prop socket for carried items: **`ItemSocket_R`**, at
   `ReinyRig/Root/Spine1/Chest/Shoulder.R/UpperArm.R/ForeArm.R/Hand.R`.
5. **No Animation Events are baked into the clips.** The event frames in the table above are
   measured, documented values for you to wire as `AnimationEvent`s or as timed gameplay logic,
   whichever your system prefers.
6. Note the bone-naming convention: Reiny's `.L` bones are on the character's **right** side
   (the rig was authored mirrored). Relevant if you write IK or socket code by bone name —
   `Hand.R` is the character's **left** hand.

## 7. Technical conventions (verified on all 15 clips)

- 30 fps, baked on every frame — no curve compression (`animationCompression: 0`)
- 19 deform bones; quaternion rotation curves
- Position animation on `ReinyRig/Root` **only** — max non-root bone translation **0.000000 m**
- No scale animation — max |scale - 1| **0.000001**
- `rootMotionBoneName` empty; root motion OFF
- Exactly one animation take per source file
- No ground penetration on any frame of any clip
