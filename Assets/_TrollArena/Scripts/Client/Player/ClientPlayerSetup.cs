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
            Debug.Log($"[PLAYER SETUP] OnGainedOwnership ClientId={OwnerClientId}");
            SetupLocalPlayer();
            ApplyEquippedSkin();

            // Đảm bảo khóa chuột khi nhận quyền điều khiển nhân vật trong game
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        public override void OnLostOwnership()
        {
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
