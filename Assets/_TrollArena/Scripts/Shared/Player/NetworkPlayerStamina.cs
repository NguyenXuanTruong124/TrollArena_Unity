using Unity.Netcode;
using UnityEngine;

namespace TrollArena.Shared.Player
{
    public class NetworkPlayerStamina : NetworkBehaviour
    {
        private double maxStamina = 100.0;
        private double currentStamina;
        private double availableStamina;
    }
}
