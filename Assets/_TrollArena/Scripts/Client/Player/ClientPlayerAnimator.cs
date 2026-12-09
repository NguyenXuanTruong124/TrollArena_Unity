using System;
using TrollArena.Client.Audio;
using TrollArena.Shared.Player;
using Unity.Netcode;
using UnityEngine;

namespace TrollArena.Client.Player
{
    public class ClientPlayerAnimator : NetworkBehaviour
    {
        [Header("References")]
        [SerializeField]
        private Animator animator;

        [SerializeField]
        private PlayerMovementSimulation movementSimulation;

        [Header("Local Movement")]
        [SerializeField]
        private float movementThreshold = 0.1f;

        [Header("Remote Movement")]
        [SerializeField]
        private float remoteMovementThreshold = 0.01f;

        [Header("Animation Speed")]
        [SerializeField] private float walkThreshold = 0.5f;
        [SerializeField] private float runSpeedThreshold = 6f;
        [SerializeField] private float speedSmoothTime = 0.1f;
        [Header("Magnet VFX")]
        [SerializeField] private GameObject magnetActiveVfx;
        [Header("Footstep Audio")]

        [SerializeField, Range(0f, 1f)]
        private float footstepVolume = 0.35f;

        [SerializeField] private float walkFootstepInterval = 0.45f;
        [SerializeField] private float runFootstepInterval = 0.25f;
        [SerializeField] private float footstepMinSpeed = 0.15f;
        [SerializeField] private float footstepTeleportDistance = 8f;
        [SerializeField] private float footstepMaxRemoteSpeed = 25f;

        private CharacterController characterController;
        private float nextFootstepTime;
        private float footstepSuppressedUntil;

        private float lastFootstepSnapshotTime =
            float.NegativeInfinity;
        private ParticleSystem[] magnetParticles;
        private float remoteHorizontalSpeed;
        private float remoteVerticalVelocity;

        [SerializeField]
        private float remoteMovementGraceTime = 0.15f;

        private NetworkPlayerState playerState;
        private NetworkPlayerMovement networkPlayerMovement;
        private ClientPlayerInput playerInput;
        private NetworkPlayerCombatAnimation combatAnimation;
        private NetworkPlayerStamina playerStamina;
        private Vector3 lastRemotePosition;
        private bool hasRemotePosition;
        private float lastRemoteMovementTime;
        private bool isSprinting;
        private bool remoteIsGrounded = true;
        private double lastRemoteServerTime;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int MovementPhaseHash = Animator.StringToHash("MovementPhase");
        private static readonly int IsGroundedHash = Animator.StringToHash("Grounded");
        private static readonly int VerticalVelocityHash = Animator.StringToHash("VerticalVelocity");
        private static readonly int IsStunnedHash = Animator.StringToHash("IsStunned");
        private static readonly int HitHash = Animator.StringToHash("Hit");
        private static readonly int ThunderShockHash = Animator.StringToHash("IsThunderShocked");
        private static readonly int MagnetHash = Animator.StringToHash("IsUsingMagnet");
        private static readonly int ThrowBombHash = Animator.StringToHash("ThrowBomb");
        private static readonly int PlaceItemHash = Animator.StringToHash("PlaceItem");
        private static readonly int PickupHash = Animator.StringToHash("Pickup");
        private static readonly int IsDeadHash = Animator.StringToHash("IsDead");

        private static readonly int DeathStateHash = Animator.StringToHash("Base Layer.Reiny_Death");

        private static readonly int LocomotionStateHash = Animator.StringToHash("Base Layer.Locomotion");

        private NetworkPlayerHealth playerHealth;

        private bool deathPresentationInitialized;
        private bool isDeathPresented;

        private int magnetLayerIndex = -1;
        private float aliveMagnetLayerWeight;

        private bool GameplayAnimationBlocked =>
            playerState != null && !playerState.IsAlive.Value;

        public event Action PickupReached;
        public event Action PickupFinished;

        private bool isPickingUp;
        private bool pickupTriggered;

        public event Action PlaceItemReached;

        private bool isPlacingItem;
        private bool placeItemTriggered;

        public event Action BombReleaseReached;

        private bool isThrowingBomb;
        private bool bombReleaseTriggered;
        private NetworkPlayerPickupController networkPickup;


