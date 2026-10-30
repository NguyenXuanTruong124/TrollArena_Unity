using Unity.Netcode;
using UnityEngine;
using TrollArena.Client.Auth;
using TrollArena.Shared.Player;

namespace TrollArena.Client.Player
{
    public class ClientPlayerNameSender : NetworkBehaviour
    {
        private NetworkPlayerNameTag nameTag;

        public override void OnNetworkSpawn()
        {
            if (!IsOwner || !IsClient)
                return;

            nameTag = GetComponent<NetworkPlayerNameTag>();

            AuthManager auth = AuthManager.Instance;

            if (auth == null || auth.CurrentUser == null)
            {
                Debug.LogWarning("[NAMETAG] CurrentUser chưa có.");
                return;
            }

            string username = auth.CurrentUser.username;

            if (nameTag != null)
            {
                

                Debug.Log($"[NAMETAG] Submitted: {username}");
            }
        }
    }
}