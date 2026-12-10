SHIELD BLUE ICE - DEVELOPER HANDOFF

Entry prefab: Frostguard_BlueIceShield.prefab
Unity: 6000.3.23f1 / Universal Render Pipeline 17.3.

Approved appearance:
- Transparent bright-blue egg-shaped shell around the character.
- Sparse procedural ice veins and tiny sparkles on the shell.
- Three existing Frostguard shields orbit outside the shell.
- Preview/ contains native Unity captures from the Winter scene.

Integration (left to the game developer):
1. Pull this branch, including Git LFS assets already in Assets/Items/Buffs/Shield.
2. Put the entry prefab under the player's shield visual activation root.
3. Centre the prefab on the character body (not on the feet). The prefab root
   position is zero; its dimensions use the existing Reiny character's world scale.
   If the activation root has the old offset, compensate for that offset.
4. Disable/remove the old visual child when using this prefab to avoid two effects.
5. Keep PlayerShieldVisualController / IsShieldActive driving the visual root.
   No gameplay, duration, networking, player prefab or map changes are included.
6. Animator already references Frostguard_TripleOrbit.controller and its loop clip.
   Check the animated orbit in Play mode after wiring it to the real player.

Dependencies:
The original shield FBX, texture, material, animator controller, animation and
Frostguard_TripleOrbit prefab stay at Assets/Items/Buffs/Shield/. They are already
tracked by the client repository. Dependencies.txt lists the exact Unity references.
This folder can be used directly in this client; it is not a standalone project.
Do not copy only this folder to another project without the listed dependencies.
Original assets were preserved. The new prefab overrides the original orbit mesh
offsets on a nested instance, rather than editing the original orbit prefab.

Tuning:
- Shell dimensions: 2.6 x 2.808 x 2.6 world units at scale 1.
- Orbit model offsets: original offsets x 1.85; original shield mesh scale retained.
- ShieldBlueIce.mat: transparent blue body color and bright rim color/softness.
- ShieldBlueIce.shader: local ice pattern frequency is 5.0 (approved sparse veins).
  Ice veins/sparkles are procedural; no extra texture or runtime script is needed.
- Package contains no gameplay colliders, NetworkObject, or MonoBehaviour.

Verification:
Native Unity prefab load: no missing meshes, no gameplay components.
Three shield meshes and the existing orbit clip were verified in the preview.
Winter-scene captures checked on snow and lake with the scene's existing lights.
Live multiplayer integration and performance profiling are left to the developer.