        public bool ReconcileReconnectActions()
        {
            if (!IsSpawned || !IsOwner || animator == null || !animator.isInitialized) { DiagnosticAnimator("OwnerSpawnOrAnimatorUninitialized"); return false; }
            CancelPickup(); CancelBombThrow(); OnPlaceFinished();
            // Let existing clips finish naturally. No old action marker may survive into a new local action.
            for (int layer = 0; layer < animator.layerCount; layer++)
            {
                if (HasReconnectActionMarker(animator.GetCurrentAnimatorClipInfo(layer))) { DiagnosticAnimator("CurrentClipActionMarker"); return false; }
                if (animator.IsInTransition(layer) && HasReconnectActionMarker(animator.GetNextAnimatorClipInfo(layer))) { DiagnosticAnimator("NextClipActionMarker"); return false; }
            }
            return true;
        }
        private string diagnosticAnimatorReason;
        private void DiagnosticAnimator(string reason)
        {
            string clips = "";
            if (animator != null && animator.isInitialized)
                for (int layer = 0; layer < animator.layerCount; layer++)
                {
                    clips += $" Layer={layer},CurrentHash={animator.GetCurrentAnimatorStateInfo(layer).fullPathHash},NextHash={animator.GetNextAnimatorStateInfo(layer).fullPathHash},Transition={animator.IsInTransition(layer)}";
                    foreach (var info in animator.GetCurrentAnimatorClipInfo(layer)) clips += DiagnosticClip("Current", info);
                    foreach (var info in animator.GetNextAnimatorClipInfo(layer)) clips += DiagnosticClip("Next", info);
                }
            string key = $"{TrollArena.Client.Network.ClientReconnectManager.DiagnosticExpectedCharacter}:{reason}:{clips}";
            if (diagnosticAnimatorReason == key) return;
            diagnosticAnimatorReason = key;
            TrollArena.Client.Network.ClientReconnectManager.DiagnosticEvent("ANIMATOR_BLOCKED", $"CharacterObjectId={NetworkObjectId} | Reason={reason} | Initialized={animator?.isInitialized} | Enabled={animator?.enabled} | Active={animator?.gameObject.activeInHierarchy} | Culling={animator?.cullingMode} | {clips}");
        }
        private static string DiagnosticClip(string label, AnimatorClipInfo info)
        {
            if (info.clip == null) return "";
            string markers = "";
            foreach (var marker in info.clip.events)
                if (marker.functionName == "OnPickup" || marker.functionName == "OnBombRelease" || marker.functionName == "OnPlaceItem") markers += marker.functionName + ",";
            return $" {label}Clip={info.clip.name},Markers={markers}";
        }
        private static bool HasReconnectActionMarker(AnimatorClipInfo[] clips)
        {
            foreach (var info in clips)
                if (info.clip != null)
                    foreach (var marker in info.clip.events)
                        if (marker.functionName == "OnPickup" || marker.functionName == "OnBombRelease" || marker.functionName == "OnPlaceItem")
                            return true;
            return false;
        }
        public void SetSprinting(bool sprinting)
        {
            isSprinting = sprinting;
        }

        private void Awake()
        {
            playerState = GetComponent<NetworkPlayerState>();
            playerStamina = GetComponent<NetworkPlayerStamina>();
            playerInput = GetComponent<ClientPlayerInput>();
            networkPlayerMovement = GetComponent<NetworkPlayerMovement>();
            combatAnimation = GetComponent<NetworkPlayerCombatAnimation>();
            networkPickup = GetComponent<NetworkPlayerPickupController>();
            playerHealth = GetComponent<NetworkPlayerHealth>();
            characterController = GetComponent<CharacterController>();
            if (magnetActiveVfx != null)
            {
                magnetParticles = magnetActiveVfx.GetComponentsInChildren<ParticleSystem>(true);
                ClearMagnetVfx();
            }
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            SuppressFootsteps();
            if (!IsOwner && networkPlayerMovement != null)
            {
                networkPlayerMovement.RemoteMovementStateReceived += HandleRemoteMovementSnapshot;
            }
            if (playerState != null)
            {
                playerState.MovementPhase.OnValueChanged += HandleMovementPhaseChanged;
                playerState.IsStunned.OnValueChanged += HandleStunnedChanged;
                ApplyMovementPhase(playerState.MovementPhase.Value);
                //animator.SetBool(IsStunnedHash, playerState.IsStunned.Value);
                HandleStunnedChanged(false, playerState.IsStunned.Value);
                playerState.IsThunderShocked.OnValueChanged += HandleThunderShockChanged;
                HandleThunderShockChanged(false, playerState.IsThunderShocked.Value);
                playerState.IsUsingMagnet.OnValueChanged += HandleMagnetChanged;
                HandleMagnetChanged(false, playerState.IsUsingMagnet.Value);
            }
            if (combatAnimation != null)
            {
                combatAnimation.HitReceived += PlayHit;
                combatAnimation.PunchReceived += PlayBoxingGloveAnimation;
            }
            if (networkPickup != null)
            {
                networkPickup.PickupAnimationRequested += HandlePickupAnimation;
                networkPickup.PickupCancelled += CancelPickup;
            }

            PickupReached += HandlePickupReached;
            if (IsClient && animator != null && playerState != null && playerHealth != null)
            {
                deathPresentationInitialized = false;
                isDeathPresented = false;

                magnetLayerIndex = animator.GetLayerIndex("MagnetArms");

                if (magnetLayerIndex >= 0)
                {
                    aliveMagnetLayerWeight =
                        animator.GetLayerWeight(magnetLayerIndex);
                }

                playerState.IsAlive.OnValueChanged += HandleAliveChanged;

                playerHealth.Health.OnValueChanged += HandleHealthChanged;

                RefreshDeathPresentation(true);
            }
            RefreshMagnetVfx();
        }

