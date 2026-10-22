REINY — UNITY ANIMATION HANDOFF — 2026-10-08

Unity 6000.3.22f1 / URP 17.3. Generic rig, common locomotion avatar.
Import this .unitypackage through Assets > Import Package > Custom Package.
Prefab: Assets/ReinyLocomotion/Handoff/Reiny_AllAnimations.prefab
Controller: Assets/ReinyLocomotion/Handoff/Reiny_AllAnimations.controller
Animator is on child Visual. Root motion is disabled.
This prefab supplies the animated character and CharacterController only.
Connect the receiving game's movement/gameplay code; map/HUD/pickup/score/timer code is not included.

CLIPS
Idle (7.000 s), Walk (0.600 s), Run (0.4667 s), Jump (1.000 s):
unchanged approved locomotion assets.
Reiny_Death: current approved Unity asset, non-looping.
Reiny_ThrowBomb: saved v03 baseline, 0–36 at 30fps, 1.200 s, non-looping.
ThrowBomb uses the locomotion avatar, with all animation paths resolved.

PARAMETERS
Speed float: Idle 0, Walk 0.5, Run 1.0.
Grounded bool and Jump trigger: existing locomotion setup.
IsDead bool: true enters Death.
ThrowBomb trigger: enters ThrowBomb while IsDead is false.
ThrowBomb returns to Locomotion after completing, with a 0.10 s transition.
Death can interrupt via the existing IsDead transition.
Example:
var animator = character.GetComponentInChildren<Animator>();
animator.SetTrigger("ThrowBomb");
animator.SetBool("IsDead", true);

BOMB
Release is 0.400 seconds after entering ThrowBomb (source frame 12).
Controller entry blend is 0.08 s: account for blend timing in the game's release system.
No AnimationEvent callback or projectile gameplay code is imposed by this package.
Attach prop to ReinyRig/Root/Spine1/Chest/Shoulder.R/UpperArm.R/ForeArm.R/Hand.R
under the Animator's Visual transform before release.
Spawn/detach and move projectile in the receiving game's system.
Bomb model and Blender preview flight are not part of this animation package.

STATUS
This is the user-selected v03 snapshot for handoff, not a new animation polish approval.
Palm orientation and pre-release prop contact remain pending refinement.
Packaging does not change those animations.
Checked in current Unity project: imports, avatar validity, curve bindings,
controller motion references and evaluated Locomotion/ThrowBomb/Death states.
Not tested by importing into a separate clean Unity project.
URP is an external Unity Package Manager dependency.

Existing project locomotion controller/prefab and gameplay scripts were not edited.
Assets keep their GUIDs: importing over an existing matching Reiny package may update matching assets.
