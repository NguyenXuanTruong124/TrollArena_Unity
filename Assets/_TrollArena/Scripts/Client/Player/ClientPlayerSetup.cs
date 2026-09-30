using Unity.Netcode;
using UnityEngine;
using TrollArena.Shared.Player;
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
        }

        private void SetupLocalPlayer()
        {
            LocalPlayerProvider.Register(this);
            LocalPlayerCameraTarget.Register(cameraTarget);
            GetComponent<ClientCameraLook>()?.EnableLocalControl();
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