        public override void OnNetworkDespawn()
        {
            SuppressFootsteps();
            ClearMagnetVfx();
            GetComponent<BoxingGloveVfxHandler>()?.ResetEffects();
            if (playerState != null)
            {
                playerState.IsAlive.OnValueChanged -= HandleAliveChanged;
            }

            if (playerHealth != null)
            {
                playerHealth.Health.OnValueChanged -= HandleHealthChanged;
            }

            if (animator != null && magnetLayerIndex >= 0)
            {
                animator.SetLayerWeight(magnetLayerIndex, aliveMagnetLayerWeight);
            }

            deathPresentationInitialized = false;
            isDeathPresented = false;
            if (!IsOwner && networkPlayerMovement != null)
            {
                networkPlayerMovement.RemoteMovementStateReceived -= HandleRemoteMovementSnapshot;
            }
            if (playerState != null)
            {
                playerState.MovementPhase.OnValueChanged -= HandleMovementPhaseChanged;
                playerState.IsStunned.OnValueChanged -= HandleStunnedChanged;
                playerState.IsThunderShocked.OnValueChanged -= HandleThunderShockChanged;
                playerState.IsUsingMagnet.OnValueChanged -= HandleMagnetChanged;
            }
            if (combatAnimation != null)
            {
                combatAnimation.HitReceived -= PlayHit;
                combatAnimation.PunchReceived -= PlayBoxingGloveAnimation;
            }
            if (networkPickup != null)
            {
                networkPickup.PickupAnimationRequested -= HandlePickupAnimation;
                networkPickup.PickupCancelled -= CancelPickup;
            }

            PickupReached -= HandlePickupReached;
            CancelPickup();
            ResetRemoteState();
            base.OnNetworkDespawn();
        }
        private void HandleAliveChanged(bool previous, bool current)
        {
            SuppressFootsteps();
            RefreshDeathPresentation(false);
            RefreshMagnetVfx();
        }
        private void HandleHealthChanged(int previous, int current)
        {
            RefreshDeathPresentation(false);
        }
        private void RefreshDeathPresentation(
    bool initialSnapshot)
        {
            if (!IsClient || animator == null ||
                playerState == null || playerHealth == null)
                return;

            bool dead = !playerState.IsAlive.Value &&
                        (isDeathPresented ||
                         playerHealth.Health.Value <= 0);

            if (deathPresentationInitialized &&
                dead == isDeathPresented)
                return;

            bool wasDead = isDeathPresented;

            deathPresentationInitialized = true;
            isDeathPresented = dead;

            animator.SetBool(IsDeadHash, dead);

            if (!dead && !wasDead)
                return;

            // Hủy các animation đang thực hiện.
            CancelPickup();
            CancelBombThrow();
            OnPlaceFinished();

            // Xóa các Trigger còn tồn tại.
            foreach (AnimatorControllerParameter parameter
                     in animator.parameters)
            {
                if (parameter.type ==
                    AnimatorControllerParameterType.Trigger)
                {
                    animator.ResetTrigger(parameter.nameHash);
                }
            }

            // Reset các thông số Animator.
            animator.SetFloat(SpeedHash, 0f);
            animator.SetFloat(VerticalVelocityHash, 0f);
            animator.SetBool(IsGroundedHash, true);

            animator.SetInteger(MovementPhaseHash, 0);
            animator.SetBool(IsStunnedHash, false);
            animator.SetBool(ThunderShockHash, false);
            animator.SetBool(MagnetHash, false);

            ResetRemoteState();

            // Không cho MagnetArms ghi đè Death pose.
            if (magnetLayerIndex >= 0)
            {
                animator.SetLayerWeight(
                    magnetLayerIndex,
                    dead ? 0f : aliveMagnetLayerWeight);

                animator.Play(
                    Animator.StringToHash("MagnetArms.New State"),
                    magnetLayerIndex,
                    0f);
            }

            if (dead)
            {
                animator.Play(
                    DeathStateHash,
                    0,
                    initialSnapshot ? 1f : 0f);

                Debug.Log(
                    $"[DEATH ANIM] Player={OwnerClientId}");
            }
            else
            {
                ApplyMovementPhase(playerState.MovementPhase.Value);

                HandleStunnedChanged(false, playerState.IsStunned.Value);

                HandleThunderShockChanged(false, playerState.IsThunderShocked.Value);

                HandleMagnetChanged(false, playerState.IsUsingMagnet.Value);

                animator.Play(LocomotionStateHash, 0, 0f);
            }
        }
        private void OnEnable()
        {
            if (IsSpawned)
            {
                RefreshMagnetVfx();
            }
        }

