# Reiny — Meshy image-reference skins v02

Santa, Ice and Forest were generated using the approved concept images as `image_style_url` inputs to Meshy 7 Retexture. These are NOT the previous procedural recolors. Input is the validated upload-only GLB of the existing production Reiny, with original UV enabled. Only textures are used; Meshy's output GLB never replaces the original FBX/rig.

Each base color PNG is an unchanged copy of the corresponding Meshy raw 4K output. Normals are Meshy outputs. MetallicSmoothness packs Meshy's metallic into red and `1 - roughness` into alpha for URP; it is not a generated new design. No full-head restoration or recolor pass is applied.

Open **Troll Arena > Reiny Meshy Skins > Open Preview**. The scene and material/prefab variants are separate from `ReinySkinsPack_v01`, which stays unchanged for comparison. This pack references the shared runtime skin-definition/catalog/applier types in that first pack; the exported unitypackage includes required Assets dependencies.

Stable skin IDs remain `reiny_santa`, `reiny_ice`, `reiny_forest`. The v02 catalog is separate; the shop/backend has not been switched or connected. No purchases, prices or entitlements are created.

Source FBX, original atlas, material, prefab, rig, UV and Animator are unchanged. This pass verifies the texture on the actual source mesh and static Unity renders. It does not guarantee identical lighting in every game map, test all animations or certify a final store release.

Meshy output reference meshes omit the same tiny hand triangle observed in the earlier task. The remaining UV triangles match the original layout; the full original production mesh is retained in Unity. Raw outputs and validation records stay in the Codex work directory. See the delivery report for exact task IDs, actual credits and limitations.
