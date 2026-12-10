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

            if (!TryBindHud())
            {
                StartCoroutine(RetryBindRoutine());
            }
        }

        public override void OnGainedOwnership()
        {
            base.OnGainedOwnership();
            if (!TryBindHud())
            {
                StartCoroutine(RetryBindRoutine());
            }
        }

        private bool TryBindHud()
        {
            if (playerStatusView != null)
                return true;

            playerStatusView = FindFirstObjectByType<PlayerStatusView>();
            if (playerStatusView != null)
            {
                playerStatusView.Bind(playerHealth, playerStamina);
                Debug.Log($"[HUD] Bound HUD to local player ClientId={OwnerClientId}");
                return true;
            }
            return false;
        }

        private System.Collections.IEnumerator RetryBindRoutine()
        {
            float timeout = 5f;
            while (timeout > 0f && playerStatusView == null)
            {
                yield return new WaitForSeconds(0.1f);
                timeout -= 0.1f;
                if (TryBindHud())
                    yield break;
            }

            if (playerStatusView == null)
            {
                Debug.LogWarning("[HUD] PlayerStatusView not found after retry.");
            }
        }

        public override void OnNetworkDespawn()
        {
            StopAllCoroutines();
            if (IsOwner && playerStatusView != null)
            {
                playerStatusView.Unbind();
                playerStatusView = null;
            }

            base.OnNetworkDespawn();
        }
    }
}