        private void OnDisable()
        {
            SuppressFootsteps();
            ClearMagnetVfx();
        }
        private void Update()
        {
            if (!IsSpawned) return;

            RefreshMagnetVfx();

            if (animator == null) return;
            UpdateFootstepAudio();
            if (GameplayAnimationBlocked)
            {
                animator.SetFloat(SpeedHash, 0f);
                return;
            }
            if (playerState != null && playerState.IsInForcedMovement)
            {
                animator.SetFloat(SpeedHash, 0f);
                animator.SetBool(IsGroundedHash, true);
                return;
            }
            if (IsOwner)
            {
                UpdateLocalAnimator();
            }
            else
            {
                UpdateRemoteAnimator();
            }
        }
        private bool ResolveLocalSprint()
        {
            Vector2 movementInput = movementSimulation != null ? movementSimulation.LastMovementInput : Vector2.zero;
            bool sprintRequested = playerInput != null && playerInput.IsSprintHeld;
            bool actionDisabled = playerState != null && playerState.IsActionDisabled;
            float stateSpeedMultiplier = playerState != null ? playerState.MovementSpeedMultiplier.Value : 1f;
            bool canSprint = playerStamina != null && playerStamina.CanSprint;

            MovementSpeedRule.ApplyMovementSpeedRule(movementInput, sprintRequested, actionDisabled, stateSpeedMultiplier, canSprint, out _, out bool sprinting);

            return sprinting;
        }
        private bool ResolveRemoteSprint()
        {
            if (playerStamina == null || !playerStamina.CanSprint) return false;

            if (playerState != null && playerState.IsActionDisabled) return false;

            if (movementSimulation == null) return false;

            float walkSpeed = movementSimulation.WalkSpeed;

            if (walkSpeed <= 0f) return false;

            float stateSpeedMultiplier = playerState != null ? playerState.MovementSpeedMultiplier.Value : 1f;
            float expectedWalkSpeed = walkSpeed * stateSpeedMultiplier;
            float expectedRunThreshold = runSpeedThreshold * stateSpeedMultiplier;

            return expectedWalkSpeed > 0f && remoteHorizontalSpeed >= expectedRunThreshold;
        }
        private void UpdateLocalAnimator()
        {
            bool isStunned = playerState != null && playerState.IsStunned.Value;

            bool isMoving = movementSimulation != null && movementSimulation.LastMovementInput.sqrMagnitude > movementThreshold * movementThreshold;

            bool isGrounded = movementSimulation != null && movementSimulation.IsGrounded;

            float verticalVelocity = movementSimulation != null ? movementSimulation.VerticalVelocity : 0f;

            bool sprinting = ResolveLocalSprint();

            float targetSpeed = 0f;

            if (isMoving && !isStunned)
            {
                targetSpeed = isSprinting ? 1f : 0.5f;
            }

            animator.SetFloat(SpeedHash, targetSpeed, speedSmoothTime, Time.deltaTime);
            animator.SetBool(IsGroundedHash, isGrounded);
            animator.SetFloat(VerticalVelocityHash, verticalVelocity);
        }

