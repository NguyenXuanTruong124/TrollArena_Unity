using System.Collections;
using Unity.Netcode;
using UnityEngine;
using TrollArena.Shared.Player;
using TrollArena.Shared.Room;
using TrollArena.Client.Auth;
using TrollArena.Cosmetics.ReinyV1;
using Unity.Collections;
using TrollArena.Client.Camera;
using TrollArena.Client.Network;
using System.Collections.Generic;
using TrollArena.Client.UI;
using TrollArena.Client.Item;
using TrollArena.Client.UI.GamePlay;

namespace TrollArena.Client.Player
{
    public class ClientPlayerSetup : NetworkBehaviour
    {
        private NetworkPlayerState playerState;
        private SkinnedMeshRenderer skinRenderer;
        private Material[] defaultSkinMaterials;
        private readonly Dictionary<MonoBehaviour, bool> suspendedActions = new();
        private ulong preparedReconnectRevision;
        private bool finalizingReconnect;
        public bool IsReconnectLocalReady { get; private set; }
        public string DiagnosticReadinessReason { get; private set; }
        private bool DiagnosticReady(bool ready, string reason)
        {
            if (!ready)
            {
                DiagnosticReadinessReason = reason;
                ClientReconnectManager.Instance?.DiagnosticBlocked("POST_READY_BLOCKED", reason);
            }
            return ready;
        }
        private void DiagnosticCharacter(string eventName)
        {
            ClientReconnectManager.DiagnosticEvent(eventName,
                $"Component=ClientPlayerSetup | CharacterObjectId={NetworkObjectId} | OwnerClientId={OwnerClientId} | IsOwner={IsOwner} | IsSpawned={IsSpawned} | Enabled={enabled} | Root={transform.position:F3} | Visual={visualTarget?.position.ToString("F3")} | Expected={NetworkObjectId == TrollArena.Client.Network.ClientReconnectManager.DiagnosticExpectedCharacter}");
        }
        public bool PrepareReconnectReplica(ReconnectResult snapshot)
        {
            if (!IsSpawned || NetworkManager == null || snapshot == null || !snapshot.HasCharacter || NetworkObjectId != snapshot.CharacterObjectId ||
                snapshot.TransportClientId != NetworkManager.LocalClientId) { DiagnosticReadinessReason = "ReplicaIdentityOrSpawnMismatch"; return false; }
            SuspendReconnectActions();
            if (playerState == null) playerState = GetComponent<NetworkPlayerState>();
            var movement = GetComponent<NetworkPlayerMovement>();
            if (playerState == null || movement == null || playerState.GetReconnectFingerprint() != snapshot.StateFingerprint)
            { DiagnosticReadinessReason = $"FingerprintOrComponentMismatch:Actual={playerState?.GetReconnectFingerprint()},Expected={snapshot.StateFingerprint}"; return false; }
            if (preparedReconnectRevision != snapshot.SynchronizationRevision)
            {
                Vector3 position = movement.LastRemoteSnapshotTime > snapshot.CapturedServerTime ? movement.LastRemoteSnapshot.Position : snapshot.Position;
                Quaternion rotation = movement.LastRemoteSnapshotTime > snapshot.CapturedServerTime ? movement.LastRemoteSnapshot.Rotation : snapshot.Rotation;
                GetComponent<ClientPlayerMovementPrediction>()?.ResetForRespawn(position, rotation);
                GetComponent<PlayerMovementSimulation>()?.ApplyState(position, rotation, snapshot.VerticalVelocity);
                movement.ClientPrepareReconnect(snapshot.RespawnEpoch, snapshot.MovementEpoch, snapshot.ForcedMovementLocked);
                preparedReconnectRevision = snapshot.SynchronizationRevision;
                DiagnosticCharacter("CHARACTER_REPLICA");
                ClientReconnectManager.DiagnosticEvent("REPLICA_BASELINE_APPLIED", $"Root={transform.position:F3} | SnapshotPose={snapshot.Position:F3} | RespawnEpoch={movement.RespawnEpoch}/{snapshot.RespawnEpoch} | MovementEpoch={movement.MovementEpoch}/{snapshot.MovementEpoch} | Forced={movement.IsForcedMovementLocked}/{snapshot.ForcedMovementLocked} | NewerRemotePose={movement.LastRemoteSnapshotTime > snapshot.CapturedServerTime}");
            }
            return true;
        }
        public void SuspendReconnectActions()
        {
            IsReconnectLocalReady = false;
            GetComponent<ClientPlayerInput>()?.ClearReconnectBufferedInput();
            foreach (MonoBehaviour component in GetComponents<MonoBehaviour>())
            {
                string name = component.GetType().Name;
                if (name != "ClientPlayerInput" && name != "ClientInventoryInput" && name != "ClientItemUse" &&
                    name != "ClientItemInteraction" && name != "ClientItemPlacementPreview" && name != "ClientAimController") continue;
                if (!suspendedActions.ContainsKey(component)) suspendedActions.Add(component, component.enabled);
                component.enabled = false;
            }
        }
        public bool FinalizeReconnectLocalPlayer(ReconnectResult confirmation)
        {
            if (!IsOwner || !IsSpawned || (confirmation.Stage != ReconnectStage.Completed && confirmation.Stage != ReconnectStage.ReceiptConfirmed) ||
                confirmation.CharacterObjectId != NetworkObjectId || cameraTarget == null)
            { DiagnosticReady(false, $"OwnerSpawnConfirmationOrCameraTarget:Owner={IsOwner},Spawned={IsSpawned},Stage={confirmation.Stage},Object={NetworkObjectId}/{confirmation.CharacterObjectId},CameraTarget={cameraTarget != null}"); return false; }
            var animation = GetComponent<ClientPlayerAnimator>();
            if (!DiagnosticReady(animation != null, "AnimatorComponentMissing") || !DiagnosticReady(animation.ReconcileReconnectActions(), "AnimatorNotReady")) return false;
            if (IsReconnectLocalReady) return true;
            finalizingReconnect = true;
            try
            {
                SetupLocalPlayer(); ApplyEquippedSkin();
                var camera = FindFirstObjectByType<ClientCameraController>();
                if (!DiagnosticReady(camera != null, "CameraControllerMissing") || !DiagnosticReady(camera.ReconcileReconnectOwner(this), "CameraNotReady")) return false;
                var statuses = FindObjectsByType<PlayerStatusView>(FindObjectsSortMode.None);
                if (!DiagnosticReady(statuses.Length != 0, "HpStaminaHudMissing")) return false;
                foreach (var status in statuses)
                    if (!DiagnosticReady(status.ReconcileReconnect(GetComponent<NetworkPlayerHealth>(), GetComponent<NetworkPlayerStamina>()), "HpStaminaHudNotReady")) return false;
                var buffs = FindFirstObjectByType<LocalPlayerBuffPresenter>();
                var crosshair = FindFirstObjectByType<ClientCrosshairController>();
                var equipped = GetComponent<ClientEquippedItemVisual>();
                if (!DiagnosticReady(buffs != null, "BuffHudMissing") || !DiagnosticReady(buffs.ReconcileReconnectOwner(playerState), "BuffHudNotReady") || !DiagnosticReady(crosshair != null, "CrosshairMissing") ||
                    !DiagnosticReady(crosshair.ReconcileReconnectOwner(this), "CrosshairNotReady") || !DiagnosticReady(equipped != null, "EquipmentVisualMissing") || !DiagnosticReady(equipped.ReconcileReconnectVisual(), "EquipmentVisualNotReady")) return false;
            }
            finally { finalizingReconnect = false; }
            IsReconnectLocalReady = LocalPlayerProvider.LocalPlayer == this && LocalPlayerCameraTarget.Current == cameraTarget;
            DiagnosticReady(IsReconnectLocalReady, "ProviderOrLocalCameraTargetNotRegistered");
            return IsReconnectLocalReady;
        }
        public void ResumeReconnectActions()
        {
            if (!IsReconnectLocalReady || !IsOwner) return;
            GetComponent<ClientPlayerInput>()?.ClearReconnectBufferedInput();
            foreach (var entry in suspendedActions) if (entry.Key != null) entry.Key.enabled = entry.Value;
            suspendedActions.Clear();
        }

