using UnityEngine;

namespace TrollArena.Client.Player
{
    public class LocalPlayerProvider
    {
        public static ClientPlayerSetup LocalPlayer { get; private set; }

        public static void Register(ClientPlayerSetup localPlayer)
        {
            var previous = LocalPlayer;
            LocalPlayer = localPlayer;
            if (previous != localPlayer)
                TrollArena.Client.Network.ClientReconnectManager.DiagnosticEvent("LOCAL_PROVIDER", $"Reason=Register | Previous={previous?.NetworkObjectId} | New={localPlayer?.NetworkObjectId} | OwnerClientId={localPlayer?.OwnerClientId} | Root={localPlayer?.transform.position.ToString("F3")} | Visual={localPlayer?.VisualTarget?.position.ToString("F3")}");
        }

        public static void Unregister(ClientPlayerSetup localPlayer)
        {
            if (LocalPlayer == localPlayer)
            {
                LocalPlayer = null;
                TrollArena.Client.Network.ClientReconnectManager.DiagnosticEvent("LOCAL_PROVIDER", $"Reason=Unregister | Previous={localPlayer?.NetworkObjectId} | New=none | OwnerClientId={localPlayer?.OwnerClientId} | Root={localPlayer?.transform.position.ToString("F3")} | Visual={localPlayer?.VisualTarget?.position.ToString("F3")}");
            }
        }
    }
}
