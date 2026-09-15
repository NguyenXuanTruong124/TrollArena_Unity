using UnityEngine;

namespace TrollArena.Client.Player
{
    public class LocalPlayerProvider
    {
        public static ClientPlayerSetup LocalPlayer { get; private set; }

        public static void Register(ClientPlayerSetup localPlayer)
        {
            LocalPlayer = localPlayer;
        }

        public static void Unregister(ClientPlayerSetup localPlayer)
        {
            if (LocalPlayer == localPlayer)
            {
                LocalPlayer = null;
            }
        }
    }
}