        private void UpdateRemoteAnimator()
        {
            bool isStunned = playerState != null && playerState.IsStunned.Value;

            bool isMoving = hasRemotePosition && Time.time - lastRemoteMovementTime <= remoteMovementGraceTime;

            float targetSpeed = 0f;

            if (isMoving && !isStunned)
            {
                targetSpeed = ResolveRemoteSprint() ? 1f : 0.5f;
            }

            animator.SetFloat(SpeedHash, targetSpeed, speedSmoothTime, Time.deltaTime);
            animator.SetFloat(VerticalVelocityHash, remoteVerticalVelocity);
            animator.SetBool(IsGroundedHash, remoteIsGrounded);
        }

        private void HandleRemoteMovementSnapshot(
            RemoteMovementSnapshot snapshot)
        {
            remoteIsGrounded = snapshot.IsGrounded;
            if (!hasRemotePosition)
            {
                lastRemotePosition = snapshot.Position;
                lastRemoteServerTime = snapshot.ServerTime;
                hasRemotePosition = true;
                return;
            }

            double deltaTime = snapshot.ServerTime - lastRemoteServerTime;

            if (deltaTime <= 0.000001) return;

            Vector3 delta = snapshot.Position - lastRemotePosition;

            Vector3 horizontalDelta = delta;
            horizontalDelta.y = 0f;

            float snapshotSpeed =
                horizontalDelta.magnitude / (float)deltaTime;

            // Bỏ qua dịch chuyển bất thường.
            if (delta.magnitude >= footstepTeleportDistance ||
                snapshotSpeed > footstepMaxRemoteSpeed)
            {
                ResetRemoteState();

                lastRemotePosition = snapshot.Position;
                lastRemoteServerTime = snapshot.ServerTime;

                remoteIsGrounded = snapshot.IsGrounded;
                hasRemotePosition = true;

                SuppressFootsteps();
                return;
            }

            lastRemotePosition = snapshot.Position;
            lastRemoteServerTime = snapshot.ServerTime;
            lastFootstepSnapshotTime = Time.time;

            remoteVerticalVelocity = delta.y / (float)deltaTime;

            delta.y = 0f;

            remoteHorizontalSpeed = delta.magnitude / (float)deltaTime;

            if (remoteHorizontalSpeed > remoteMovementThreshold)
            {
                lastRemoteMovementTime = Time.time;
            }
        }
        private void ApplyMovementPhase(ForcedMovementPhase phase)
        {
            if (animator == null) return;
            if (GameplayAnimationBlocked)
            {
                animator.SetInteger(MovementPhaseHash, 0);
                return;
            }
            int animationPhase = phase switch
            {
                ForcedMovementPhase.Slipping => 1,
                ForcedMovementPhase.Falling => 1,
                ForcedMovementPhase.GettingUp => 3,
                _ => 0
            };

            animator.SetInteger(MovementPhaseHash, animationPhase);

            if (phase != ForcedMovementPhase.Normal)
            {
                animator.SetFloat(SpeedHash, 0f);
                animator.SetBool(IsGroundedHash, true);
            }
        }
        private void HandleMovementPhaseChanged(
           ForcedMovementPhase previous,
           ForcedMovementPhase current)
        {
            SuppressFootsteps();
            ApplyMovementPhase(current);
        }
        private void ResetRemoteState()
        {
            lastFootstepSnapshotTime = float.NegativeInfinity;
            hasRemotePosition = false;
            lastRemotePosition = Vector3.zero;
            lastRemoteMovementTime = 0f;
            lastRemoteServerTime = 0;

            remoteHorizontalSpeed = 0f;
            remoteVerticalVelocity = 0f;
            remoteIsGrounded = true;
        }

        private void HandleStunnedChanged(bool previous, bool current)
        {
            if (current) SuppressFootsteps();
            if (animator == null) return;
            animator.SetBool(IsStunnedHash, current && !GameplayAnimationBlocked);
        }

