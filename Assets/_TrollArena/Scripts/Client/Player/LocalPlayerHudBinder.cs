using TrollArena.Client.UI.GamePlay;
using TrollArena.Shared.Player;
using Unity.Netcode;
using UnityEngine;

namespace TrollArena.Client.Player
{
    public class LocalPlayerHudBinder : NetworkBehaviour
    {
        private NetworkPlayerHealth playerHealth;
        private NetworkPlayerStamina playerStamina;
        private PlayerStatusView playerStatusView;

        private void Awake()
        {
            playerHealth = GetComponent<NetworkPlayerHealth>();
            playerStamina = GetComponent<NetworkPlayerStamina>();
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            if (!IsOwner)
                return;

            playerStatusView = FindFirstObjectByType<PlayerStatusView>();

            if (playerStatusView == null)
            {
                Debug.LogWarning(
                    "[HUD] PlayerStatusView not found."
                );
                return;
            }

            if (playerHealth == null)
            {
                Debug.LogWarning(
                    "[HUD] NetworkPlayerHealth not found."
                );
            }

            if (playerStamina == null)
            {
                Debug.LogWarning(
                    "[HUD] NetworkPlayerStamina not found."
                );
            }

            playerStatusView.Bind(
                playerHealth,
                playerStamina
            );

            Debug.Log(
                $"[HUD] Bound HUD to local player ClientId={OwnerClientId}"
            );
        }

        public override void OnNetworkDespawn()
        {
            if (IsOwner && playerStatusView != null)
            {
                playerStatusView.Unbind();
                playerStatusView = null;
            }

            base.OnNetworkDespawn();
        }
    }
}