        [SerializeField] private Transform cameraTarget;

        public Transform CameraTarget => cameraTarget;
        [SerializeField] private Transform visualTarget;

        public Transform VisualTarget => visualTarget;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            playerState = GetComponent<NetworkPlayerState>();
            if(playerState == null)
            {
                Debug.LogError("[PLAYER SETUP] NetworkPlayerState component not found.");
                return;
            }
            playerState.PlayerId.OnValueChanged += OnPlayerIdChanged;
            playerState.IsAlive.OnValueChanged += OnIsAliveChanged;
            playerState.SkinId.OnValueChanged += OnSkinIdChanged;
            if (IsOwner)
            {
                SetupLocalPlayer();
            } else
            {
                SetupRemotePlayer();
            }

            ApplyEquippedSkin();
            //StartCoroutine(ApplyEquippedSkinDelayed());
        }

        //private IEnumerator ApplyEquippedSkinDelayed()
        //{
        //    yield return new WaitForSeconds(0.25f);
        //    ApplyEquippedSkin();
        //}
        private void OnSkinIdChanged(FixedString64Bytes previous, FixedString64Bytes current)
        {
            Debug.Log(
                $"[SKIN][CLIENT][VALUE_CHANGED] " +
                $"ObjectId={NetworkObjectId} | " +
                $"OwnerClientId={OwnerClientId} | " +
                $"{previous} -> {current}"
            );

            ApplyEquippedSkin();
        }
        private bool EnsureSkinRenderer()
        {
            if (skinRenderer != null && defaultSkinMaterials != null)
                return true;

            if (visualTarget != null)
            {
                skinRenderer = visualTarget.GetComponentInChildren<SkinnedMeshRenderer>(true);
            }

            if (skinRenderer == null)
            {
                skinRenderer = GetComponentInChildren<SkinnedMeshRenderer>(true);
            }

            if (skinRenderer == null)
            {
                Debug.LogWarning(
                    $"[SKIN][CLIENT] Renderer not found. " +
                    $"ObjectId={NetworkObjectId}"
                );

                return false;
            }

            defaultSkinMaterials = (Material[])skinRenderer.sharedMaterials.Clone();

            return defaultSkinMaterials.Length > 0;
        }
        public void ApplyEquippedSkin()
        {
            if (playerState == null || !IsSpawned)
                return;
            string skinId = playerState.SkinId.Value.ToString();

            if (!EnsureSkinRenderer())
                return;

            Material[] materials = (Material[])defaultSkinMaterials.Clone();

            if (materials.Length == 0)
                return;

            if (string.IsNullOrEmpty(skinId) ||
                skinId == "reiny_default" ||
                skinId.StartsWith(
                    "avatar_",
                    System.StringComparison.Ordinal))
            {
                skinRenderer.sharedMaterials = materials;

                Debug.Log(
                    $"[SKIN][CLIENT][APPLY_DEFAULT] " +
                    $"ObjectId={NetworkObjectId} | " +
                    $"OwnerClientId={OwnerClientId} | " +
                    $"IsOwner={IsOwner}"
                );

                return;
            }

            var catalog = Resources.Load<ReinySkinCatalog>("ReinySkinCatalog");

            if (catalog == null)
            {
                skinRenderer.sharedMaterials = materials;

                Debug.LogWarning(
                    "[SKIN][CLIENT] ReinySkinCatalog not found."
                );

                return;
            }

            var skinDef = catalog.Find(skinId);

            if (skinDef == null || skinDef.Material == null)
            {
                skinRenderer.sharedMaterials = materials;

                Debug.LogWarning(
                    $"[SKIN][CLIENT][LOOKUP_FAILED] " +
                    $"SkinId={skinId} | " +
                    $"ObjectId={NetworkObjectId}"
                );

                return;
            }

            materials[0] = skinDef.Material;
            skinRenderer.sharedMaterials = materials;

            Debug.Log(
                $"[SKIN][CLIENT][APPLY] " +
                $"ObjectId={NetworkObjectId} | " +
                $"OwnerClientId={OwnerClientId} | " +
                $"IsOwner={IsOwner} | " +
                $"SkinId={skinId} | " +
                $"Material={skinDef.Material.name} | " +
                $"RendererId={skinRenderer.GetInstanceID()}"
            );
        }