        public void PlayHit()
        {
            if (GameplayAnimationBlocked) return;
            if (animator == null)
            {
                Debug.LogWarning("[PLAYER ANIM] PlayHit | Animator is null");
                return;
            }

            animator.ResetTrigger(HitHash);
            animator.SetTrigger(HitHash);
        }
        private void UpdateFootstepAudio()
        {
            if (!CanPlayFootstep())
            {
                nextFootstepTime = 0f;
                return;
            }

            if (Time.time < nextFootstepTime)
                return;

            AudioManager audioManager = AudioManager.Instance;

            if (audioManager == null)
                return;

            bool running = ResolveEffectiveSprint();

            float interval = running
                ? runFootstepInterval
                : walkFootstepInterval;

            nextFootstepTime =
                Time.time + Mathf.Max(0.05f, interval);

            audioManager.PlayFootstep(
                animator.transform.position,
                running,
                footstepVolume
            );
        }
        private bool CanPlayFootstep()
        {
            if (!IsClient ||
                !IsSpawned ||
                !isActiveAndEnabled)
                return false;

            if (animator == null || playerState == null)
                return false;

            if (!playerState.IsAlive.Value ||
                playerState.IsStunned.Value ||
                playerState.IsThunderShocked.Value ||
                playerState.IsInForcedMovement)
                return false;

            if (Time.time < footstepSuppressedUntil) return false;

            AnimatorStateInfo currentState =
                animator.GetCurrentAnimatorStateInfo(0);

            if (currentState.fullPathHash != LocomotionStateHash)
                return false;

            if (animator.IsInTransition(0))
            {
                AnimatorStateInfo nextState =
                    animator.GetNextAnimatorStateInfo(0);

                if (nextState.fullPathHash != LocomotionStateHash)
                    return false;
            }

            if (IsOwner)
            {
                if (movementSimulation == null ||
                    characterController == null ||
                    !characterController.enabled)
                    return false;

                if (networkPlayerMovement != null &&
                    networkPlayerMovement.IsForcedMovementLocked)
                    return false;

                if (!movementSimulation.IsGrounded ||
                    movementSimulation.IsSlipping ||
                    movementSimulation.IsKnockback ||
                    movementSimulation.VerticalVelocity > 0.1f)
                    return false;

                if (movementSimulation.LastMovementInput.sqrMagnitude
                    <= movementThreshold * movementThreshold)
                    return false;

                Vector3 velocity = characterController.velocity;
                velocity.y = 0f;

                return velocity.sqrMagnitude >=
                    footstepMinSpeed * footstepMinSpeed;
            }

            // Remote Player.
            return hasRemotePosition &&
                   remoteIsGrounded &&
                   remoteVerticalVelocity <= 0.1f &&
                   remoteHorizontalSpeed >= footstepMinSpeed &&
                   remoteHorizontalSpeed <= footstepMaxRemoteSpeed &&
                   Time.time - lastFootstepSnapshotTime
                       <= remoteMovementGraceTime;
        }
        public void SuppressFootsteps(float duration = 0.15f)
        {
            footstepSuppressedUntil = Mathf.Max(
                footstepSuppressedUntil,
                Time.time + duration
            );

            nextFootstepTime = 0f;
        }
        private void PlayBoxingGloveAnimation()
        {
            if (!IsClient || !IsSpawned)
                return;

            if (GameplayAnimationBlocked || animator == null) return;
            CancelPickup();
            animator.ResetTrigger(PickupHash);
            animator.SetTrigger(PickupHash);
        }

        private void HandleThunderShockChanged(bool previous, bool current)
        {
            if (current) SuppressFootsteps();
            if (animator == null) return;
            animator.SetBool(ThunderShockHash, current && !GameplayAnimationBlocked);

            Debug.Log(
                $"[THUNDER ANIM] Player={OwnerClientId} | Shock={current}"
            );
        }
        private void RefreshMagnetVfx()
        {
            if (magnetActiveVfx == null) return;

            bool shouldShow =
                IsClient &&
                IsSpawned &&
                isActiveAndEnabled &&
                playerState != null &&
                playerState.IsAlive.Value &&
                playerState.IsUsingMagnet.Value;

            if (!shouldShow)
            {
                if (magnetActiveVfx.activeSelf)
                    ClearMagnetVfx();

                return;
            }

            Transform parent = magnetActiveVfx.transform.parent;

            if (parent != null &&
                !parent.gameObject.activeInHierarchy)
            {
                if (magnetActiveVfx.activeSelf)
                    ClearMagnetVfx();

                return;
            }

            if (magnetActiveVfx.activeSelf)
                return;

            magnetActiveVfx.SetActive(true);

            if (magnetParticles == null) return;

            foreach (ParticleSystem ps in magnetParticles)
            {
                if (ps == null) continue;

                ps.Stop(
                    false,
                    ParticleSystemStopBehavior.StopEmittingAndClear);

                ps.Play(false);
            }
        }

