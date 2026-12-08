using System.Collections;
using Unity.Netcode;
using UnityEngine;
using TrollArena.Shared.Player;
using TrollArena.Shared.Room;
using TrollArena.Client.Auth;
using TrollArena.Cosmetics.ReinyV1;
using Unity.Collections;
using TrollArena.Client.Camera;

namespace TrollArena.Client.Player
{
    public class ClientPlayerSetup : NetworkBehaviour
    {
        private NetworkPlayerState playerState;
        private readonly System.Collections.Generic.Dictionary<MonoBehaviour, bool> suspendedActions = new();
        private ulong preparedReconnectRevision;
        private bool finalizingReconnect;
        public bool IsReconnectLocalReady { get; private set; }
        public string DiagnosticReadinessReason { get; private set; }
        private bool DiagnosticReady(bool ready, string reason)
        {
            if (!ready)
            {
                DiagnosticReadinessReason = reason;
                TrollArena.Client.Network.ClientReconnectManager.Instance?.DiagnosticBlocked("POST_READY_BLOCKED", reason);
            }
            return ready;
        }
        private void DiagnosticCharacter(string eventName)
        {
            TrollArena.Client.Network.ClientReconnectManager.DiagnosticEvent(eventName,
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
                TrollArena.Client.Network.ClientReconnectManager.DiagnosticEvent("REPLICA_BASELINE_APPLIED", $"Root={transform.position:F3} | SnapshotPose={snapshot.Position:F3} | RespawnEpoch={movement.RespawnEpoch}/{snapshot.RespawnEpoch} | MovementEpoch={movement.MovementEpoch}/{snapshot.MovementEpoch} | Forced={movement.IsForcedMovementLocked}/{snapshot.ForcedMovementLocked} | NewerRemotePose={movement.LastRemoteSnapshotTime > snapshot.CapturedServerTime}");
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
                var statuses = FindObjectsByType<TrollArena.Client.UI.GamePlay.PlayerStatusView>(FindObjectsSortMode.None);
                if (!DiagnosticReady(statuses.Length != 0, "HpStaminaHudMissing")) return false;
                foreach (var status in statuses)
                    if (!DiagnosticReady(status.ReconcileReconnect(GetComponent<NetworkPlayerHealth>(), GetComponent<NetworkPlayerStamina>()), "HpStaminaHudNotReady")) return false;
                var buffs = FindFirstObjectByType<LocalPlayerBuffPresenter>();
                var crosshair = FindFirstObjectByType<TrollArena.Client.UI.ClientCrosshairController>();
                var equipped = GetComponent<TrollArena.Client.Item.ClientEquippedItemVisual>();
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
            if (IsOwner)
            {
                SetupLocalPlayer();
            } else
            {
                SetupRemotePlayer();
            }

            ApplyEquippedSkin();
            StartCoroutine(ApplyEquippedSkinDelayed());
        }

        private IEnumerator ApplyEquippedSkinDelayed()
        {
            yield return new WaitForSeconds(0.25f);
            ApplyEquippedSkin();
        }

        /// <summary>
        /// Tự động lấy skin đã trang bị từ AuthManager hoặc Room State và áp dụng Material lên nhân vật
        /// </summary>
        public void ApplyEquippedSkin()
        {
            string skinId = null;

            // 1. Nếu là người chơi hiện tại (Local)
            if (IsOwner && AuthManager.Instance?.CurrentUser != null)
            {
                skinId = AuthManager.Instance.CurrentUser.equippedSkin;
                if (string.IsNullOrEmpty(skinId)) skinId = AuthManager.Instance.CurrentUser.avatar;
            }

            // 2. Tra cứu qua Room State (hỗ trợ hiển thị skin cho cả người chơi khác)
            if (string.IsNullOrEmpty(skinId) && RoomClientController.Instance?.CurrentRoomState?.Players != null)
            {
                foreach (var p in RoomClientController.Instance.CurrentRoomState.Players)
                {
                    if (p != null && p.ClientId == OwnerClientId && !string.IsNullOrEmpty(p.AvatarId))
                    {
                        skinId = p.AvatarId;
                        break;
                    }
                }
            }

            if (string.IsNullOrEmpty(skinId) || skinId == "avatar_01" || skinId == "reiny_default")
            {
                return; // Giữ nguyên skin nâu gốc
            }

            var catalog = Resources.Load<ReinySkinCatalog>("ReinySkinCatalog");
            if (catalog == null)
            {
                return;
            }

            var skinDef = catalog.Find(skinId);
            if (skinDef == null || skinDef.Material == null)
            {
                return;
            }

            SkinnedMeshRenderer skinnedRenderer = null;
            if (visualTarget != null)
            {
                skinnedRenderer = visualTarget.GetComponentInChildren<SkinnedMeshRenderer>();
            }
            if (skinnedRenderer == null)
            {
                skinnedRenderer = GetComponentInChildren<SkinnedMeshRenderer>();
            }

            if (skinnedRenderer != null && skinnedRenderer.sharedMaterials != null && skinnedRenderer.sharedMaterials.Length > 0)
            {
                Material[] mats = skinnedRenderer.sharedMaterials;
                mats[0] = skinDef.Material;
                skinnedRenderer.sharedMaterials = mats;
                Debug.Log($"[PLAYER SETUP] ✅ Đã trang bị skin '{skinDef.DisplayName}' cho Player (ClientId={OwnerClientId})!");
            }
        }

        private void SetupLocalPlayer()
        {
            if (!finalizingReconnect && TrollArena.Client.Network.ClientReconnectManager.Instance?.InputSuspended == true)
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

        public override void OnGainedOwnership()
        {
            base.OnGainedOwnership();
            DiagnosticCharacter("OWNERSHIP_GAINED");
            Debug.Log($"[PLAYER SETUP] OnGainedOwnership ClientId={OwnerClientId}");
            SetupLocalPlayer();
            ApplyEquippedSkin();

            // Đảm bảo khóa chuột khi nhận quyền điều khiển nhân vật trong game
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
