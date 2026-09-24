using TrollArena.Shared.Player;
using TrollArena.Shared.Room;
using Unity.Netcode;
using UnityEngine;

namespace TrollArena.Client.GameModes
{
    public class ClientGameModeState : MonoBehaviour
    {
        private RoomClientController roomClientController;
        private GameMode currentGameMode;
        public GameMode CurrentGameMode => currentGameMode;
        private PlayerTeam localPlayerTeam;
        public PlayerTeam LocalPlayerTeam => localPlayerTeam;
        private void OnEnable()
        {
            if (RoomClientController.Instance != null)
            {
                roomClientController = RoomClientController.Instance;
            }
            if(roomClientController != null)
            {
                roomClientController.RoomStateChanged += UpdateClientState;
                UpdateClientState(roomClientController.CurrentRoomState);
            }
        }

        private void OnDisable()
        {
            if (roomClientController != null)
            {
                roomClientController.RoomStateChanged -= UpdateClientState;
            }
        }

        private void UpdateClientState(RoomStateSnapshot roomStateSnapshot)
        {
            if (roomStateSnapshot == null) return;
            if(roomStateSnapshot.Players == null || roomStateSnapshot.Players.Length == 0) return;
            currentGameMode = roomStateSnapshot.GameMode;
            if (NetworkManager.Singleton == null) return;
            ulong localClientId = NetworkManager.Singleton.LocalClientId;
            localPlayerTeam = PlayerTeam.NONE;
            foreach (RoomPlayerSnapshot roomPlayerSnapshot in roomStateSnapshot.Players)
            {
                if(roomPlayerSnapshot == null) continue;
                if(localClientId != roomPlayerSnapshot.ClientId) continue;
                localPlayerTeam = roomPlayerSnapshot.PlayerTeam;
            }
        }
    }
}