        private void SetupLocalPlayer()
        {
            if (!finalizingReconnect && ClientReconnectManager.Instance?.InputSuspended == true)
            { SuspendReconnectActions(); return; }
            LocalPlayerProvider.Register(this);
            LocalPlayerCameraTarget.Register(cameraTarget);
            GetComponent<ClientCameraLook>()?.EnableLocalControl();
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            Debug.Log(
                $"[PLAYER SETUP] Local player ready. " +
                $"OwnerClientId={OwnerClientId}"
            );
        }

        private void SetupRemotePlayer()
        {
            Debug.Log(
                $"[PLAYER SETUP] Remote player ready. " +
                $"OwnerClientId={OwnerClientId}"
            );
        }
        protected override void OnOwnershipChanged(ulong previous, ulong current)
        {
            base.OnOwnershipChanged(previous, current);

            Debug.Log(
                $"[SKIN][CLIENT][OWNERSHIP_CHANGED] " +
                $"ObjectId={NetworkObjectId} | " +
                $"PreviousOwner={previous} | " +
                $"CurrentOwner={current} | " +
                $"IsOwner={IsOwner}"
            );

            if (IsSpawned)
            {
                ApplyEquippedSkin();
            }
        }
        public override void OnGainedOwnership()
        {
            base.OnGainedOwnership();
            DiagnosticCharacter("OWNERSHIP_GAINED");
            Debug.Log($"[PLAYER SETUP] OnGainedOwnership ClientId={OwnerClientId}");
            SetupLocalPlayer();
            ApplyEquippedSkin();

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        public override void OnLostOwnership()
        {
            DiagnosticCharacter("OWNERSHIP_LOST");
            LocalPlayerProvider.Unregister(this);
            LocalPlayerCameraTarget.Unregister(cameraTarget);
            SetupRemotePlayer();
            base.OnLostOwnership();
        }

        public override void OnNetworkDespawn()
        {
            if(playerState != null)
            {
                playerState.PlayerId.OnValueChanged -= OnPlayerIdChanged;
                playerState.IsAlive.OnValueChanged -= OnIsAliveChanged;
                playerState.SkinId.OnValueChanged -= OnSkinIdChanged;
            }
            if (IsOwner)
            {
                LocalPlayerProvider.Unregister(this);
                LocalPlayerCameraTarget.Unregister(cameraTarget);
            }
            base.OnNetworkDespawn();
        }

        private void OnPlayerIdChanged(
            FixedString64Bytes preValue,
            FixedString64Bytes newValue)
        {
            Debug.Log(
                $"[PLAYER STATE] PlayerId: " +
                $"{preValue} -> {newValue}"
            );
        }

        private void OnIsAliveChanged(
            bool preValue,
            bool newValue)
        {
            Debug.Log(
                $"[PLAYER STATE] IsAlive: " +
                $"{preValue} -> {newValue}"
            );
        }
    }
}