        private void ClearMagnetVfx()
        {
            if (magnetActiveVfx == null) return;

            if (magnetParticles != null)
            {
                foreach (ParticleSystem ps in magnetParticles)
                {
                    if (ps == null) continue;

                    ps.Stop(
                        false,
                        ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }

            magnetActiveVfx.SetActive(false);
        }
        private void HandleMagnetChanged(bool previous, bool current)
        {
            RefreshMagnetVfx();
            if (animator == null) return;
            animator.SetBool(MagnetHash, current && !GameplayAnimationBlocked);
        }

        public void PlayThrowBomb()
        {
            if (GameplayAnimationBlocked) return;
            if (animator == null || isThrowingBomb)
                return;

            isThrowingBomb = true;
            bombReleaseTriggered = false;

            animator.ResetTrigger(ThrowBombHash);
            animator.SetTrigger(ThrowBombHash);
        }

        public void CancelBombThrow()
        {
            if (animator != null) animator.ResetTrigger(ThrowBombHash);
            OnBombThrowFinished();
        }

        public void OnBombRelease()
        {
            if (IsOwner && (TrollArena.Client.Network.ClientReconnectManager.Instance?.InputSuspended ?? false)) return;
            if (GameplayAnimationBlocked) return;
            if (!isThrowingBomb || bombReleaseTriggered)
                return;

            bombReleaseTriggered = true;
            BombReleaseReached?.Invoke();
        }
        public void OnBombThrowFinished()
        {
            isThrowingBomb = false;
            bombReleaseTriggered = false;
        }
        public bool PlayPlaceItem()
        {
            if (GameplayAnimationBlocked) return false;
            if (animator == null || isPlacingItem) return false;

            isPlacingItem = true;
            placeItemTriggered = false;

            animator.ResetTrigger(PlaceItemHash);
            animator.SetTrigger(PlaceItemHash);

            return true;
        }

        public void OnPlaceItem()
        {
            if (IsOwner && (TrollArena.Client.Network.ClientReconnectManager.Instance?.InputSuspended ?? false)) return;
            if (GameplayAnimationBlocked) return;
            if (!isPlacingItem || placeItemTriggered) return;

            placeItemTriggered = true;
            PlaceItemReached?.Invoke();
        }

        public void OnPlaceFinished()
        {
            isPlacingItem = false;
            placeItemTriggered = false;
        }
        public bool PlayPickup()
        {
            if (GameplayAnimationBlocked) return false;
            if (animator == null || isPickingUp) return false;

            isPickingUp = true;
            pickupTriggered = false;

            animator.ResetTrigger(PickupHash);
            animator.SetTrigger(PickupHash);

            return true;
        }

        public void OnPickup()
        {
            if (IsOwner && (TrollArena.Client.Network.ClientReconnectManager.Instance?.InputSuspended ?? false)) return;
            if (GameplayAnimationBlocked) return;
            if (!isPickingUp || pickupTriggered) return;

            pickupTriggered = true;
            Debug.Log(
        $"[PICKUP ANIM] OnPickup reached | Owner={IsOwner}"
    );
            PickupReached?.Invoke();
        }

        public void OnPickupFinished()
        {
            if (!isPickingUp)
                return;

            isPickingUp = false;
            pickupTriggered = false;

            PickupFinished?.Invoke();
        }

        public void CancelPickup()
        {
            isPickingUp = false;
            pickupTriggered = false;

            if (animator != null)
                animator.ResetTrigger(PickupHash);
        }
        public void PlayPickupFromNetwork()
        {
            PlayPickup();
        }
        private void HandlePickupAnimation()
        {
            PlayPickup();
        }

        private void HandlePickupReached()
        {
            if (!IsOwner || networkPickup == null || (TrollArena.Client.Network.ClientReconnectManager.Instance?.InputSuspended ?? false))
                return;
            Debug.Log("[PICKUP CLIENT] Sending CompletePickupRpc");

            networkPickup.CompletePickupRpc();
        }
        private bool ResolveEffectiveSprint()
        {
            return IsOwner ? ResolveLocalSprint() : ResolveRemoteSprint();
        }
    }
}