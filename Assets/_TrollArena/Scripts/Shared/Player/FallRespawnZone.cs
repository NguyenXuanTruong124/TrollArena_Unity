using UnityEngine;

namespace TrollArena.Shared.Player
{
    [DisallowMultipleComponent]
    public class FallRespawnZone : MonoBehaviour
    {
        [Tooltip("Optional. When empty the player's default spawn point is used.")]
        [SerializeField] private Transform respawnPoint;

        public Transform RespawnPoint => respawnPoint;
    }
}
