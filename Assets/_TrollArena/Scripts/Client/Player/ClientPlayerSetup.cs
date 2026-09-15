using Unity.Netcode;
using UnityEngine;

namespace TrollArena.Client.Player
{
    public class ClientPlayerSetup : NetworkBehaviour
    {
        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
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
            if (IsOwner)
            {
                LocalPlayerProvider.Unregister(this);
            }
            base.OnNetworkDespawn();
        }
    }
}
